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
    public sealed class GameplayWorld : IEffectWorld
    {
        const float Epsilon = 1e-4f;

        readonly List<PlayerSimulation> _players = new List<PlayerSimulation>();
        readonly List<PlayerCommand> _commands = new List<PlayerCommand>();
        readonly List<ProjectileState> _projectiles = new List<ProjectileState>();
        readonly List<ProjectileState> _pendingProjectiles = new List<ProjectileState>();
        readonly List<SpawnRequest> _unhandledSpawns = new List<SpawnRequest>();
        readonly List<SweepHit> _sweepHits = new List<SweepHit>();
        readonly ResolutionOrder _order;
        int _nextObjectId = 1;

        readonly struct SweepHit
        {
            public readonly float Along;
            public readonly int PlayerIndex;
            public SweepHit(float along, int playerIndex) { Along = along; PlayerIndex = playerIndex; }
        }

        public IGroundProbe Ground { get; set; }
        /// <summary>
        /// The arena as the simulation reads it (INTEGRATION.md « Terrain »), plugged by the scene. Optional: null =
        /// no collisions and the <see cref="Ground"/> probe decides (existing behaviour). When set, it replaces Ground:
        /// ground height, void, walls and covers block players and projectiles.
        /// </summary>
        public ITerrain Terrain { get; set; }
        public IGameplayEventSink Events { get; set; }
        public IAugmentationEventSink AugmentationEvents { get; }
        public IReadOnlyList<PlayerSimulation> Players => _players;
        public IReadOnlyList<ProjectileState> Projectiles => _projectiles;
        /// <summary>Effect spawns of kinds not simulated yet (Strike, Explosion, Zone, Summon: J1 step 4). Cleared each step.</summary>
        public IReadOnlyList<SpawnRequest> UnhandledSpawns => _unhandledSpawns;
        public int TickCount { get; private set; }

        /// <param name="ground">Null = ground everywhere.</param>
        /// <param name="order">Resolution order of the stat sheets; null = the project's (ResolutionPhaseService.Current).</param>
        public GameplayWorld(IGroundProbe ground = null, IGameplayEventSink events = null,
            IAugmentationEventSink augmentationEvents = null, ResolutionOrder order = null)
        {
            Ground = ground;
            Events = events;
            AugmentationEvents = augmentationEvents;
            _order = order;
        }

        public PlayerSimulation AddPlayer(PlayerTuning tuning, Vector3 position)
        {
            var player = new PlayerSimulation(_players.Count, tuning, position, this, _order);
            _players.Add(player);
            _commands.Add(default);
            return player;
        }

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

        /// <summary>Removes every projectile in flight or about to fly (start of a round). No event.</summary>
        public void ClearProjectiles()
        {
            for (int i = 0; i < _projectiles.Count; i++) _projectiles[i].Alive = false;
            for (int i = 0; i < _pendingProjectiles.Count; i++) _pendingProjectiles[i].Alive = false;
            _projectiles.Clear();
            _pendingProjectiles.Clear();
        }

        /// <summary>Command for the next Step only (consumed by it).</summary>
        public void SetCommand(int playerId, in PlayerCommand command)
        {
            if (playerId >= 0 && playerId < _commands.Count) _commands[playerId] = command;
        }

        public void Step(float dt)
        {
            _unhandledSpawns.Clear();
            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].Step(_commands[i], dt);
                _commands[i] = default;
            }
            FlushPendingProjectiles();
            ResolveStrikes();
            StepProjectiles(dt);
            FlushPendingProjectiles();
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.State != PlayerLifeState.Alive) continue;
                p.Loadout.Tick(dt, new TriggerArgs { SubjectId = p.Id, TargetId = -1, Position = p.Position, Direction = p.Facing });
            }
            FlushPendingProjectiles();
            TickCount++;
        }

        /// <summary>Applies a hit and its consequences: Hit event, OnHit trigger, death and OnKill/OnDeath at 0 HP.</summary>
        public bool ApplyHit(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            if (target == null || !target.ReceiveHit(hit)) return false;
            int attackerId = attacker != null ? attacker.Id : -1;
            Emit(new GameplayEvent(GameplayEventKind.Hit, attackerId, target.Id, hit.SubjectId, hit.Tags, target.Position, hit.Direction, hit.Damage));
            attacker?.Loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs
            {
                SubjectTags = hit.Tags, SubjectId = hit.SubjectId, TargetId = target.Id, Generation = hit.Generation,
                Position = target.Position, Direction = hit.Direction,
            });
            if (target.Health <= 0f && target.State == PlayerLifeState.Alive) target.Die(DeathCause.Health, attackerId, hit.Tags);
            return true;
        }

        /// <summary>IEffectWorld: effects spawn offensive objects. Projectiles are simulated; other kinds are listed in UnhandledSpawns.</summary>
        public void Spawn(in SpawnRequest request)
        {
            var owner = GetPlayer(request.OwnerId);
            if (owner == null || owner.IsRemoved) return;
            if (request.Kind != OffensiveKind.Projectile)
            {
                _unhandledSpawns.Add(request);
                return;
            }
            var tags = request.Tags | AugTag.PROJ;
            var stats = owner.Stats;
            float speed = stats.Get(StatIds.SpellSpeed, tags);
            float range = request.Duration > 0f ? speed * request.Duration : stats.Get(StatIds.SpellRange, tags);
            float radius = request.Radius > 0f ? request.Radius : stats.Get(StatIds.SpellRadius, tags);
            float knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags);
            Vector3 dir = PlayerSimulation.Planar(request.Direction);
            dir = dir.sqrMagnitude > Epsilon ? dir.normalized : owner.Facing;
            CreateProjectile(owner.Id, request.Position, dir, tags, request.Generation, request.Damage, speed, radius, knockback, range);
        }

        internal ProjectileState CreateProjectile(int ownerId, Vector3 position, Vector3 direction, AugTag tags, int generation,
            float damage, float speed, float radius, float knockback, float range)
        {
            var p = new ProjectileState
            {
                Id = NextObjectId(), OwnerId = ownerId, Tags = tags, Generation = generation, Position = position,
                Direction = direction, Speed = speed, Radius = radius, Damage = damage, Knockback = knockback,
                RemainingDistance = range,
            };
            _pendingProjectiles.Add(p);
            return p;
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

        void ResolveStrikes()
        {
            for (int a = 0; a < _players.Count; a++)
            {
                var attacker = _players[a];
                if (attacker.State != PlayerLifeState.Alive || attacker.Action != PlayerAction.StrikeActive) continue;
                const AugTag tags = AugTag.MELEE;
                var stats = attacker.Stats;
                float range = stats.Get(StatIds.StrikeRange, tags);
                float halfArc = stats.Get(StatIds.StrikeArc, tags) * 0.5f;
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == attacker || target.State != PlayerLifeState.Alive || attacker.HasStrikeHit(target.Id)) continue;
                    Vector3 offset = PlayerSimulation.Planar(target.Position - attacker.Position);
                    float distance = offset.magnitude;
                    if (distance > range + target.Tuning.bodyRadius) continue;
                    if (distance > Epsilon && Vector3.Angle(attacker.ActionDirection, offset) > halfArc) continue;
                    var hit = new HitInfo
                    {
                        AttackerId = attacker.Id, SubjectId = attacker.CurrentStrikeId, Tags = tags, Generation = 0,
                        Damage = stats.Get(StatIds.StrikeDamage, tags),
                        Knockback = stats.Get(StatIds.StrikeKnockback, tags) * stats.Get(StatIds.Knockback, tags),
                        Direction = distance > Epsilon ? offset / distance : attacker.ActionDirection,
                    };
                    if (ApplyHit(attacker, target, hit)) attacker.RegisterStrikeHit(target.Id);
                }
            }
        }

        void StepProjectiles(float dt)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive) continue;
                float travel = Mathf.Min(p.Speed * dt, p.RemainingDistance);
                // A wall, cover or hillside on the path cuts the travel: targets beyond it cannot be reached this step.
                bool bounces = false;
                bool hitTerrain = Terrain != null && TryFindTerrainImpact(Terrain, p, travel, out travel, out bounces);
                Vector3 start = p.Position;
                Vector3 step = p.Direction * travel;
                p.Position += step;
                p.RemainingDistance -= travel;

                // Swept test: every target within reach of the segment travelled this step, nearest along the path first.
                _sweepHits.Clear();
                Vector3 planarStep = PlayerSimulation.Planar(step);
                float stepSqr = planarStep.sqrMagnitude;
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target.Id == p.OwnerId || target.State != PlayerLifeState.Alive) continue;
                    Vector3 toTarget = PlayerSimulation.Planar(target.Position - start);
                    float along = stepSqr > Epsilon * Epsilon ? Mathf.Clamp01(Vector3.Dot(toTarget, planarStep) / stepSqr) : 0f;
                    float reach = p.Radius + target.Tuning.bodyRadius;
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
                for (int h = 0; h < _sweepHits.Count; h++)
                {
                    var target = _players[_sweepHits[h].PlayerIndex];
                    var hit = new HitInfo
                    {
                        AttackerId = p.OwnerId, SubjectId = p.Id, Tags = p.Tags, Generation = p.Generation,
                        Damage = p.Damage, Knockback = p.Knockback, Direction = p.Direction,
                    };
                    // An invulnerable (dashing) target lets the projectile through, to the next one on the path.
                    if (ApplyHit(GetPlayer(p.OwnerId), target, hit))
                    {
                        p.Alive = false;
                        break;
                    }
                }
                if (hitTerrain && p.Alive)
                {
                    p.Alive = false;
                    // Amount = 1 when the surface would bounce the projectile (rebounds are not simulated yet).
                    Emit(new GameplayEvent(GameplayEventKind.ProjectileImpact, p.OwnerId, -1, p.Id, p.Tags, p.Position, p.Direction,
                        bounces ? 1f : 0f));
                }
                if (p.RemainingDistance <= 0f) p.Alive = false;
            }
            _projectiles.RemoveAll(p => !p.Alive);
        }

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

        void FlushPendingProjectiles()
        {
            if (_pendingProjectiles.Count == 0) return;
            _projectiles.AddRange(_pendingProjectiles);
            _pendingProjectiles.Clear();
        }
    }
}
