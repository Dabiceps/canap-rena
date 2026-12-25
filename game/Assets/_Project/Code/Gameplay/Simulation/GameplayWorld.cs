using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The combat simulation: players, projectiles, hits, at a fixed step. Pure C#, deterministic
    /// (lists iterated in order, no randomness, no Unity time). Implements IEffectWorld for augmentation effects.
    /// Usage: AddPlayer, then each fixed step SetCommand for every player and Step(dt).
    /// </summary>
    public sealed partial class GameplayWorld : IEffectWorld, IStatusWorld, IPlayerControlWorld, ITerrainWorld, IChainWorld, IDeployWorld, ICarrierWorld
    {
        const float Epsilon = 1e-4f;
        /// <summary>An explosion whose centre is this close to a destructible block (plan distance to the cell) destroys it.</summary>
        const float ExplosionContactReach = 0.35f;
        const int TemporaryCapacity = 64;
        const float TerrainLineStep = 0.25f;
        const float ImpactBackoff = 0.3f;

        /// <summary>One temporary terrain cell laid by PlaceTerrain, waiting for its expiry (simulation time, not Unity time).</summary>
        struct TemporaryCell
        {
            public bool Used;
            public int Cx, Cz, OwnerId, Sequence;
            public TemporaryKind Kind;
            public AugTag Tags;
            public double Expiry;
        }

        readonly TemporaryCell[] _temporaries = new TemporaryCell[TemporaryCapacity];
        double _simTime;
        int _temporarySequence;

        readonly List<PlayerSimulation> _players = new List<PlayerSimulation>();
        readonly List<PlayerCommand> _commands = new List<PlayerCommand>();
        readonly List<ProjectileState> _projectiles = new List<ProjectileState>();
        readonly List<ProjectileState> _pendingProjectiles = new List<ProjectileState>();
        readonly List<SpawnRequest> _unhandledSpawns = new List<SpawnRequest>();
        readonly List<SweepHit> _sweepHits = new List<SweepHit>();
        readonly List<SpawnRequest> _pendingExplosions = new List<SpawnRequest>();
        readonly List<int> _groupScratch = new List<int>(16);
        readonly List<TrailSpec> _dashTrails = new List<TrailSpec>();
        readonly List<float> _dashTrailCarry = new List<float>();
        ZoneState[] _zones = System.Array.Empty<ZoneState>();
        float _zoneTimer;
        float _zoneTickInterval = 0.25f;
        readonly List<float> _amountScratch = new List<float>(16);
        readonly List<ZoneDamage> _zoneDamage = new List<ZoneDamage>(32);
        int _impactTargetId = -1;
        readonly ResolutionOrder _order;
        int _nextObjectId = 1;
        readonly uint _randomSeed;
        SimRandom _random;
        /// <summary>True while a reaction resolves: no reaction can start from inside another one.</summary>
        bool _reacting;

        /// <summary>Zone damage already dealt step by step, waiting for its grouped Hit event (one per target and trail per interval).</summary>
        struct ZoneDamage
        {
            public int TargetId;
            public int OwnerId;
            public int GroupId;
            public Carrier Carrier;
            public AugTag Tags;
            public int Generation;
            public float Amount;
        }

        readonly struct SweepHit
        {
            public readonly float Along;
            public readonly int PlayerIndex;
            public SweepHit(float along, int playerIndex) { Along = along; PlayerIndex = playerIndex; }
        }

        /// <summary>
        /// Whether statuses (burn, frost...) and ground zones advance. The only place of the rule: the round host sets it
        /// (true in Active and SuddenDeath, false elsewhere, e.g. RoundEnd and Draft). Default true: a bare world always runs them.
        /// </summary>
        public bool HazardsEnabled { get; set; } = true;
        public IGroundProbe Ground { get; set; }
        /// <summary>
        /// The arena as the simulation reads it (INTEGRATION.md « Terrain »), plugged by the scene. Optional: null =
        /// no collisions and the <see cref="Ground"/> probe decides (existing behaviour). When set, it replaces Ground:
        /// ground height, void, walls and covers block players and projectiles.
        /// </summary>
        public ITerrain Terrain { get; set; }
        public IGameplayEventSink Events { get; set; }
        /// <summary>
        /// Elemental reactions as data (loaded by the world host from Resources/ReactionTable; tests inject theirs).
        /// Null or empty = no reaction.
        /// </summary>
        public ReactionTable Reactions { get; set; }
        public IAugmentationEventSink AugmentationEvents { get; }
        public IReadOnlyList<PlayerSimulation> Players => _players;
        public IReadOnlyList<ProjectileState> Projectiles => _projectiles;
        /// <summary>Effect spawns of kinds not simulated yet (Strike, Summon). Projectiles, zones and explosions are simulated. Cleared each step.</summary>
        public IReadOnlyList<SpawnRequest> UnhandledSpawns => _unhandledSpawns;
        public int TickCount { get; private set; }
        /// <summary>Seconds of simulated time (sum of the steps).</summary>
        public float Clock { get; private set; }

        /// <param name="ground">Null = ground everywhere.</param>
        /// <param name="order">Resolution order of the stat sheets; null = the project's (ResolutionPhaseService.Current).</param>
        public GameplayWorld(IGroundProbe ground = null, IGameplayEventSink events = null,
            IAugmentationEventSink augmentationEvents = null, ResolutionOrder order = null, uint randomSeed = 0)
        {
            Ground = ground;
            Events = events;
            AugmentationEvents = augmentationEvents;
            _order = order;
            _randomSeed = randomSeed;
            _random = new SimRandom(randomSeed);
        }

        public PlayerSimulation AddPlayer(PlayerTuning tuning, Vector3 position)
        {
            var player = new PlayerSimulation(_players.Count, tuning, position, this, _order);
            _players.Add(player);
            _commands.Add(default);
            _dashTrails.Add(default);
            _dashTrailCarry.Add(0f);
            if (_players.Count == 1)
            {
                _zoneTickInterval = Mathf.Max(0.05f, tuning.zoneTickInterval);
                _zones = new ZoneState[Mathf.Max(1, tuning.zonePoolSize)];
                for (int i = 0; i < _zones.Length; i++) _zones[i] = new ZoneState();
            }
            return player;
        }

        /// <summary>The fixed pool of ground zones (trail segments): presentation reads Active entries. Allocated when the first player is added.</summary>
        public IReadOnlyList<ZoneState> Zones => _zones;

        public PlayerSimulation GetPlayer(int id) => id >= 0 && id < _players.Count ? _players[id] : null;

        /// <summary>
        /// Removes a player from the game (agent destroyed). The slot stays in Players and the id is never reused,
        /// so ids held elsewhere (LastAttackerId, events) stay valid. A removed player is ignored by strikes,
        /// projectiles and aim assist, and its own projectiles disappear. No death event.
        /// </summary>
        public bool RemovePlayer(int id)
        {
            var player = GetPlayer(id);
            if (player == null || player.IsRemoved) return false;
            player.MarkRemoved();
            _commands[id] = default;
            for (int i = 0; i < _projectiles.Count; i++) if (_projectiles[i].OwnerId == id) _projectiles[i].Alive = false;
            for (int i = 0; i < _pendingProjectiles.Count; i++) if (_pendingProjectiles[i].OwnerId == id) _pendingProjectiles[i].Alive = false;
            return true;
        }

        /// <summary>
        /// Removes every projectile in flight or about to fly, every ground zone, every trail being laid and every queued
        /// explosion (start of a round). No event.
        /// </summary>
        public void ClearProjectiles()
        {
            for (int i = 0; i < _projectiles.Count; i++) _projectiles[i].Alive = false;
            for (int i = 0; i < _pendingProjectiles.Count; i++) _pendingProjectiles[i].Alive = false;
            _launchDamage.Clear();
            _projectiles.Clear();
            _pendingProjectiles.Clear();
            _pendingExplosions.Clear();
            for (int i = 0; i < _zones.Length; i++) _zones[i].Active = false;
            for (int i = 0; i < _dashTrails.Count; i++) _dashTrails[i] = default;
            _zoneDamage.Clear();
            ClearRecasts(-1);
            ClearPulses(-1);
            ClearDelayedHits(-1);
            ClearDoubles(-1);
            ClearDeployed();
            ClearMorphObjects();
            _zoneTimer = 0f;
        }

        /// <summary>
        /// Re-seeds the chance generator for a round: derived from the match seed and the round number (deterministic: same match =
        /// same sequences, but two rounds draw different ones). Called by the round controller at the start of each round.
        /// </summary>
        public void ReseedRandom(int roundNumber)
            => _random = new SimRandom(_randomSeed ^ (0x9E3779B9u * (uint)(roundNumber + 1)));

        /// <summary>Command for the next Step only (consumed by it).</summary>
        public void SetCommand(int playerId, in PlayerCommand command)
        {
            if (playerId >= 0 && playerId < _commands.Count) _commands[playerId] = command;
        }

        int _deathStamps;
        internal int NextDeathStamp() => _deathStamps++;

        public void Step(float dt)
        {
            _unhandledSpawns.Clear();
            StepRecasts(dt);
            StepPulses(dt);
            StepDelayedHits(dt);
            StepFuses(dt);
            StepDoubles(dt);
            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].Step(_commands[i], dt);
                _commands[i] = default;
            }
            SeparatePlayers();
            StepDashTrails();
            Settle();
            ResolveStrikes();
            StepMix(dt);
            StepProjectiles(dt);
            Settle();
            StepOrbs(dt);
            StepWells(dt);
            StepLot(dt);
            StepDiscs(dt);
            StepMines(dt);
            StepDecoys(dt);
            StepMorphs(dt);
            StepPillarContacts(dt);
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.State != PlayerLifeState.Alive) continue;
                var args = new TriggerArgs { SubjectId = p.Id, TargetId = -1, Position = p.Position, Direction = p.Facing };
                p.Loadout.Tick(dt, in args);
                p.Kit.Tick(dt, args);
            }
            Settle();
            StepZones(dt);
            Settle();
            StepTemporaryTerrain(dt);
            TickCount++;
            Clock += dt;
        }

        /// <summary>Flushes spawned projectiles (firing their OnCast) and resolves queued explosions until nothing is left. Bounded by the generation cap.</summary>
        void Settle()
        {
            for (int guard = 0; guard < 8; guard++)
            {
                FlushPendingWhirls();
                FlushPendingProjectiles();
                if (_pendingExplosions.Count > 0) ResolveExplosions();
                if (_pendingProjectiles.Count == 0 && _pendingExplosions.Count == 0 && _pendingWhirls.Count == 0 && _pendingCasts.Count == 0) return;
            }
        }

        /// <summary>Applies a hit and its consequences: Hit event, OnHit trigger, death and OnKill/OnDeath at 0 HP.</summary>
        public bool ApplyHit(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            if (hit.LaunchId > 0 && attacker != null && target != null && attacker != target) return ApplyCappedHit(attacker, target, in hit);
            if (_castFactor != 1f) { var scaled = hit; scaled.Damage *= _castFactor; return ApplyHitScaled(attacker, target, in scaled); }
            return ApplyHitScaled(attacker, target, in hit);
        }

        // ---- BUILDS.md: one cast takes at most maxDamagePerLaunch (60) from one person, whatever the number of its objects ----

        struct LaunchDamage { public int Launch, Target; public float Dealt; }
        readonly List<LaunchDamage> _launchDamage = new List<LaunchDamage>(32);
        const int LaunchDamageMemory = 256;

        /// <summary>Damage a cast has taken from a person so far (tests, the QA of the 200 builds).</summary>
        public float LaunchDamageDealt(int launchId, int targetId)
        {
            for (int i = 0; i < _launchDamage.Count; i++) if (_launchDamage[i].Launch == launchId && _launchDamage[i].Target == targetId) return _launchDamage[i].Dealt;
            return 0f;
        }

        bool ApplyCappedHit(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            int at = -1;
            for (int i = 0; i < _launchDamage.Count; i++) if (_launchDamage[i].Launch == hit.LaunchId && _launchDamage[i].Target == target.Id) { at = i; break; }
            if (at < 0)
            {
                if (_launchDamage.Count >= LaunchDamageMemory) _launchDamage.RemoveRange(0, LaunchDamageMemory / 4);
                _launchDamage.Add(new LaunchDamage { Launch = hit.LaunchId, Target = target.Id });
                at = _launchDamage.Count - 1;
            }
            float left = Mathf.Max(0f, attacker.Tuning.maxDamagePerLaunch - _launchDamage[at].Dealt);
            var capped = hit;
            capped.LaunchId = 0;
            float factor = Mathf.Max(0.0001f, _castFactor);
            if (capped.Damage * factor > left) capped.Damage = left / factor;
            float before = target.Health;
            bool applied = ApplyHit(attacker, target, in capped);
            if (applied)
            {
                var entry = _launchDamage[at];
                entry.Dealt += Mathf.Max(0f, before - Mathf.Max(0f, target.Health));
                _launchDamage[at] = entry;
            }
            return applied;
        }

        bool ApplyHitScaled(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            if (!_fuseFiring && attacker != null && attacker != target && target != null && LightFuse(attacker, target, in hit)) return true; // Mèche: the blow goes off later
            if (target == null) return false;
            bool shadowed = attacker != null && attacker != target && hit.Damage > 0f && target.Statuses.HasTag(AugTag.SHADOW);
            if (!target.ReceiveHit(hit)) return false;
            if (hit.Damage > 0f) StopJet(target.Id);
            if (shadowed) QueueShadowCopy(attacker, target, in hit);
            int attackerId = attacker != null ? attacker.Id : -1;
            if (attacker != null && attacker != target) ApplyPassives(attacker, target, in hit);
            if (attacker != null && attacker != target)
            {
                var t = target.Tuning;
                float k = Mathf.Clamp01((hit.Damage - t.hitStopLowDamage) / Mathf.Max(0.01f, t.hitStopCapDamage - t.hitStopLowDamage));
                float wanted = hit.Damage > 0f ? Mathf.Lerp(t.hitStopMin, t.hitStopMax, k) : 0f;
                target.Freeze(wanted, Clock); // the attacker only freezes on screen (presentation)
            }
            Emit(new GameplayEvent(GameplayEventKind.Hit, attackerId, target.Id, hit.SubjectId, hit.Tags, target.Position, hit.Direction, hit.Damage));
            if (attacker != null) Trigger(attacker, TriggerKind.OnHit, hit.Carrier, new TriggerArgs
            {
                SubjectTags = hit.Tags, SubjectId = hit.SubjectId, TargetId = target.Id, Generation = hit.Generation,
                Position = target.Position, Direction = hit.Direction, Amount = hit.Damage,
                Strength = hit.Tags.HasAny(AugTag.MELEE) && attacker.Kit.Weapon != null ? hit.Damage / attacker.Tuning.referenceStrikeDamage : 0f,
            });
            if (attacker != null && attacker != target && (hit.Tags & AugTag.WIND) != 0) target.AlignDrift(); // Grappin, Batte: it drifts the way it really goes
            if (attacker != null && attacker != target && target.Health > 0f) // a killing blow throws nothing back (review J2-3 point 3)
                target.Loadout.Dispatch(TriggerKind.OnHurt, new TriggerArgs
                {
                    SubjectTags = hit.Tags, SubjectId = hit.SubjectId, TargetId = attacker.Id, Generation = hit.Generation,
                    Position = target.Position, Direction = hit.Direction, Amount = hit.Damage,
                });
            if (target.Health <= 0f && target.State == PlayerLifeState.Alive) target.Die(DeathCause.Health, attackerId, hit.Tags);
            return true;
        }

        /// <summary>IPlayerControlWorld: forced dash after a warning (MAL_HICCUP).</summary>
        public void RequestForcedDash(int playerId, float telegraphSeconds) => GetPlayer(playerId)?.RequestForcedDash(telegraphSeconds);

        /// <summary>IPlayerControlWorld: damage to self (MAL_HOTPOTATO).</summary>
        public void DamageSelf(int playerId, float amount, AugTag tags) => GetPlayer(playerId)?.DamageSelf(amount, tags);

        /// <summary>IPlayerControlWorld: heal capped at max health (AUG_DEF_VAMP).</summary>
        public void HealSelf(int playerId, float amount) => GetPlayer(playerId)?.Heal(amount);

        /// <summary>IPlayerControlWorld: damage thrown back at the attacker (AUG_DEF_THORNS). Straight to ReceiveHit: no OnHit, no OnHurt, so two reflecting players never loop.</summary>
        public void ReflectDamage(int defenderId, int attackerId, float amount, float knockback, AugTag tags)
        {
            var defender = GetPlayer(defenderId);
            if (defender == null || defender.State != PlayerLifeState.Alive) return;
            DealDirectDamage(defenderId, attackerId, amount, tags, knockback);
        }

        /// <summary>IPlayerControlWorld: strikes chained by the player (AUG_MELEE_THIRD).</summary>
        public int GetStrikeChain(int playerId) => GetPlayer(playerId)?.StrikeChain ?? 0;

        // ---- Spell recast queue (AUG_PRISM_ECHO) ----

        struct Recast
        {
            public bool Active;
            public int OwnerId;
            public float TimeLeft;
            public Vector3 Direction;
            public Carrier Carrier;
            public AugTag Tags;
            public float Damage, Speed, Radius, Knockback, Range;
            public int SplitShards, Turns;
            public FrostBandSpec Frost;
            public float TurnDamage, Gauge;
            public ulong Lineage;
            public float Scale, ScaleToMother;
            public int LaunchId;
            /// <summary>An echo of a child leaves where the child was born; an echo of the first shot leaves the caster, wherever they stand then.</summary>
            public Vector3 Start;
            public bool FromOwner;
            /// <summary>A drop of a rain: born where it falls, ends at once, and is not a cast (no orbit, no rain, no leash).</summary>
            public bool Drop;
        }

        const int MaxRecasts = 16;
        readonly Recast[] _recasts = new Recast[MaxRecasts];

        /// <summary>IPlayerControlWorld: the base spell flies again after a delay, from the owner's position at that moment, generation 1 (queue full: dropped).</summary>
        public void RecastSpell(int playerId, int sourceProjectileId, float delaySeconds, float damageFactor, ulong lineage = 0UL)
        {
            var owner = GetPlayer(playerId);
            var source = FindProjectile(sourceProjectileId);
            if (source == null && EchoLot3(owner, sourceProjectileId, delaySeconds, damageFactor, lineage)) return;
            if (source == null && RecastStanding(playerId, sourceProjectileId, delaySeconds, damageFactor, lineage)) return; // a spell that is not a shot: its shape makes the echo
            if (owner == null || owner.IsRemoved || source == null || delaySeconds <= 0f || damageFactor <= 0f) return;
            if (source.LaunchId > 0 && (source.Scale < PlayerTuning.MinScale - 1e-4f || LiveInLaunch(source.LaunchId) >= owner.Tuning.maxObjectsPerLaunch)) return; // the echo counts among the 40 of its cast
            for (int i = 0; i < MaxRecasts; i++)
            {
                if (_recasts[i].Active) continue;
                _recasts[i] = new Recast
                {
                    Active = true, OwnerId = playerId, TimeLeft = delaySeconds, Direction = source.Direction, Carrier = source.Carrier, Tags = source.Tags,
                    Damage = source.Damage * damageFactor, Speed = source.Speed, Radius = source.Radius, Knockback = source.Knockback, Range = source.InitialRange, SplitShards = source.SplitShards, Frost = source.Frost, Turns = source.TurnsLeft, TurnDamage = source.TurnDamage * damageFactor,
                    Gauge = source.Gauge * damageFactor,
                    Lineage = lineage != 0UL ? lineage | source.Lineage : source.Lineage, Scale = source.Scale, ScaleToMother = 1f, LaunchId = source.LaunchId, Start = source.Position, FromOwner = source.Generation == 0,
                };
                return;
            }
        }

        /// <summary>Forgets the queued recasts of a player (death) or of everyone (-1: round end).</summary>
        internal void ClearRecasts(int ownerId)
        {
            for (int i = 0; i < MaxRecasts; i++) if (ownerId < 0 || _recasts[i].OwnerId == ownerId) _recasts[i].Active = false;
        }

        void StepRecasts(float dt)
        {
            StepStandingRecasts(dt);
            for (int i = 0; i < MaxRecasts; i++)
            {
                if (!_recasts[i].Active) continue;
                _recasts[i].TimeLeft -= dt;
                if (_recasts[i].TimeLeft > Epsilon) continue;
                var r = _recasts[i];
                _recasts[i].Active = false;
                var owner = GetPlayer(r.OwnerId);
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) continue;
                var previous = _carrier;
                _carrier = r.Carrier;
                _launchBound = r.LaunchId > 0;
                _childBirth = r.Drop;
                var echo = CreateProjectile(owner.Id, r.FromOwner ? owner.Position : r.Start, r.Direction, r.Tags, 1, r.Damage, r.Speed, r.Radius, r.Knockback, r.Range);
                _launchBound = false;
                _childBirth = false;
                _carrier = previous;
                echo.CastPending = true;
                echo.LaunchId = r.LaunchId; echo.Lineage = r.Lineage; echo.Scale = r.Scale > 0f ? r.Scale : 1f;
                echo.SplitShards = r.SplitShards;
                echo.Frost = r.Frost;
                echo.Gauge = r.Gauge; // a new attack, with its reduced damage
                echo.AttackId = echo.Id;
                if (r.Turns > 0) { MakeZigzag(echo, r.Turns, 0f); echo.TurnDamage = r.TurnDamage; }
            }
        }

        /// <summary>
        /// IPlayerControlWorld: one base spell out of everyN leaves with an angle error (MAL_WOBBLY). The angle comes from
        /// a hash of (player, cast count, tick): deterministic, no random state to save.
        /// </summary>
        public void DeviateSpell(int playerId, int projectileId, int everyN, float maxAngleDegrees)
        {
            var player = GetPlayer(playerId);
            var projectile = FindProjectile(projectileId);
            if (player == null || projectile == null || everyN < 1 || maxAngleDegrees <= 0f) return;
            if (player.SpellsCast % everyN != 0) return;
            uint h = unchecked((uint)playerId * 73856093u ^ (uint)player.SpellsCast * 19349663u ^ (uint)TickCount * 83492791u);
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            float unit = (h & 0xFFFFu) / 32767.5f - 1f;
            projectile.Direction = Quaternion.AngleAxis(unit * maxAngleDegrees, Vector3.up) * projectile.Direction;
        }

        /// <summary>Bends the projectile toward every player whose MagnetRadius stat is on and who is not its owner (MAL_MAGNET).</summary>
        void ApplyMagnets(ProjectileState p, float dt)
        {
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target.Id == p.OwnerId || target.State != PlayerLifeState.Alive) continue;
                float radius = target.Stats.Get(StatIds.MagnetRadius);
                if (radius <= 0f) continue;
                float rate = target.Stats.Get(StatIds.MagnetTurnRate);
                if (rate <= 0f) continue;
                Vector3 toTarget = PlayerSimulation.Planar(target.Position - p.Position);
                float distance = toTarget.magnitude;
                if (distance > radius || distance < Epsilon) continue;
                Vector3 bent = Vector3.RotateTowards(p.Direction, toTarget / distance, rate * Mathf.Deg2Rad * dt, 0f);
                p.Direction = bent.normalized;
            }
        }

        /// <summary>IStatusWorld: a status is data on the target (burn, frost...). Ignored for an unknown target or the source itself.</summary>
        public void ApplyStatus(in StatusRequest request)
        {
            var target = GetPlayer(request.TargetId);
            if (target == null || target.IsRemoved || request.TargetId == request.SourceId) return;
            target.ApplyStatus(in request);
            if (!_reacting) ResolveReactions(target, in request);
        }

        // ---- Elemental reactions (data: ReactionTable) ----

        /// <summary>
        /// After a status is applied: the first line of the table (in order) whose two tags are carried by two different
        /// statuses of the target fires, credited to the source of the status just applied. One reaction per application.
        /// Nothing here knows a status id or a reaction id.
        /// </summary>
        void ResolveReactions(PlayerSimulation target, in StatusRequest request)
        {
            var table = Reactions;
            if (table == null || table.reactions == null || target.State != PlayerLifeState.Alive) return;
            if (target.ReactionPause > 0f) return;
            var lines = table.reactions;
            var statuses = target.Statuses;
            for (int i = 0; i < lines.Count; i++)
            {
                var def = lines[i];
                if (def == null || def.tagA == AugTag.None || def.tagB == AugTag.None) continue;
                // Only a line whose tags include the status just applied can fire (an older pair never fires late).
                if (!request.Tags.HasAny(def.tagA | def.tagB)) continue;
                if (def.requireLock && !statuses.IsLocked) continue;
                if (def.lockSeconds > 0f && !statuses.CanFreeze) continue;
                int a = statuses.FindByTag(def.tagA, -1, def.requireLock);
                if (a < 0) continue;
                int b = statuses.FindByTag(def.tagB, a, def.requireLock);
                if (b < 0) continue;
                _reacting = true;
                try { FireReaction(target, in request, def, i, a, b); }
                finally { _reacting = false; }
                return;
            }
        }

        void FireReaction(PlayerSimulation target, in StatusRequest request, ReactionDefinition def, int index, int a, int b)
        {
            var statuses = target.Statuses;
            // Remove the higher index first so the other stays valid.
            int hi = Mathf.Max(a, b), lo = Mathf.Min(a, b);
            bool consumeHi = hi == a ? def.consumeA : def.consumeB;
            bool consumeLo = lo == a ? def.consumeA : def.consumeB;
            if (consumeHi) statuses.RemoveAt(hi);
            if (consumeLo) statuses.RemoveAt(lo);

            target.ReactionPause = ReactionPauseSeconds;
            if (def.lockSeconds > 0f)
                target.Freeze(new StatusRequest { SourceId = request.SourceId, TargetId = target.Id, StatusId = StatusSet.FrozenId, Tags = def.outputTags & ~AugTag.WATER, LockDuration = def.lockSeconds });

            int creditedId = request.SourceId;
            var credited = GetPlayer(creditedId);
            float power = credited != null ? Mathf.Max(0f, credited.Stats.Get(StatIds.ReactionPower)) : 1f;
            float radiusScale = credited != null ? Mathf.Max(0f, credited.Stats.Get(StatIds.ReactionRadius)) : 1f;
            Vector3 center = target.Position;
            Emit(new GameplayEvent(GameplayEventKind.ElementalReaction, creditedId, target.Id, target.Id, def.outputTags, center, Vector3.zero, index));
            // Everything born from a reaction carries AugTag.REACTION: its hits never apply an elemental status, so no cascade.
            AugTag born = def.outputTags | AugTag.REACTION;

            if (def.directDamage > 0f) DealDirectDamage(creditedId, target.Id, def.directDamage * power, def.outputTags);
            if (credited == null || credited.IsRemoved) return;
            if (def.explosionRadius > 0f && def.explosionDamage > 0f)
                Spawn(new SpawnRequest
                {
                    OwnerId = creditedId, Kind = OffensiveKind.Explosion, Tags = born, Generation = 1,
                    Position = center, Damage = def.explosionDamage * power, Radius = def.explosionRadius * radiusScale,
                });
            if (def.projectileCount > 0)
            {
                Vector3 baseDir = PlayerSimulation.Planar(center - credited.Position);
                baseDir = baseDir.sqrMagnitude > Epsilon * Epsilon ? baseDir.normalized : Vector3.forward;
                float step = 360f / def.projectileCount;
                float clearance = target.HitRadius + 0.15f; // start outside the target's body so a shard does not hit it at once
                int previousImpact = _impactTargetId;
                _impactTargetId = target.Id; // the shards never hit the shattered target itself
                for (int k = 0; k < def.projectileCount; k++)
                {
                    Vector3 dir = Quaternion.AngleAxis(step * k, Vector3.up) * baseDir;
                    Spawn(new SpawnRequest
                    {
                        OwnerId = creditedId, Kind = OffensiveKind.Projectile, Tags = born, Generation = 1,
                        Position = center + dir * clearance, Direction = dir, Damage = def.projectileDamage * power, Range = def.projectileRange,
                    });
                }
                _impactTargetId = previousImpact;
            }
        }

        /// <summary>
        /// Damage credited to <paramref name="creditedId"/> straight to the target: Hit event and death, but no OnHit and no OnHurt
        /// (so nothing loops). Used by reactions and by the chain jump. Ignored for a dead, removed or unknown target, the credited
        /// player itself, or an amount of 0. The credited id may be -1 or dead.
        /// </summary>
        public bool DealDirectDamage(int creditedId, int targetId, float amount, AugTag tags, float knockback = 0f)
        {
            var target = GetPlayer(targetId);
            if (target == null || target.IsRemoved || target.State != PlayerLifeState.Alive || amount <= 0f || creditedId == targetId) return false;
            var credited = GetPlayer(creditedId);
            Vector3 offset = credited != null ? PlayerSimulation.Planar(target.Position - credited.Position) : Vector3.zero;
            var hit = new HitInfo
            {
                AttackerId = creditedId, SubjectId = creditedId, Tags = tags, Generation = 0, Damage = amount, Knockback = knockback,
                Direction = offset.sqrMagnitude > Epsilon * Epsilon ? offset.normalized : (credited != null ? -credited.Facing : Vector3.zero),
            };
            if (!target.ReceiveHit(hit)) return false;
            Emit(new GameplayEvent(GameplayEventKind.Hit, creditedId, targetId, creditedId, tags, target.Position, hit.Direction, amount));
            if (target.Health <= 0f && target.State == PlayerLifeState.Alive) target.Die(DeathCause.Health, creditedId, tags);
            return true;
        }

        // ---- IChainWorld ----

        /// <summary>IChainWorld: true with probability p, from the world's own seeded generator (no draw when p is 0 or 1).</summary>
        public bool Roll(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return _random.NextFloat() < probability;
        }

        /// <summary>IChainWorld: chain jump from a target to its neighbours (see ChainJumpResolver).</summary>
        public int ChainHit(int ownerId, int fromTargetId, int maxTargets, float radius, float damage, AugTag tags, int generation, in StatusRequest status)
            => ChainJumpResolver.Resolve(this, ownerId, fromTargetId, maxTargets, radius, damage, tags, generation, in status);

        /// <summary>
        /// IEffectWorld: effects spawn offensive objects. Projectiles fly, zones lie on the ground (or become a trail
        /// following the subject), explosions go off at the end of the step. Strike and Summon are listed in UnhandledSpawns.
        /// Objects above PlayerTuning.maxOffensiveGeneration are dropped (GDD §4.3).
        /// </summary>
        public void Spawn(in SpawnRequest request)
        {
            var owner = GetPlayer(request.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            if (request.LaunchId == 0 && request.Generation > owner.Tuning.maxOffensiveGeneration) return; // a cast of BUILDS.md has its own bounds: lineage, size, 40 objects
            if (request.Carrier == Carrier.None && _carrier != Carrier.None)
            {
                var carried = request;
                carried.Carrier = _carrier;
                Spawn(in carried);
                return;
            }
            if (request.Kind == OffensiveKind.Zone) { SpawnZone(owner, in request); return; }
            if (request.Kind == OffensiveKind.Explosion) { _pendingExplosions.Add(request); return; }
            if (request.Kind != OffensiveKind.Projectile)
            {
                _unhandledSpawns.Add(request);
                return;
            }
            bool bound = request.LaunchId > 0;
            if (bound)
            {
                if (request.Scale > 0f && request.Scale < PlayerTuning.MinScale - 1e-4f) return;       // too small: nothing is born
                if (LiveInLaunch(request.LaunchId) >= owner.Tuning.maxObjectsPerLaunch) return;          // the 40 of the cast: the new one is not born, none in flight is removed
            }
            if (CopyStandingSpell(owner, in request)) return;
            var tags = request.Tags | AugTag.PROJ;
            var stats = owner.Kit.Stats(request.Carrier);
            float speed = stats.Get(StatIds.SpellSpeed, tags);
            float range = request.Range > 0f ? request.Range
                : request.Duration > 0f ? speed * request.Duration : stats.Get(StatIds.SpellRange, tags);
            // Only the mother of a bound cast carries the passive size (Gros calibre); a child starts from the spell's own radius times its Scale.
            float baseRadius = bound && request.Generation > 0 ? stats.GetBase(StatIds.SpellRadius) : stats.Get(StatIds.SpellRadius, tags);
            float radius = request.Radius > 0f ? request.Radius : baseRadius * (bound && request.Scale > 0f ? request.Scale : 1f);
            float knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags);
            Vector3 dir = PlayerSimulation.Planar(request.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : owner.Facing;
            var previous = _carrier;
            _carrier = request.Carrier;
            _launchBound = bound;
            var spawned = CreateProjectile(owner.Id, request.Position, dir, tags, request.Generation, request.Damage, speed, radius, knockback, range);
            _launchBound = false;
            _carrier = previous;
            spawned.CastPending = true;
            if (bound)
            {
                spawned.LaunchId = request.LaunchId;
                spawned.Lineage = request.Lineage;
                spawned.Scale = request.Scale > 0f ? request.Scale : 1f;
                spawned.ScaleToMother = request.ScaleToMother > 0f ? request.ScaleToMother : 1f;
            }
            spawned.IgnoreTargetId = _impactTargetId;
            if (request.Carrier == Carrier.Strike) { spawned.Gauge = request.Damage / StrikeBoost(owner); spawned.AttackId = owner.CurrentStrikeId; } // the side shots of a blow fill the gauge of the others
            // A copy made at the cast (Fourche) is a spike too; what is born from an impact is a plain shot.
            if ((bound || (_impacting == 0 && request.Generation == 1)) && Carriers.IsSpell(request.Carrier)
                && owner.Kit.HasSpell(Carriers.SpellSlot(request.Carrier)))
            {
                var shape = owner.Kit.Spell(Carriers.SpellSlot(request.Carrier))?.shape;
                if (shape is SplitSpikeShape spike) { spawned.SplitShards = spike.shards; spawned.Frost = spike.Band; }
                if (shape is ZigzagShape zigzag) MakeZigzag(spawned, zigzag.turns, zigzag.damageShare);
            }
        }

        internal ProjectileState CreateProjectile(int ownerId, Vector3 position, Vector3 direction, AugTag tags, int generation,
            float damage, float speed, float radius, float knockback, float range)
        {
            var stats = GetPlayer(ownerId)?.Kit.Stats(_carrier);
            var p = new ProjectileState
            {
                Id = NextObjectId(), Carrier = _carrier, OwnerId = ownerId, Tags = tags, Generation = generation, Position = position,
                Direction = direction, Speed = speed, Radius = radius, Damage = damage * _castFactor, Knockback = knockback,
                RemainingDistance = range,
                BouncesLeft = stats != null ? Mathf.Max(0, Mathf.RoundToInt(stats.Get(StatIds.Bounces, tags))) : 0,
                BounceDamageFalloff = stats != null ? Mathf.Clamp01(stats.Get(StatIds.BounceDamageFalloff, tags)) : 0f,
                InitialRange = range,
            };
            if (stats != null)
            {
                p.PierceLeft = Mathf.Max(0, Mathf.RoundToInt(stats.Get(StatIds.Pierce, tags)));
                p.SeekTurnRate = Mathf.Max(0f, stats.Get(StatIds.SeekTurnRate, tags));
                p.SeekCone = Mathf.Clamp(stats.Get(StatIds.SeekCone, tags), 0f, 180f);
                p.BoomerangReturn = stats.Get(StatIds.BoomerangReturn, tags) > 0.5f;
                float factor = stats.Get(StatIds.BoomerangReturnDamage, tags);
                p.ReturnDamageFactor = factor > 0f ? factor : DefaultReturnDamageFactor;
                if (p.PierceLeft > 0 || p.BoomerangReturn || p.BouncesLeft > 0) p.HitIds = new List<int>(4);
            }
            if (stats != null) GiveBuildBehaviours(p, stats, tags);
            MakeRoom(ownerId);
            _pendingProjectiles.Add(p);
            return p;
        }

        /// <summary>True while a drop of a rain or a seed is made: it is born like a child, so it does not orbit, rain or follow the leash again.</summary>
        bool _childBirth;

        /// <summary>BUILDS: Avalanche, Semis, Fusion (every shot of the lineage) and Satellites, Laisse, Pluie (the shots born at the cast, not those born from an impact).</summary>
        void GiveBuildBehaviours(ProjectileState p, StatSheet stats, AugTag tags)
        {
            p.StartRadius = p.Radius;
            p.GrowRate = Mathf.Max(0f, stats.Get(StatIds.AvalancheGrowth, tags));
            p.SowStep = Mathf.Max(0f, stats.Get(StatIds.SowEvery, tags));
            p.Fusion = stats.Get(StatIds.Fusion, tags) > 0.5f;
            if (_impacting > 0 || _childBirth) return;
            var owner = GetPlayer(p.OwnerId);
            if (owner == null) return;
            if (stats.Get(StatIds.Leash, tags) > 0.5f) { p.Leash = true; p.LeashAim = owner.Aim; }
            if (stats.Get(StatIds.Satellites, tags) > 0.5f)
            {
                int others = 0;
                for (int i = 0; i < _pendingProjectiles.Count; i++) if (_pendingProjectiles[i].OwnerId == p.OwnerId && _pendingProjectiles[i].Orbiting) others++;
                for (int i = 0; i < _projectiles.Count; i++) if (_projectiles[i].Alive && _projectiles[i].OwnerId == p.OwnerId && _projectiles[i].Orbiting) others++;
                p.Orbiting = true;
                p.OrbitAngle = Mathf.Repeat(others * 137.5f, 360f);
            }
            else if (stats.Get(StatIds.Rain, tags) > 0.5f)
            {
                p.RainTime = RainRiseSeconds;
                p.RainYaw = Vector3.SignedAngle(owner.Aim, p.Direction, Vector3.up);
            }
        }

        const float RainRiseSeconds = 0.45f, RainDropGap = 0.16f, RainDistanceShare = 0.8f, OrbitRadius = 1.5f, OrbitDegreesPerSecond = 260f, OrbitSeconds = 6f;
        const float AvalancheMaxGrowth = 3f;

        /// <summary>Satellites: the owner casts again, every shot that turns around them leaves along the aim. True when there were some (the cast makes nothing new).</summary>
        internal bool ReleaseSatellites(PlayerSimulation owner, Carrier carrier, Vector3 aim)
        {
            bool any = false;
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive || !p.Orbiting || p.OwnerId != owner.Id || p.Carrier != carrier) continue;
                p.Orbiting = false;
                p.Direction = aim.sqrMagnitude > Epsilon ? PlayerSimulation.Planar(aim).normalized : p.Direction;
                p.RemainingDistance = Mathf.Max(1f, p.InitialRange);
                p.HitIds?.Clear();
                any = true;
            }
            return any;
        }

        /// <summary>One step of a shot that turns around its owner: returns the distance to the next place on the circle (the usual sweep then tests it).</summary>
        float OrbitStep(ProjectileState p, float dt)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) { p.Alive = false; return 0f; }
            p.OrbitTime += dt;
            if (p.OrbitTime >= OrbitSeconds) { p.Orbiting = false; p.Direction = owner.Aim; p.RemainingDistance = Mathf.Max(1f, p.InitialRange); return 0f; }
            p.OrbitAngle = Mathf.Repeat(p.OrbitAngle + OrbitDegreesPerSecond * dt, 360f);
            float a = p.OrbitAngle * Mathf.Deg2Rad;
            var to = owner.Position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (OrbitRadius + p.Radius);
            to.y = p.Position.y;
            Vector3 move = to - p.Position;
            float d = move.magnitude;
            if (d > Epsilon) p.Direction = move / d;
            return Mathf.Min(d, 12f);
        }

        /// <summary>Pluie: it has risen, now it falls where the caster aims now: itself on the spot and two more drops right after. False = nothing to do.</summary>
        void FallRain(ProjectileState p)
        {
            var owner = GetPlayer(p.OwnerId);
            p.RainTime = 0f;
            if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) { p.Alive = false; return; }
            Vector3 aim = Quaternion.AngleAxis(p.RainYaw, Vector3.up) * owner.Aim;
            aim = PlayerSimulation.Planar(aim).normalized;
            float distance = Mathf.Max(3f, p.InitialRange * RainDistanceShare);
            Vector3 at = owner.Position + aim * distance;
            if (Terrain != null && !Terrain.TryGetGroundHeight(at.x, at.z, out _)) at = owner.Position + aim * 3f;
            p.Position = new Vector3(at.x, p.Position.y, at.z);
            p.Direction = aim;
            p.RemainingDistance = 0f; // it lands this very step
            Vector3 side = new Vector3(-aim.z, 0f, aim.x);
            for (int k = 0; k < 2; k++)
                QueueDrop(p, p.Position + side * (k == 0 ? 0.9f : -0.9f), RainDropGap * (k + 1));
        }

        void QueueDrop(ProjectileState mother, Vector3 at, float delay)
        {
            if (mother.LaunchId > 0 && LiveInLaunch(mother.LaunchId) >= (GetPlayer(mother.OwnerId)?.Tuning.maxObjectsPerLaunch ?? 40)) return;
            for (int i = 0; i < MaxRecasts; i++)
            {
                if (_recasts[i].Active) continue;
                _recasts[i] = new Recast
                {
                    Active = true, OwnerId = mother.OwnerId, TimeLeft = delay, Direction = mother.Direction, Carrier = mother.Carrier, Tags = mother.Tags,
                    Damage = mother.Damage * 0.8f, Speed = mother.Speed, Radius = mother.Radius, Knockback = mother.Knockback, Range = 0.02f,
                    Lineage = mother.Lineage, Scale = mother.Scale, ScaleToMother = 1f, LaunchId = mother.LaunchId, Start = at, FromOwner = false, Drop = true,
                };
                return;
            }
        }

        /// <summary>Avalanche: it grows while it rolls, and what it rolls over (crates, destructible blocks) goes with it.</summary>
        void GrowAndCarry(ProjectileState p, float travel)
        {
            if (p.StartRadius <= 0f) p.StartRadius = p.Radius;
            p.Radius = Mathf.Min(p.Radius + p.StartRadius * p.GrowRate * travel, p.StartRadius * AvalancheMaxGrowth);
            var terrain = Terrain;
            if (terrain == null) return;
            Vector3 front = p.Position + p.Direction * (travel + p.Radius * 0.5f);
            float reach = p.Radius + 0.25f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(front.x - reach)), x1 = Mathf.Min(terrain.Width - 1, Mathf.FloorToInt(front.x + reach));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(front.z - reach)), z1 = Mathf.Min(terrain.Depth - 1, Mathf.FloorToInt(front.z + reach));
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Mathf.Max(Mathf.Max(cx - front.x, front.x - (cx + 1)), 0f);
                    float dz = Mathf.Max(Mathf.Max(cz - front.z, front.z - (cz + 1)), 0f);
                    if (dx * dx + dz * dz > reach * reach) continue;
                    bool wasPillar = terrain.TemporaryAt(cx, cz) == TemporaryKind.Pillar;
                    int pillarOwner = wasPillar ? TemporaryOwner(cx, cz) : -1;
                    if (!terrain.DestroyBlock(cx, cz)) continue;
                    ForgetTemporary(cx, cz);
                    if (wasPillar) BurstPillar(pillarOwner, cx, cz);
                    EmitTerrainChanged(terrain, p.OwnerId, cx, cz, 0);
                }
        }

        /// <summary>Laisse: the shot turns by as much as its caster turned the aim since the last step (a fan stays a fan).</summary>
        void FollowLeash(ProjectileState p, float dt)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            float turn = Mathf.Clamp(Vector3.SignedAngle(p.LeashAim, owner.Aim, Vector3.up), -360f * dt, 360f * dt);
            p.LeashAim = Quaternion.AngleAxis(turn, Vector3.up) * p.LeashAim;
            if (Mathf.Abs(turn) > 1e-3f) p.Direction = Quaternion.AngleAxis(turn, Vector3.up) * p.Direction;
        }

        /// <summary>Fusion: two shots of the same owner that touch (and are no newborns) make one bigger: the older one swallows the other.</summary>
        void FuseShots()
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var a = _projectiles[i];
                if (!a.Alive || !a.Fusion || a.Age < 0.35f || a.Fused >= 3) continue;
                for (int j = i + 1; j < _projectiles.Count; j++)
                {
                    var b = _projectiles[j];
                    if (!b.Alive || !b.Fusion || b.OwnerId != a.OwnerId || b.Age < 0.35f || b.Orbiting != a.Orbiting) continue;
                    float reach = (a.Radius + b.Radius) * 0.9f;
                    if (PlayerSimulation.Planar(a.Position - b.Position).sqrMagnitude > reach * reach) continue;
                    a.Radius = Mathf.Sqrt(a.Radius * a.Radius + b.Radius * b.Radius);
                    a.Damage = Mathf.Max(a.Damage, b.Damage) + Mathf.Min(a.Damage, b.Damage) * 0.5f;
                    a.Scale = Mathf.Max(a.Scale, b.Scale) * 1.25f;
                    a.RemainingDistance = Mathf.Max(a.RemainingDistance, b.RemainingDistance);
                    a.Lineage |= b.Lineage;
                    a.Fused += b.Fused + 1;
                    b.Alive = false; // swallowed: no landing
                    if (a.Fused >= 3) break;
                }
            }
        }

        void DispatchTravel(ProjectileState p)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            _childBirth = true; // a seed is a child: it does not orbit, rain or follow the leash
            Trigger(owner, TriggerKind.OnTravel, p.Carrier, new TriggerArgs
            {
                SubjectTags = p.Tags, SubjectId = p.Id, TargetId = -1, Generation = p.Generation, Chain = p.SowCount,
                Position = p.Position, Direction = p.Direction, Amount = p.Damage, Lineage = p.Lineage, Scale = p.Scale, LaunchId = p.LaunchId,
            });
            _childBirth = false;
        }

        /// <summary>True while a projectile of a cast (BUILDS.md) is created: its bound is the 40 objects of the cast, not the 60 of the player.</summary>
        bool _launchBound;

        /// <summary>Objects of a cast alive now: its shots in flight or about to fly, and its echoes waiting.</summary>
        internal int LiveInLaunch(int launchId)
        {
            int n = 0;
            for (int i = 0; i < _projectiles.Count; i++) if (_projectiles[i].Alive && _projectiles[i].LaunchId == launchId) n++;
            for (int i = 0; i < _pendingProjectiles.Count; i++) if (_pendingProjectiles[i].Alive && _pendingProjectiles[i].LaunchId == launchId) n++;
            for (int i = 0; i < MaxRecasts; i++) if (_recasts[i].Active && _recasts[i].LaunchId == launchId) n++;
            for (int i = 0; i < _tornadoes.Count; i++) if (_tornadoes[i].Launch == launchId) n++;
            for (int i = 0; i < _walls.Count; i++) if (_walls[i].Launch == launchId) n++;
            for (int i = 0; i < _waves.Count; i++) if (_waves[i].Launch == launchId) n++;
            for (int i = 0; i < _lines.Count; i++) if (_lines[i].Launch == launchId) n++;
            for (int i = 0; i < _pendingCasts.Count; i++) if (_pendingCasts[i].Launch == launchId) n++;
            for (int i = 0; i < MaxStandingRecasts; i++) if (_standingRecasts[i].Active && _standingRecasts[i].Source.Launch == launchId) n++;
            return n + LiveInLot3(launchId);
        }

        // GDD 4.3 rule 7: at most N offensive objects per player, the oldest one goes first. A cast of BUILDS.md is bound by its own 40 instead.
        void MakeRoom(int ownerId)
        {
            if (_launchBound) return;
            var owner = GetPlayer(ownerId);
            int max = owner != null ? Mathf.Max(1, owner.Tuning.maxObjectsPerPlayer) : 60;
            int alive = 0;
            ProjectileState oldest = null;
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var q = _projectiles[i];
                if (!q.Alive || q.OwnerId != ownerId) continue;
                alive++;
                if (oldest == null) oldest = q;
            }
            for (int i = 0; i < _pendingProjectiles.Count; i++)
            {
                var q = _pendingProjectiles[i];
                if (!q.Alive || q.OwnerId != ownerId) continue;
                alive++;
                if (oldest == null) oldest = q;
            }
            if (alive >= max && oldest != null) oldest.Alive = false;
        }

        const float DefaultReturnDamageFactor = 0.7f;

        /// <summary>The direction of a blow turned by at most <paramref name="maxDegrees"/> toward the nearest living enemy that lies inside the cone and the reach.</summary>
        internal Vector3 SeekDirection(PlayerSimulation striker, Vector3 direction, float cone, float maxDegrees, float reach)
        {
            Vector3 forward = PlayerSimulation.Planar(direction);
            if (forward.sqrMagnitude < Epsilon) return direction;
            forward.Normalize();
            float bestSqr = reach * reach;
            Vector3 best = Vector3.zero;
            bool found = false;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == striker || target.State != PlayerLifeState.Alive) continue;
                Vector3 to = PlayerSimulation.Planar(target.Position - striker.Position);
                float sqr = to.sqrMagnitude;
                if (sqr < Epsilon || sqr >= bestSqr || Vector3.Angle(forward, to) > cone) continue;
                bestSqr = sqr;
                best = to;
                found = true;
            }
            if (!found) return direction;
            return Vector3.RotateTowards(forward, best / Mathf.Sqrt(bestSqr), maxDegrees * Mathf.Deg2Rad, 0f).normalized;
        }

        /// <summary>Turns the projectile toward the nearest living enemy inside its cone (AUG_PROJ_SEEK). Never its owner, never a target it already hit.</summary>
        void ApplySeek(ProjectileState p, float dt)
        {
            float cosCone = Mathf.Cos(p.SeekCone * Mathf.Deg2Rad);
            Vector3 forward = PlayerSimulation.Planar(p.Direction);
            if (forward.sqrMagnitude < Epsilon) return;
            forward.Normalize();
            float bestSqr = float.MaxValue;
            Vector3 best = Vector3.zero;
            bool found = false;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target.Id == p.OwnerId || target.Id == p.IgnoreTargetId || target.State != PlayerLifeState.Alive || p.HasHit(target.Id)) continue;
                Vector3 to = PlayerSimulation.Planar(target.Position - p.Position);
                float sqr = to.sqrMagnitude;
                if (sqr < Epsilon || sqr >= bestSqr) continue;
                if (Vector3.Dot(forward, to) < cosCone * Mathf.Sqrt(sqr)) continue;
                bestSqr = sqr;
                best = to;
                found = true;
            }
            if (!found) return;
            p.Direction = Vector3.RotateTowards(forward, best / Mathf.Sqrt(bestSqr), p.SeekTurnRate * Mathf.Deg2Rad * dt, 0f).normalized;
        }

        /// <summary>Return leg of a boomerang: aims at the owner's current position. False when the projectile is over (arrived, or the owner is gone).</summary>
        bool SteerToOwner(ProjectileState p)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive) return false;
            Vector3 to = PlayerSimulation.Planar(owner.Position - p.Position);
            float distance = to.magnitude;
            if (distance <= owner.HitRadius + p.Radius) return false;
            p.Direction = to / distance;
            return true;
        }

        ProjectileState FindProjectile(int id)
        {
            for (int i = 0; i < _projectiles.Count; i++) if (_projectiles[i].Id == id) return _projectiles[i];
            for (int i = 0; i < _pendingProjectiles.Count; i++) if (_pendingProjectiles[i].Id == id) return _pendingProjectiles[i];
            return null;
        }

        // ---- Zones, trails ----

        void SpawnZone(PlayerSimulation owner, in SpawnRequest request)
        {
            var spec = new TrailSpec
            {
                Active = true, OwnerId = owner.Id, GroupId = NextObjectId(), Carrier = request.Carrier, Tags = request.Tags, Generation = request.Generation,
                Duration = request.Duration, DamagePerSecond = request.Damage, Radius = request.Radius,
            };
            float spacing = owner.Tuning.zoneSegmentSpacing;
            if (request.Follow == FollowKind.None) { AddZone(in spec, request.Position); return; }
            if (request.Follow == FollowKind.Owner)
            {
                // Dash trail: laid along the path while the owner dashes (StepDashTrails). First segment at the start.
                _dashTrails[owner.Id] = spec;
                _dashTrailCarry[owner.Id] = spacing;
                return;
            }
            var subject = FindProjectile(request.FollowSubjectId);
            if (subject == null) return;
            subject.Trail = spec;
            subject.TrailCarry = spacing;
        }

        void AddZone(in TrailSpec spec, Vector3 position)
        {
            if (spec.Duration <= 0f) return;
            for (int i = 0; i < _zones.Length; i++)
            {
                var z = _zones[i];
                if (z.Active) continue;
                z.Active = true;
                z.Id = NextObjectId();
                z.GroupId = spec.GroupId;
            z.Carrier = spec.Carrier;
                z.OwnerId = spec.OwnerId;
                z.Tags = spec.Tags;
                z.Generation = spec.Generation;
                z.Position = position;
                z.Radius = spec.Radius;
                z.DamagePerSecond = spec.DamagePerSecond;
                z.Duration = spec.Duration;
                z.Remaining = spec.Duration;
                Emit(new GameplayEvent(GameplayEventKind.ZoneStarted, spec.OwnerId, -1, z.Id, spec.Tags, position, Vector3.zero, spec.Radius));
                return;
            }
        }

        /// <summary>Drops a zone segment every <c>zoneSegmentSpacing</c> metres along from -> to. <paramref name="carry"/> = distance since the last drop.</summary>
        void DropSegments(Vector3 from, Vector3 to, ref float carry, in TrailSpec spec)
        {
            float spacing = Mathf.Max(0.05f, GetPlayer(spec.OwnerId)?.Tuning.zoneSegmentSpacing ?? 0.5f);
            Vector3 d = to - from;
            float length = d.magnitude;
            Vector3 dir = length > 1e-6f ? d / length : Vector3.zero;
            float remaining = length;
            float need = spacing - carry;
            while (need <= remaining)
            {
                AddZone(in spec, from + dir * (length - remaining + need));
                remaining -= need;
                need = spacing;
            }
            carry = spacing - need + remaining;
        }

        void StepDashTrails()
        {
            for (int i = 0; i < _dashTrails.Count; i++)
            {
                var spec = _dashTrails[i];
                if (!spec.Active) continue;
                var p = _players[i];
                float carry = _dashTrailCarry[i];
                DropSegments(p.PreviousPosition, p.Position, ref carry, in spec);
                _dashTrailCarry[i] = carry;
                if (p.Action != PlayerAction.Dash || p.State != PlayerLifeState.Alive) _dashTrails[i] = default;
            }
        }

        /// <summary>
        /// Zones live and hurt at every step: a target inside takes dps x dt (the last step of a zone only its remaining time),
        /// so entering late or leaving early costs in proportion. The Hit event stays grouped: once per target and trail
        /// every zoneTickInterval, carrying the damage dealt since the previous one.
        /// </summary>
        void StepZones(float dt)
        {
            if (!HazardsEnabled) return;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target.State != PlayerLifeState.Alive) continue;
                _groupScratch.Clear();
                _amountScratch.Clear();
                AugTag lastTags = AugTag.None;
                for (int i = 0; i < _zones.Length; i++)
                {
                    var z = _zones[i];
                    if (!z.Active || z.OwnerId == target.Id || z.DamagePerSecond <= 0f) continue;
                    float reach = z.Radius + target.HitRadius;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - z.Position);
                    if (offset.sqrMagnitude > reach * reach || Mathf.Abs(target.Position.y - z.Position.y) > target.Tuning.bodyHeight) continue;
                    float amount = z.DamagePerSecond * Mathf.Min(dt, z.Remaining);
                    int seen = _groupScratch.IndexOf(z.GroupId);
                    if (seen >= 0) { if (amount > _amountScratch[seen]) _amountScratch[seen] = amount; continue; }
                    _groupScratch.Add(z.GroupId);
                    _amountScratch.Add(amount);
                    var hit = new HitInfo { AttackerId = z.OwnerId, Carrier = z.Carrier, SubjectId = z.GroupId, Tags = z.Tags, Generation = z.Generation, Damage = amount };
                    if (!target.ReceiveHit(hit)) continue;
                    AccumulateZoneDamage(target.Id, in hit);
                    lastTags = hit.Tags;
                    if (target.Health <= 0f) break;
                }
                if (target.Health <= 0f && target.State == PlayerLifeState.Alive)
                {
                    FlushZoneDamage(target.Id);
                    target.Die(DeathCause.Health, target.LastAttackerId, lastTags);
                }
            }
            for (int i = 0; i < _zones.Length; i++)
            {
                var z = _zones[i];
                if (!z.Active) continue;
                z.Remaining -= dt;
                if (z.Remaining <= 0f) z.Active = false;
            }
            _zoneTimer += dt;
            if (_zoneTimer < _zoneTickInterval) return;
            _zoneTimer -= _zoneTickInterval;
            FlushZoneDamage(-1);
        }

        void AccumulateZoneDamage(int targetId, in HitInfo hit)
        {
            for (int i = 0; i < _zoneDamage.Count; i++)
            {
                var d = _zoneDamage[i];
                if (d.TargetId != targetId || d.GroupId != hit.SubjectId) continue;
                d.Amount += hit.Damage;
                _zoneDamage[i] = d;
                return;
            }
            _zoneDamage.Add(new ZoneDamage { TargetId = targetId, OwnerId = hit.AttackerId, GroupId = hit.SubjectId, Carrier = hit.Carrier, Tags = hit.Tags, Generation = hit.Generation, Amount = hit.Damage });
        }

        /// <summary>Emits the grouped Hit events (and OnHit) of the damage dealt so far; <paramref name="targetId"/> -1 = every target.</summary>
        void FlushZoneDamage(int targetId)
        {
            for (int i = 0; i < _zoneDamage.Count; )
            {
                var d = _zoneDamage[i];
                if (targetId >= 0 && d.TargetId != targetId) { i++; continue; }
                _zoneDamage.RemoveAt(i);
                var target = GetPlayer(d.TargetId);
                var attacker = GetPlayer(d.OwnerId);
                if (target == null || d.Amount <= 0f) continue;
                Emit(new GameplayEvent(GameplayEventKind.Hit, d.OwnerId, target.Id, d.GroupId, d.Tags, target.Position, Vector3.zero, d.Amount, continuous: true));
                if (attacker != null) ApplyPassives(attacker, target, new HitInfo { AttackerId = d.OwnerId, SubjectId = d.GroupId, Carrier = d.Carrier, Tags = d.Tags & ~Families, Generation = d.Generation, Damage = d.Amount }); // the cards of a zone
                if (attacker != null) Trigger(attacker, TriggerKind.OnHit, d.Carrier, new TriggerArgs
                {
                    SubjectTags = d.Tags, SubjectId = d.GroupId, TargetId = target.Id, Generation = d.Generation,
                    Position = target.Position, Direction = Vector3.zero, Amount = d.Amount,
                });
            }
        }

        // ---- Explosions ----

        void ResolveExplosions()
        {
            for (int e = 0; e < _pendingExplosions.Count; e++)
            {
                var r = _pendingExplosions[e];
                if (r.OwnerId < 0) { ResolveHazard(in r); continue; }
                var owner = GetPlayer(r.OwnerId);
                if (owner == null || owner.IsRemoved) continue;
                Emit(new GameplayEvent(GameplayEventKind.Explosion, owner.Id, -1, 0, r.Tags, r.Position, Vector3.zero, r.Radius));
                DestroyTerrainBlocks(owner, in r);
                BreakShadowsAlong(owner.Id, r.Position, r.Position, r.Radius);
                // Effects reacting to an explosion queue theirs at the end of this list: handled by the same loop.
                Trigger(owner, TriggerKind.OnExplosion, r.Carrier, new TriggerArgs
                {
                    SubjectTags = r.Tags, TargetId = -1, Generation = r.Generation, Position = r.Position, Radius = r.Radius, Amount = r.Damage,
                    Lineage = r.Lineage, Scale = r.Scale, LaunchId = r.LaunchId,
                });
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - r.Position);
                    float reach = r.Radius + target.HitRadius;
                    if (offset.sqrMagnitude > reach * reach) continue;
                    float distance = offset.magnitude;
                    var hit = new HitInfo
                    {
                        AttackerId = owner.Id, Carrier = r.Carrier, SubjectId = 0, Tags = r.Tags, Generation = r.Generation, Damage = r.Damage,
                        Knockback = owner.Tuning.explosionKnockback, LaunchId = r.LaunchId,
                        Direction = distance > Epsilon ? offset / distance : Vector3.zero,
                    };
                    ApplyHit(owner, target, hit);
                }
            }
            _pendingExplosions.Clear();
        }

        // ---- Terrain: destruction and temporary cells ----

        /// <summary>
        /// Destroys the destructible blocks an explosion touches (plan distance from its centre to the cell
        /// within <see cref="ExplosionContactReach"/>), or every one of its radius if the owner has DrillBlocks above 0.
        /// Walks only the cells of the bounding rectangle; no allocation.
        /// </summary>
        void DestroyTerrainBlocks(PlayerSimulation owner, in SpawnRequest r)
        {
            var terrain = Terrain;
            if (terrain == null) return;
            float reach = ExplosionContactReach;
            if (owner != null && owner.Stats.Get(StatIds.DrillBlocks, r.Tags) > 0.5f) reach = Mathf.Max(reach, r.Radius);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(r.Position.x - reach)), x1 = Mathf.Min(terrain.Width - 1, Mathf.FloorToInt(r.Position.x + reach));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(r.Position.z - reach)), z1 = Mathf.Min(terrain.Depth - 1, Mathf.FloorToInt(r.Position.z + reach));
            float reachSqr = reach * reach;
            for (int cz = z0; cz <= z1; cz++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Mathf.Max(Mathf.Max(cx - r.Position.x, r.Position.x - (cx + 1)), 0f);
                    float dz = Mathf.Max(Mathf.Max(cz - r.Position.z, r.Position.z - (cz + 1)), 0f);
                    if (dx * dx + dz * dz > reachSqr) continue;
                    bool wasPillar = terrain.TemporaryAt(cx, cz) == TemporaryKind.Pillar;
                    int pillarOwner = wasPillar ? TemporaryOwner(cx, cz) : -1;
                    if (!terrain.DestroyBlock(cx, cz)) continue;
                    ForgetTemporary(cx, cz);
                    if (wasPillar) BurstPillar(pillarOwner, cx, cz);
                    EmitTerrainChanged(terrain, owner != null ? owner.Id : -1, cx, cz, 0);
                }
            }
        }

        void EmitTerrainChanged(ITerrain terrain, int ownerId, int cx, int cz, int what)
        {
            float y = terrain.TryGetGroundHeight(cx + 0.5f, cz + 0.5f, out float ground) ? ground : 0f;
            Emit(new GameplayEvent(GameplayEventKind.TerrainChanged, ownerId, -1, what, AugTag.TERRAIN, new Vector3(cx + 0.5f, y, cz + 0.5f), Vector3.zero));
        }

        void ForgetTemporary(int cx, int cz)
        {
            for (int i = 0; i < _temporaries.Length; i++)
                if (_temporaries[i].Used && _temporaries[i].Cx == cx && _temporaries[i].Cz == cz) _temporaries[i].Used = false;
        }

        /// <summary>Lays temporary terrain (ITerrainWorld). See the interface for the line and quota rules.</summary>
        public bool PlaceTerrain(int ownerId, Vector3 position, Vector3 direction, TemporaryKind kind,
            float seconds, int maxPerOwner, float lineLength)
        {
            var terrain = Terrain;
            if (terrain == null || kind == TemporaryKind.None || seconds <= 0f) return false;
            Vector3 dir = PlayerSimulation.Planar(direction);
            float length = dir.magnitude;
            dir = length > Epsilon ? dir / length : Vector3.zero;
            int max = Mathf.Max(1, maxPerOwner);
            if (lineLength <= 0f)
            {
                // Impact against a wall: the direction is the bounced one (away from the wall), so the cell in front of
                // the wall is on the + side; shot into the open, the impact sits in the face of the block on the - side.
                if (TryPlaceCell(terrain, ownerId, Mathf.FloorToInt(position.x - dir.x * ImpactBackoff),
                        Mathf.FloorToInt(position.z - dir.z * ImpactBackoff), kind, seconds, max)) return true;
                if (TryPlaceCell(terrain, ownerId, Mathf.FloorToInt(position.x + dir.x * ImpactBackoff),
                        Mathf.FloorToInt(position.z + dir.z * ImpactBackoff), kind, seconds, max)) return true;
                if (TryPlaceCell(terrain, ownerId, Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.z), kind, seconds, max)) return true;
                // The strong moment of a spell happens on a body: the block rises behind it.
                return _inMoment && TryPlaceCell(terrain, ownerId, Mathf.FloorToInt(position.x + dir.x * MomentBlockBehind),
                    Mathf.FloorToInt(position.z + dir.z * MomentBlockBehind), kind, seconds, max);
            }
            bool placed = false;
            int lastX = int.MinValue, lastZ = int.MinValue;
            int steps = Mathf.CeilToInt(lineLength / TerrainLineStep);
            for (int s = 0; s <= steps; s++)
            {
                float d = Mathf.Min(s * TerrainLineStep, lineLength);
                int cx = Mathf.FloorToInt(position.x + dir.x * d), cz = Mathf.FloorToInt(position.z + dir.z * d);
                if (cx == lastX && cz == lastZ) continue;
                lastX = cx; lastZ = cz;
                placed |= TryPlaceCell(terrain, ownerId, cx, cz, kind, seconds, max);
            }
            return placed;
        }

        bool TryPlaceCell(ITerrain terrain, int ownerId, int cx, int cz, TemporaryKind kind, float seconds, int max)
        {
            if (cx < 0 || cz < 0 || cx >= terrain.Width || cz >= terrain.Depth) return false;
            if (kind == TemporaryKind.Pillar && PlayerTouchesCell(cx, cz)) return false;
            if (terrain.TemporaryAt(cx, cz) == kind)
            {
                // Same cell laid again (second dash on the same line): refresh the existing entry instead of refusing.
                for (int i = 0; i < _temporaries.Length; i++)
                {
                    ref var t = ref _temporaries[i];
                    if (!t.Used || t.Cx != cx || t.Cz != cz || t.Kind != kind) continue;
                    t.Expiry = _simTime + seconds;
                    t.Tags = _placeTags;
                    t.Sequence = _temporarySequence++;
                    t.OwnerId = ownerId;
                    return true;
                }
            }
            if (!terrain.PlaceTemporary(cx, cz, kind)) return false;

            // Quota: with the new cell the owner has at most max of this kind, the oldest goes first.
            while (true)
            {
                int count = 0, oldest = -1;
                for (int i = 0; i < _temporaries.Length; i++)
                {
                    ref var t = ref _temporaries[i];
                    if (!t.Used || t.OwnerId != ownerId || t.Kind != kind) continue;
                    count++;
                    if (oldest < 0 || t.Sequence < _temporaries[oldest].Sequence) oldest = i;
                }
                if (count < max) break;
                ExpireTemporary(terrain, oldest);
            }

            int slot = -1;
            for (int i = 0; i < _temporaries.Length; i++) if (!_temporaries[i].Used) { slot = i; break; }
            if (slot < 0)
            {
                slot = 0;
                for (int i = 1; i < _temporaries.Length; i++) if (_temporaries[i].Sequence < _temporaries[slot].Sequence) slot = i;
                ExpireTemporary(terrain, slot);
            }
            _temporaries[slot] = new TemporaryCell
            {
                Used = true, Cx = cx, Cz = cz, OwnerId = ownerId, Kind = kind, Tags = _placeTags, Sequence = _temporarySequence++, Expiry = _simTime + seconds,
            };
            EmitTerrainChanged(terrain, ownerId, cx, cz, 1);
            return true;
        }

        /// <summary>True if a living player's body (circle of its body radius) overlaps the cell.</summary>
        bool PlayerTouchesCell(int cx, int cz)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                float dx = Mathf.Max(Mathf.Max(cx - p.Position.x, p.Position.x - (cx + 1)), 0f);
                float dz = Mathf.Max(Mathf.Max(cz - p.Position.z, p.Position.z - (cz + 1)), 0f);
                float r = p.Tuning.bodyRadius;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        void ExpireTemporary(ITerrain terrain, int index)
        {
            var t = _temporaries[index];
            _temporaries[index].Used = false;
            if (terrain == null || !terrain.RemoveTemporary(t.Cx, t.Cz)) return;
            EmitTerrainChanged(terrain, t.OwnerId, t.Cx, t.Cz, 2);
            if (t.Kind == TemporaryKind.Pillar) BurstPillar(t.OwnerId, t.Cx, t.Cz);
        }

        /// <summary>Advances simulation time, expires temporary cells, forgets those the terrain already lost (destroyed, collapsed).</summary>
        void StepTemporaryTerrain(float dt)
        {
            _simTime += dt;
            var terrain = Terrain;
            for (int i = 0; i < _temporaries.Length; i++)
            {
                ref var t = ref _temporaries[i];
                if (!t.Used) continue;
                if (terrain == null || terrain.TemporaryAt(t.Cx, t.Cz) != t.Kind) { t.Used = false; continue; }
                if (_simTime + 1e-4 >= t.Expiry) ExpireTemporary(terrain, i);
            }
        }

        /// <summary>Forgets every temporary cell and removes it from the terrain (new round, after Terrain.Reset). No event.</summary>
        public void ClearTemporaryTerrain()
        {
            var terrain = Terrain;
            for (int i = 0; i < _temporaries.Length; i++)
            {
                if (!_temporaries[i].Used) continue;
                terrain?.RemoveTemporary(_temporaries[i].Cx, _temporaries[i].Cz);
                _temporaries[i].Used = false;
            }
        }

        internal int NextObjectId() => _nextObjectId++;

        internal void Emit(in GameplayEvent e) => Events?.OnGameplayEvent(e);

        /// <summary>Facing, bent toward the nearest living enemy inside the assist cone (GDD §2.1). Ties: lowest id.</summary>
        internal Vector3 AssistAim(PlayerSimulation self, Vector3 facing)
        {
            float halfAngle = self.Tuning.aimAssistAngle;
            float range = self.Tuning.aimAssistRange;
            float bestDistance = float.MaxValue;
            Vector3 best = facing;
            for (int i = 0; i < _players.Count; i++)
            {
                var other = _players[i];
                if (other == self || other.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(other.Position - self.Position);
                float distance = offset.magnitude;
                if (distance < Epsilon || distance > range) continue;
                if (distance >= bestDistance) continue; // strictly nearer only: ties keep the lowest id
                if (Vector3.Angle(facing, offset) > halfAngle) continue;
                bestDistance = distance;
                best = offset / distance;
            }
            return best;
        }

        const int SeparationPasses = 2;
        const float LineOfSightSpacing = 0.25f;

        /// <summary>
        /// Soft player-vs-player collision: pairs of living, standing players whose body circles overlap are each pushed
        /// half of the overlap (pairs in id order, deterministic). A dashing player passes through; a falling or dead one is
        /// ignored; exactly coincident centres have no direction and are left alone. Pushes go through the terrain collision.
        /// </summary>
        void SeparatePlayers()
        {
            for (int pass = 0; pass < SeparationPasses; pass++)
            {
                for (int i = 0; i < _players.Count; i++)
                {
                    var a = _players[i];
                    if (a.State != PlayerLifeState.Alive || a.Action == PlayerAction.Dash) continue;
                    for (int j = i + 1; j < _players.Count; j++)
                    {
                        var b = _players[j];
                        if (b.State != PlayerLifeState.Alive || b.Action == PlayerAction.Dash) continue;
                        if (Mathf.Abs(a.Position.y - b.Position.y) > a.Tuning.bodyHeight) continue;
                        float dx = b.Position.x - a.Position.x, dz = b.Position.z - a.Position.z;
                        float minDistance = a.Tuning.bodyRadius + b.Tuning.bodyRadius;
                        float sqr = dx * dx + dz * dz;
                        if (sqr >= minDistance * minDistance || sqr < Epsilon * Epsilon) continue;
                        float distance = Mathf.Sqrt(sqr);
                        float push = (minDistance - distance) * 0.5f;
                        float nx = dx / distance, nz = dz / distance;
                        a.Nudge(-nx * push, -nz * push);
                        b.Nudge(nx * push, nz * push);
                    }
                }
            }
        }

        /// <summary>
        /// Line of sight for melee: samples the segment attacker to target at torso height (from a step above the feet to 60% of
        /// the body). A wall, a cover or a mound side on the segment cuts it; low blocks the player can step over do not.
        /// </summary>
        bool HasLineOfSight(PlayerSimulation from, PlayerSimulation to) => HasLineOfSight(from.Position, to.Position, from.Tuning);

        bool HasLineOfSight(Vector3 from, Vector3 to, PlayerTuning tuning)
        {
            var terrain = Terrain;
            if (terrain == null) return true;
            float dx = to.x - from.x, dz = to.z - from.z;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            int n = Mathf.CeilToInt(length / LineOfSightSpacing);
            float bottom = tuning.stepHeight + TerrainCollision.StepSlack;
            float top = Mathf.Max(bottom + 0.1f, tuning.bodyHeight * 0.6f);
            for (int i = 1; i < n; i++)
            {
                float k = (float)i / n;
                if (SolidAt(terrain, from.x + dx * k, from.z + dz * k, from.y, bottom, top)) return false;
            }
            return true;
        }

        void ResolveStrikes()
        {
            for (int a = 0; a < _players.Count; a++)
            {
                var attacker = _players[a];
                if (attacker.State != PlayerLifeState.Alive || attacker.Action != PlayerAction.StrikeActive) continue;
                const AugTag tags = AugTag.MELEE;
                var stats = attacker.Kit.Stats(Carrier.Strike);
                float range = stats.Get(StatIds.StrikeRange, tags);
                float halfArc = stats.Get(StatIds.StrikeArc, tags) * 0.5f;
                var weapon = attacker.Kit.Weapon;
                if (weapon != null && weapon.kind != WeaponKind.Melee) continue;
                float ahead = range - attacker.LungeInReach; // the same reach, from where he is now
                bool trio = CardOn(attacker.Loadout, DiscTrioId);
                if (weapon != null && weapon.breaksBlocks) BreakBlocksInArc(attacker, ahead, halfArc);
                if (stats.Get(StatIds.StrikeReflect, tags) > 0.5f) ReflectProjectiles(attacker, ahead, weapon != null && weapon.lineWidth > 0f ? 20f : halfArc);
                Arena?.TryCatch(attacker, ahead, halfArc);
                BreakShadowsInArc(attacker, ahead, weapon != null && weapon.lineWidth > 0f ? 20f : halfArc);
                StrikePowder(attacker, ahead, weapon != null && weapon.lineWidth > 0f ? 20f : halfArc);
                StrikeMirrors(attacker, ahead, weapon != null && weapon.lineWidth > 0f ? 20f : halfArc);
                StrikeSliders(attacker, ahead, weapon != null && weapon.lineWidth > 0f ? 20f : halfArc);
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (attacker.State != PlayerLifeState.Alive) break; // killed by a reflect earlier in this strike
                    if (target == attacker || target.State != PlayerLifeState.Alive || attacker.HasStrikeHit(target.Id)) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - attacker.Position);
                    float distance = offset.magnitude;
                    float multiplier = 1f;
                    Vector3 pushDirection = distance > Epsilon ? offset / distance : attacker.ActionDirection;
                    bool reached = StrikeReaches(attacker, target, weapon, range, halfArc, offset, distance, ref multiplier, ref pushDirection);
                    if (!reached && trio)
                    {
                        // Trio: the blow also leaves at +-30 degrees, weaker (60 %)
                        Vector3 basePush = pushDirection;
                        for (int side = -1; side <= 1 && !reached; side += 2)
                        {
                            multiplier = 1f;
                            pushDirection = basePush;
                            reached = StrikeReaches(attacker, target, weapon, range, halfArc, offset, distance, ref multiplier, ref pushDirection, Quaternion.Euler(0f, 30f * side, 0f) * attacker.ActionDirection);
                            if (reached) multiplier *= 0.6f;
                        }
                    }
                    if (!reached) continue;
                    if (!HasLineOfSight(attacker, target) || CrossesMirror(attacker.Position, target.Position, 0f)) continue;
                    if (target.IsParrying && !target.IsInvulnerable)
                    {
                        attacker.RegisterStrikeHit(target.Id);
                        ParryStrike(attacker, target);
                        continue;
                    }
                    var hit = new HitInfo
                    {
                        Carrier = Carrier.Strike,
                        AttackerId = attacker.Id, SubjectId = attacker.CurrentStrikeId, Tags = tags, Generation = 0,
                        Damage = Mathf.Min(stats.Get(StatIds.StrikeDamage, tags) * multiplier, attacker.Tuning.maxHitDamage),
                        Knockback = (weapon != null && weapon.thirdKnockback > 0f && attacker.StrikeChain % 3 == 0
                            ? weapon.thirdKnockback : stats.Get(StatIds.StrikeKnockback, tags)) * stats.Get(StatIds.Knockback, tags),
                        Direction = pushDirection, Gauge = stats.GetBase(StatIds.StrikeDamage) * multiplier, AttackId = attacker.CurrentStrikeId,
                    };
                    if (ApplyHit(attacker, target, hit))
                    {
                        attacker.RegisterStrikeHit(target.Id);
                        DispatchCarrierImpact(attacker, Carrier.Strike, AugTag.MELEE, attacker.CurrentStrikeId, target.Id, target.Position, hit.Direction, hit.Damage);
                    }
                }
            }
        }

        void StepProjectiles(float dt)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive) continue;
                ApplyMagnets(p, dt);
                if (p.Carrier == Carrier.Strike && p.Generation == 0) // a shot of the weapon that reflects (Reflet) sends back what it touches
                {
                    var shooter = GetPlayer(p.OwnerId);
                    if (shooter != null && !shooter.IsRemoved && shooter.Kit.Stats(Carrier.Strike).Get(StatIds.StrikeReflect, AugTag.MELEE) > 0.5f)
                        ReflectProjectiles(shooter, p.Radius + 0.5f + p.Speed * dt * 2f, 180f, p.Position, p.Direction); // wide enough for two fast shots that meet head-on
                }
                ApplySpellMagnet(p, dt);
                if (p.Returning)
                {
                    if (!SteerToOwner(p)) { p.Alive = false; continue; }
                }
                else if (p.SeekTurnRate > 0f && p.SeekCone > 0f) ApplySeek(p, dt);
                p.Age += dt;
                if (p.Leash && !p.Orbiting && p.RainTime <= 0f) FollowLeash(p, dt);
                if (p.RainTime > 0f)
                {
                    p.RainTime -= dt;
                    if (p.RainTime > 0f) continue; // it rises: nothing moves, nothing is touched
                    FallRain(p);
                    if (!p.Alive) continue;
                }
                float travel = p.Orbiting ? OrbitStep(p, dt) : Mathf.Min(p.Speed * dt, p.RemainingDistance);
                if (!p.Alive) continue;
                if (p.GrowRate > 0f && travel > 0f) GrowAndCarry(p, travel);
                // A wall, cover or hillside on the path cuts the travel: targets beyond it cannot be reached this step.
                bool bounces = false;
                bool hitTerrain = Terrain != null && TryFindTerrainImpact(Terrain, p, travel, out travel, out bounces);
                Vector3 start = p.Position;
                Vector3 step = p.Direction * travel + Wind * dt;
                p.Position += step;
                if (!p.Orbiting) p.RemainingDistance -= travel;
                if (p.SowStep > 0f && p.LaunchId > 0 && !p.Orbiting)
                {
                    p.SowCarry += travel;
                    while (p.SowCarry >= p.SowStep && p.Alive) { p.SowCarry -= p.SowStep; p.SowCount++; DispatchTravel(p); }
                }

                // Swept test: every target within reach of the segment travelled this step, nearest along the path first.
                _sweepHits.Clear();
                Vector3 planarStep = PlayerSimulation.Planar(step);
                float stepSqr = planarStep.sqrMagnitude;
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target.Id == p.OwnerId || target.Id == p.IgnoreTargetId || target.State != PlayerLifeState.Alive || p.HasHit(target.Id)) continue;
                    Vector3 toTarget = PlayerSimulation.Planar(target.Position - start);
                    float along = stepSqr > Epsilon * Epsilon ? Mathf.Clamp01(Vector3.Dot(toTarget, planarStep) / stepSqr) : 0f;
                    float reach = p.Radius + target.HitRadius;
                    if ((toTarget - planarStep * along).sqrMagnitude > reach * reach) continue;
                    int at = _sweepHits.Count;
                    _sweepHits.Add(new SweepHit(along, t));
                    // Stable insertion by distance along the path (ties: lowest player index).
                    while (at > 0 && _sweepHits[at - 1].Along > along)
                    {
                        _sweepHits[at] = _sweepHits[at - 1];
                        at--;
                        _sweepHits[at] = new SweepHit(along, t);
                    }
                }
                int hitTargetId = -1;
                for (int h = 0; h < _sweepHits.Count; h++)
                {
                    var target = _players[_sweepHits[h].PlayerIndex];
                    var hit = new HitInfo
                    {
                        AttackerId = p.OwnerId, SubjectId = p.Id, Tags = p.Tags, Generation = p.Generation,
                        Damage = p.FarDamage > 0f && p.InitialRange - p.RemainingDistance > p.NearRange ? p.FarDamage : p.Damage, Knockback = p.GrowRate > 0f && p.StartRadius > 0f ? p.Knockback * Mathf.Clamp(p.Radius / p.StartRadius, 1f, 2f) : p.Knockback, // Avalanche: what is bigger pushes harder
                        Direction = p.Direction, Carrier = p.Carrier,
                        Gauge = p.FarDamage > 0f && p.InitialRange - p.RemainingDistance > p.NearRange ? p.FarGauge : p.Gauge, AttackId = p.AttackId, LaunchId = p.LaunchId,
                    };
                    if (target.IsParrying && !target.IsInvulnerable)
                    {
                        ParryProjectile(p, target);
                        break;
                    }
                    bool chilled = p.SplitShards > 0 && target.Statuses.HasTag(AugTag.FROST); // read before the spike adds its own mark
                    // An invulnerable (dashing) target lets the projectile through, to the next one on the path.
                    if (ApplyHit(GetPlayer(p.OwnerId), target, hit))
                    {
                        p.HitIds?.Add(target.Id);
                        if (p.SplitShards > 0) BreakSpike(p, target, chilled);
                        if (p.PierceLeft > 0) { p.PierceLeft--; continue; }
                        if (p.BouncesLeft > 0 && !p.Returning && p.SplitShards == 0) // Ricochet: it also rebounds off a body, away from it, and may hit someone else
                        {
                            BounceOffBody(p, target);
                            break;
                        }
                        p.Alive = false;
                        hitTargetId = target.Id;
                        break;
                    }
                }
                if (p.Alive && BreakShadowsAlong(p.OwnerId, start, p.Position, p.Radius)) p.Alive = false; // the shadow takes the shot
                Vector3 impactDirection = p.Direction;
                if (hitTerrain && p.Alive)
                {
                    // Amount = 1 when the surface bounces (the projectile then rebounds if it has rebounds left).
                    Emit(new GameplayEvent(GameplayEventKind.ProjectileImpact, p.OwnerId, -1, p.Id, p.Tags, p.Position, p.Direction,
                        bounces ? 1f : 0f));
                    impactDirection = ReflectOnTerrain(Terrain, p, start, travel);
                    if (bounces && p.BouncesLeft > 0)
                    {
                        p.BouncesLeft--;
                        p.Damage *= 1f - p.BounceDamageFalloff;
                        p.Direction = impactDirection.normalized;
                        p.HitIds?.Clear(); // off a wall it may hit again whoever it hit
                        DispatchBounce(p);
                    }
                    else p.Alive = false;
                }
                if (p.Frost.Active) LayFrost(p, start);
                if (p.Trail.Active) DropSegments(start, p.Position, ref p.TrailCarry, in p.Trail);
                if (p.Alive && p.RemainingDistance <= 0f)
                {
                    if (p.BoomerangReturn && !p.Returning)
                    {
                        // End of range: turn around for a fresh pass at reduced damage; every target can be hit once more.
                        p.Returning = true;
                        p.Damage *= p.ReturnDamageFactor;
                        p.RemainingDistance = Mathf.Max(1f, p.InitialRange) * 2f;
                        p.HitIds?.Clear();
                    }
                    else p.Alive = false;
                }
                if (!p.Alive && !p.Shard) DispatchImpact(p, impactDirection, hitTargetId);
            }
            FuseShots();
            _projectiles.RemoveAll(IsDead);
        }

        /// <summary>Ricochet off a body: the shot turns like a ball off a round surface, loses a bounce and some damage, and flies on for a good part of its range.</summary>
        void BounceOffBody(ProjectileState p, PlayerSimulation target)
        {
            Vector3 normal = PlayerSimulation.Planar(p.Position - target.Position);
            normal = normal.sqrMagnitude > Epsilon ? normal.normalized : -p.Direction;
            Vector3 d = p.Direction - 2f * Vector3.Dot(p.Direction, normal) * normal;
            if (Vector3.Dot(d, normal) < 0.2f) d = (normal + d).normalized; // never back into the body
            p.Direction = PlayerSimulation.Planar(d).normalized;
            p.BouncesLeft--;
            p.Damage *= 1f - p.BounceDamageFalloff;
            p.RemainingDistance = Mathf.Max(p.RemainingDistance, p.InitialRange * 0.6f);
            DispatchBounce(p);
        }

        static readonly System.Predicate<ProjectileState> IsDead = p => !p.Alive;

        /// <summary>
        /// Walks the projectile's leading edge along this step's travel. Blocked = a solid volume crossing the
        /// slice [y + bottom, y + top] of the projectile (wall, cover; PlayerTuning, default 0.1 to 0.9), or ground
        /// higher than the slice (mound side). The owner's tuning gives the slice (defaults if the owner is gone).
        /// On impact, <paramref name="distance"/> is how far it can still travel (bisected, last free point).
        /// </summary>
        bool TryFindTerrainImpact(ITerrain terrain, ProjectileState p, float travel, out float distance, out bool bounces)
        {
            var tuning = GetPlayer(p.OwnerId)?.Tuning;
            float bottom = tuning != null ? tuning.projectileSliceBottom : PlayerTuning.DefaultProjectileSliceBottom;
            float top = tuning != null ? tuning.projectileSliceTop : PlayerTuning.DefaultProjectileSliceTop;
            float spacing = Mathf.Max(0.02f, tuning != null ? tuning.projectileProbeSpacing : PlayerTuning.DefaultProjectileProbeSpacing);
            int n = Mathf.Max(1, Mathf.CeilToInt(travel / spacing));
            for (int i = 0; i <= n; i++)
            {
                float d = travel * i / n;
                if (!ProbeBlocked(terrain, p, d, bottom, top, out _)) continue;
                float lo = i == 0 ? 0f : travel * (i - 1) / n, hi = d;
                if (i > 0)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (ProbeBlocked(terrain, p, mid, bottom, top, out _)) hi = mid; else lo = mid;
                    }
                }
                distance = i == 0 ? 0f : lo;
                ProbeBlocked(terrain, p, hi, bottom, top, out bounces);
                return true;
            }
            distance = travel;
            bounces = false;
            return false;
        }

        static bool ProbeBlocked(ITerrain terrain, ProjectileState p, float along, float bottom, float top, out bool bounces)
        {
            float reach = along + p.Radius;
            float x = p.Position.x + p.Direction.x * reach, z = p.Position.z + p.Direction.z * reach;
            float y = p.Position.y;
            if (terrain.IsBlockedAt(x, z, y + bottom, y + top, out bounces)) return true;
            bounces = false;
            return terrain.TryGetGroundHeight(x, z, out float ground) && ground > y + top;
        }

        static bool SolidAt(ITerrain terrain, float x, float z, float y, float bottom, float top)
        {
            if (terrain.IsBlockedAt(x, z, y + bottom, y + top, out _)) return true;
            return terrain.TryGetGroundHeight(x, z, out float ground) && ground > y + top;
        }

        /// <summary>
        /// Direction of a projectile after hitting the terrain: the component along the surface normal is flipped.
        /// The normal axis is read from the cells of the last free point and of the first blocked point
        /// (grid terrain: cells are 1 m, surfaces are axis aligned). Unknown surface (started inside): straight back.
        /// </summary>
        Vector3 ReflectOnTerrain(ITerrain terrain, ProjectileState p, Vector3 start, float freeTravel)
        {
            var tuning = GetPlayer(p.OwnerId)?.Tuning;
            float bottom = tuning != null ? tuning.projectileSliceBottom : PlayerTuning.DefaultProjectileSliceBottom;
            float top = tuning != null ? tuning.projectileSliceTop : PlayerTuning.DefaultProjectileSliceTop;
            Vector3 d = p.Direction;
            float reachFree = freeTravel + p.Radius;
            float reachBlocked = reachFree + 0.02f;
            float xF = start.x + d.x * reachFree, zF = start.z + d.z * reachFree;
            float xB = start.x + d.x * reachBlocked, zB = start.z + d.z * reachBlocked;
            bool changesX = Mathf.FloorToInt(xF) != Mathf.FloorToInt(xB);
            bool changesZ = Mathf.FloorToInt(zF) != Mathf.FloorToInt(zB);
            bool flipX, flipZ;
            if (changesX && !changesZ) { flipX = true; flipZ = false; }
            else if (changesZ && !changesX) { flipX = false; flipZ = true; }
            else if (changesX && changesZ)
            {
                // Corner: the wall is on the axis whose neighbour cell is solid.
                bool sideX = SolidAt(terrain, xB, zF, start.y, bottom, top);
                bool sideZ = SolidAt(terrain, xF, zB, start.y, bottom, top);
                flipX = sideX || !sideZ;
                flipZ = sideZ || !sideX;
                if (sideX && !sideZ) flipZ = false;
                if (sideZ && !sideX) flipX = false;
            }
            else { flipX = true; flipZ = true; }
            return new Vector3(flipX ? -d.x : d.x, d.y, flipZ ? -d.z : d.z);
        }

        void DispatchBounce(ProjectileState p)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            Trigger(owner, TriggerKind.OnBounce, p.Carrier, new TriggerArgs
            {
                SubjectTags = p.Tags, SubjectId = p.Id, TargetId = -1, Generation = p.Generation,
                Position = p.Position, Direction = p.Direction, Amount = p.Damage, Lineage = p.Lineage, Scale = p.Scale, LaunchId = p.LaunchId,
            });
        }

        void DispatchImpact(ProjectileState p, Vector3 direction, int hitTargetId)
        {
            var owner = GetPlayer(p.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            _impactTargetId = hitTargetId;
            _impacting++;
            BeginShadowTouch(p.ShadowShot ? ShadowById(p.ShadowId) : null, out int shadows);
            int explosions = _pendingExplosions.Count;
            Trigger(owner, TriggerKind.OnImpact, p.Carrier, new TriggerArgs
            {
                SubjectTags = p.ShadowShot ? p.Tags | AugTag.CARRIERHIT : p.Tags, SubjectId = p.Id, TargetId = hitTargetId, Generation = p.Generation,
                Position = p.Position, Direction = direction, Amount = p.Damage, Lineage = p.Lineage, Scale = p.Scale, LaunchId = p.LaunchId,
            });
            EndShadowTouch(shadows);
            _impactTargetId = -1;
            _impacting--;
            SurgeImpact(owner, p.Generation, p.Position, explosions);
        }

        /// <summary>Moves spawned projectiles into flight, then fires OnCast for those created by an effect (so inheritable PROJ effects apply to them).</summary>
        void FlushPendingProjectiles()
        {
            int n = _pendingProjectiles.Count;
            if (n == 0) return;
            int first = _projectiles.Count;
            for (int i = 0; i < n; i++) _projectiles.Add(_pendingProjectiles[i]);
            _pendingProjectiles.RemoveRange(0, n);
            for (int i = first; i < first + n; i++)
            {
                var p = _projectiles[i];
                if (!p.CastPending) continue;
                p.CastPending = false;
                var owner = GetPlayer(p.OwnerId);
                if (!p.Alive || owner == null || owner.IsRemoved) continue;
                Trigger(owner, TriggerKind.OnCast, p.Carrier, new TriggerArgs
                {
                    SubjectTags = p.Tags, SubjectId = p.Id, TargetId = -1, Generation = p.Generation,
                    Position = p.Position, Direction = p.Direction, Amount = p.Damage, Lineage = p.Lineage, Scale = p.Scale, LaunchId = p.LaunchId,
                });
            }
        }
    }
}
