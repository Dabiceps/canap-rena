using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A mine lying on the ground (AUG_DASH_MINE). Presentation reads GameplayWorld.Mines.</summary>
    public sealed class MineState
    {
        public int Id, OwnerId, Generation;
        public AugTag Tags;
        public Carrier Carrier;
        public Vector3 Position;
        public float ArmRemaining, TriggerRadius, BlastRadius, Damage;
        public bool Armed => ArmRemaining <= 0f;
    }

    /// <summary>A clone left by a dash (AUG_DASH_DECOY). It is not a target. Presentation reads GameplayWorld.Decoys.</summary>
    public sealed class DecoyState
    {
        public int Id, OwnerId, Generation;
        public Carrier Carrier;
        public Vector3 Position, Direction;
        public float Remaining, FireDelay;
        public bool Fired;
    }

    /// <summary>Objects laid by augmentations: orbs, mines, decoys, shields, lightning paths, glacier pillars, reflected shots.</summary>
    public sealed partial class GameplayWorld
    {
        const int MaxOrbs = 8;

        struct OrbCooldown { public int OwnerId, TargetId; public float Left; }
        struct PillarCooldown { public int Cx, Cz, TargetId; public float Left; }

        readonly List<MineState> _mines = new List<MineState>();
        readonly List<DecoyState> _decoys = new List<DecoyState>();
        readonly List<OrbCooldown> _orbCooldowns = new List<OrbCooldown>(8);
        readonly List<PillarCooldown> _pillarCooldowns = new List<PillarCooldown>(8);

        public IReadOnlyList<MineState> Mines => _mines;
        public IReadOnlyList<DecoyState> Decoys => _decoys;

        // ---- Arena events (GDD 6.3), driven by ArenaEventDirector ----

        /// <summary>Lateral push (m/s) on players and projectiles (EVT_WIND).</summary>
        public Vector3 Wind { get; set; }
        /// <summary>Every spell impact also explodes (EVT_SURGE, the Charge creuse effect).</summary>
        public bool SpellSurge { get; set; }
        /// <summary>The events of the match, null when they are off.</summary>
        public ArenaEventDirector Arena { get; internal set; }

        /// <summary>An explosion nobody owns (meteor): hits everybody, breaks destructible blocks, credits no one.</summary>
        public void HazardExplosion(Vector3 position, float radius, float damage)
            => _pendingExplosions.Add(new SpawnRequest
            {
                OwnerId = -1, Kind = OffensiveKind.Explosion, Tags = AugTag.EXPLO, Position = position, Radius = radius, Damage = damage,
            });

        void ResolveHazard(in SpawnRequest r)
        {
            Emit(new GameplayEvent(GameplayEventKind.Explosion, -1, -1, 0, r.Tags, r.Position, Vector3.zero, r.Radius));
            DestroyTerrainBlocks(null, in r);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - r.Position);
                float reach = r.Radius + target.HitRadius;
                if (offset.sqrMagnitude > reach * reach) continue;
                float distance = offset.magnitude;
                // AttackerId = the target itself: whoever hit it last keeps the credit of what follows.
                ApplyHit(null, target, new HitInfo
                {
                    AttackerId = target.Id, Tags = r.Tags, Damage = r.Damage, Knockback = target.Tuning.explosionKnockback,
                    Direction = distance > Epsilon ? offset / distance : Vector3.zero,
                });
            }
        }

        /// <summary>A block that rises for a while (EVT_RISING_BLOCKS): a temporary pillar owned by nobody.</summary>
        public bool RaiseBlock(int cx, int cz, float seconds)
            => Terrain != null && TryPlaceCell(Terrain, -1, cx, cz, TemporaryKind.Pillar, seconds, _temporaries.Length);
        public float SurgeRadius { get; set; } = 1.5f;
        public float SurgeDamage { get; set; } = 8f;

        // No second explosion on an impact that already made one (Charge creuse).
        void SurgeImpact(PlayerSimulation owner, int generation, Vector3 position, int explosionsBefore)
        {
            if (!SpellSurge || generation > 1 || _pendingExplosions.Count > explosionsBefore) return;
            Spawn(new SpawnRequest
            {
                OwnerId = owner.Id, Kind = OffensiveKind.Explosion, Tags = AugTag.PROJ | AugTag.EXPLO, Generation = generation + 1,
                Position = position, Radius = SurgeRadius, Damage = SurgeDamage,
            });
        }

        void ClearDeployed()
        {
            Wind = Vector3.zero;
            SpellSurge = false;
            _mines.Clear();
            _decoys.Clear();
            _discs.Clear();
            _wells.Clear();
            ClearLot();
            _orbCooldowns.Clear();
            _pillarCooldowns.Clear();
        }

        // ---- Satellites ----

        /// <summary>Orbs of a player right now (0 = none).</summary>
        public int OrbCount(PlayerSimulation owner)
            => owner == null || owner.State != PlayerLifeState.Alive ? 0 : Mathf.Clamp(Mathf.RoundToInt(owner.Stats.Get(StatIds.OrbitCount, AugTag.PROJ)), 0, MaxOrbs);

        /// <summary>Contact radius of the orbs: the owner's spell radius, so "Gros calibre" grows them.</summary>
        public float OrbRadius(PlayerSimulation owner) => owner.Stats.Get(StatIds.SpellRadius, AugTag.PROJ | AugTag.ORBIT);

        public Vector3 OrbPosition(PlayerSimulation owner, int index)
        {
            int count = Mathf.Max(1, OrbCount(owner));
            float degrees = (float)((_simTime * owner.Tuning.orbitTurnSpeed) % 360.0) + 360f * index / count;
            float a = degrees * Mathf.Deg2Rad;
            float r = owner.Stats.Get(StatIds.OrbitRadius, AugTag.PROJ);
            return owner.Position + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
        }

        void StepOrbs(float dt)
        {
            for (int i = _orbCooldowns.Count - 1; i >= 0; i--)
            {
                var c = _orbCooldowns[i];
                c.Left -= dt;
                if (c.Left <= 1e-4f) _orbCooldowns.RemoveAt(i);
                else _orbCooldowns[i] = c;
            }
            if (!HazardsEnabled) return;
            for (int o = 0; o < _players.Count; o++)
            {
                var owner = _players[o];
                int count = OrbCount(owner);
                if (count == 0) continue;
                const AugTag tags = AugTag.PROJ | AugTag.ORBIT;
                var stats = owner.Stats;
                float radius = OrbRadius(owner);
                // Spell damage modifiers (bigger calibre, foam...) scale the orbs like any PROJ object.
                float damage = stats.Get(StatIds.OrbitDamage, tags) * stats.Get(StatIds.SpellDamage, tags) / Mathf.Max(0.01f, owner.Tuning.spellDamage);
                float knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags);
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive || target.IsInvulnerable || OrbOnCooldown(owner.Id, target.Id)) continue;
                    if (Mathf.Abs(target.Position.y - owner.Position.y) > target.Tuning.bodyHeight) continue;
                    for (int n = 0; n < count; n++)
                    {
                        Vector3 orb = OrbPosition(owner, n);
                        float reach = radius + target.HitRadius;
                        if (PlayerSimulation.Planar(target.Position - orb).sqrMagnitude > reach * reach) continue;
                        Vector3 outward = PlayerSimulation.Planar(target.Position - owner.Position).normalized;
                        int id = NextObjectId();
                        var hit = new HitInfo
                        {
                            AttackerId = owner.Id, SubjectId = id, Tags = tags, Generation = 1, Damage = damage, Knockback = knockback, Direction = outward,
                        };
                        _orbCooldowns.Add(new OrbCooldown { OwnerId = owner.Id, TargetId = target.Id, Left = owner.Tuning.orbitHitInterval });
                        if (!ApplyHit(owner, target, hit)) break;
                        _impactTargetId = target.Id;
                        Trigger(owner, TriggerKind.OnImpact, Carrier.None, new TriggerArgs
                        {
                            SubjectTags = tags, SubjectId = id, TargetId = target.Id, Generation = 1, Position = orb, Direction = outward, Amount = damage,
                        });
                        _impactTargetId = -1;
                        break;
                    }
                }
            }
            Settle();
        }

        bool OrbOnCooldown(int ownerId, int targetId)
        {
            for (int i = 0; i < _orbCooldowns.Count; i++)
                if (_orbCooldowns[i].OwnerId == ownerId && _orbCooldowns[i].TargetId == targetId) return true;
            return false;
        }

        // ---- Mines ----

        public void PlaceMine(int ownerId, Vector3 position, float armSeconds, float triggerRadius, float blastRadius,
            float damage, int maxPerOwner, AugTag tags, int generation)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || blastRadius <= 0f) return;
            int max = Mathf.Max(1, maxPerOwner), count = 0;
            for (int i = 0; i < _mines.Count; i++) if (_mines[i].OwnerId == ownerId) count++;
            for (int i = 0; i < _mines.Count && count >= max; )
            {
                if (_mines[i].OwnerId != ownerId) { i++; continue; }
                _mines.RemoveAt(i);
                count--;
            }
            _mines.Add(new MineState
            {
                Id = NextObjectId(), Carrier = _carrier, OwnerId = ownerId, Tags = tags, Generation = generation, Position = position,
                ArmRemaining = armSeconds, TriggerRadius = triggerRadius, BlastRadius = blastRadius, Damage = damage,
            });
        }

        void StepMines(float dt)
        {
            if (!HazardsEnabled) return;
            for (int i = 0; i < _mines.Count; i++)
            {
                var m = _mines[i];
                if (m.ArmRemaining > 0f)
                {
                    m.ArmRemaining -= dt;
                    if (m.ArmRemaining > 1e-4f) continue;
                    m.ArmRemaining = 0f;
                }
                // Its floor is gone (collapsed, slab expired): the mine goes with it.
                if (Terrain != null && !Terrain.TryGetGroundHeight(m.Position.x, m.Position.z, out _)) { _mines.RemoveAt(i--); continue; }
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target.Id == m.OwnerId || target.State != PlayerLifeState.Alive) continue;
                    float reach = m.TriggerRadius + target.HitRadius;
                    if (PlayerSimulation.Planar(target.Position - m.Position).sqrMagnitude > reach * reach) continue;
                    if (Mathf.Abs(target.Position.y - m.Position.y) > target.Tuning.bodyHeight) continue;
                    _mines.RemoveAt(i--);
                    Spawn(new SpawnRequest
                    {
                        OwnerId = m.OwnerId, Carrier = m.Carrier, Kind = OffensiveKind.Explosion, Tags = m.Tags, Generation = m.Generation,
                        Position = m.Position, Radius = m.BlastRadius, Damage = m.Damage,
                    });
                    break;
                }
            }
            Settle();
        }

        // ---- Decoys ----

        public void SpawnDecoy(int ownerId, Vector3 position, Vector3 direction, float seconds, float fireDelay, int maxPerOwner, int generation)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || seconds <= 0f) return;
            int max = Mathf.Max(1, maxPerOwner), count = 0;
            for (int i = 0; i < _decoys.Count; i++) if (_decoys[i].OwnerId == ownerId) count++;
            for (int i = 0; i < _decoys.Count && count >= max; )
            {
                if (_decoys[i].OwnerId != ownerId) { i++; continue; }
                _decoys.RemoveAt(i);
                count--;
            }
            _decoys.Add(new DecoyState
            {
                Id = NextObjectId(), Carrier = _carrier, OwnerId = ownerId, Generation = generation, Position = position,
                Direction = direction, Remaining = seconds, FireDelay = fireDelay,
            });
        }

        void StepDecoys(float dt)
        {
            for (int i = 0; i < _decoys.Count; i++)
            {
                var d = _decoys[i];
                var owner = GetPlayer(d.OwnerId);
                d.Remaining -= dt;
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || d.Remaining <= 0f) { _decoys.RemoveAt(i--); continue; }
                if (d.Fired || !HazardsEnabled) continue;
                d.FireDelay -= dt;
                if (d.FireDelay > 1e-4f) continue;
                d.Fired = true;
                var target = NearestEnemy(d.OwnerId, d.Position);
                if (target != null)
                {
                    Vector3 to = PlayerSimulation.Planar(target.Position - d.Position);
                    if (to.sqrMagnitude > Epsilon) d.Direction = to.normalized;
                }
                Spawn(new SpawnRequest
                {
                    OwnerId = d.OwnerId, Carrier = d.Carrier, Kind = OffensiveKind.Projectile, Tags = AugTag.PROJ, Generation = d.Generation,
                    Position = d.Position, Direction = d.Direction, Damage = owner.Stats.Get(StatIds.SpellDamage, AugTag.PROJ),
                });
            }
            Settle();
        }

        /// <summary>Nearest living player other than <paramref name="ownerId"/> (ties: lowest id), or null.</summary>
        PlayerSimulation NearestEnemy(int ownerId, Vector3 from)
        {
            PlayerSimulation best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p.Id == ownerId || p.State != PlayerLifeState.Alive) continue;
                float sqr = PlayerSimulation.Planar(p.Position - from).sqrMagnitude;
                if (sqr >= bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            return best;
        }

        // ---- Shield, lightning path, second explosion ----

        public void GrantShield(int playerId, float amount, float seconds) => GetPlayer(playerId)?.GiveShield(amount, seconds);

        public void LineStrike(int ownerId, Vector3 from, Vector3 to, float halfWidth, float damage, AugTag tags, int generation)
            => LineStrike(ownerId, from, to, halfWidth, damage, tags, generation, -1);

        void LineStrike(int ownerId, Vector3 from, Vector3 to, float halfWidth, float damage, AugTag tags, int generation, int ignoreId)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || damage <= 0f) return;
            Vector3 along = PlayerSimulation.Planar(to - from);
            float length = along.magnitude;
            if (length < Epsilon) return;
            Vector3 dir = along / length;
            Emit(new GameplayEvent(GameplayEventKind.LineStrike, ownerId, -1, Mathf.RoundToInt(halfWidth * 100f), tags, from, dir, length));
            BreakShadowsAlong(ownerId, from, to, halfWidth);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.Id == ignoreId || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - from);
                float k = Mathf.Clamp(Vector3.Dot(offset, dir), 0f, length);
                float reach = halfWidth + target.HitRadius;
                if ((offset - dir * k).sqrMagnitude > reach * reach) continue;
                ApplyHit(owner, target, new HitInfo { AttackerId = ownerId, Carrier = _carrier, Tags = tags, Generation = generation, Damage = damage, Direction = dir, LaunchId = _strikeLaunch });
            }
        }

        public void ChainExplosion(int ownerId, Vector3 center, float distance, float radius, float damage, AugTag tags, int generation)
        {
            float a = _random.NextFloat() * Mathf.PI * 2f;
            Spawn(new SpawnRequest
            {
                OwnerId = ownerId, Kind = OffensiveKind.Explosion, Tags = tags | AugTag.EXPLO, Generation = generation,
                Position = center + new Vector3(Mathf.Sin(a) * distance, 0f, Mathf.Cos(a) * distance), Radius = radius, Damage = damage,
            });
        }

        // ---- Renvoi ----

        /// <summary>Every enemy projectile inside the strike arc leaves again in the strike direction, as the striker's own.</summary>
        void ReflectProjectiles(PlayerSimulation striker, float range, float halfArc, Vector3? around = null, Vector3 aim = default)
        {
            Vector3 center = around ?? striker.Position;
            Vector3 forward = around.HasValue ? aim : striker.ActionDirection;
            int count = _projectiles.Count;
            for (int i = 0; i < count; i++)
            {
                var p = _projectiles[i];
                if (!p.Alive || p.OwnerId == striker.Id) continue;
                Vector3 offset = PlayerSimulation.Planar(p.Position - center);
                float distance = offset.magnitude;
                if (distance > range + p.Radius) continue;
                if (distance > Epsilon && Vector3.Angle(forward, offset) > halfArc) continue;
                p.Alive = false;
                const AugTag tags = AugTag.PROJ;
                var former = GetPlayer(p.OwnerId);
                var stats = striker.Stats;
                // Keeps the strength of what was sent (a shard stays a shard) with the striker's modifiers.
                float share = former != null ? p.Damage / Mathf.Max(0.01f, former.Stats.Get(StatIds.SpellDamage, tags)) : 1f;
                Vector3 position = new Vector3(p.Position.x, striker.Position.y, p.Position.z);
                var back = CreateProjectile(striker.Id, position, forward, p.Tags | tags,
                    Mathf.Clamp(p.Generation, 1, striker.Tuning.maxOffensiveGeneration),
                    stats.Get(StatIds.SpellDamage, tags) * share, stats.Get(StatIds.SpellSpeed, tags), stats.Get(StatIds.SpellRadius, tags),
                    stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags), stats.Get(StatIds.SpellRange, tags));
                back.CastPending = true;
                back.SplitShards = p.SplitShards;
                back.Frost = p.Frost;
                Emit(new GameplayEvent(GameplayEventKind.Reflect, striker.Id, p.OwnerId, back.Id, back.Tags, position, forward));
            }
        }

        // ---- Glacier ----

        /// <summary>Slots of the temporary cells (pillars, slabs); read them with TryGetPillar.</summary>
        public int TemporarySlotCount => _temporaries.Length;

        public bool TryGetPillar(int slot, out int cx, out int cz, out int ownerId)
        {
            var t = _temporaries[slot];
            cx = t.Cx;
            cz = t.Cz;
            ownerId = t.OwnerId;
            return t.Used && t.Kind == TemporaryKind.Pillar;
        }

        int TemporaryOwner(int cx, int cz)
        {
            for (int i = 0; i < _temporaries.Length; i++)
                if (_temporaries[i].Used && _temporaries[i].Cx == cx && _temporaries[i].Cz == cz) return _temporaries[i].OwnerId;
            return -1;
        }

        void StepPillarContacts(float dt)
        {
            for (int i = _pillarCooldowns.Count - 1; i >= 0; i--)
            {
                var c = _pillarCooldowns[i];
                c.Left -= dt;
                if (c.Left <= 0f) _pillarCooldowns.RemoveAt(i);
                else _pillarCooldowns[i] = c;
            }
            if (!HazardsEnabled) return;
            for (int i = 0; i < _temporaries.Length; i++)
            {
                if (!_temporaries[i].Used || _temporaries[i].Kind != TemporaryKind.Pillar) continue;
                var cell = _temporaries[i];
                var owner = GetPlayer(cell.OwnerId);
                if (owner == null || owner.IsRemoved) continue;
                float seconds = owner.Stats.Get(StatIds.PillarFreeze, AugTag.TERRAIN);
                if (seconds <= 0f) continue;
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target == owner || target.State != PlayerLifeState.Alive || target.IsInvulnerable) continue;
                    float dx = Mathf.Max(Mathf.Max(cell.Cx - target.Position.x, target.Position.x - (cell.Cx + 1)), 0f);
                    float dz = Mathf.Max(Mathf.Max(cell.Cz - target.Position.z, target.Position.z - (cell.Cz + 1)), 0f);
                    float reach = target.Tuning.bodyRadius + owner.Tuning.pillarFreezeReach;
                    if (dx * dx + dz * dz > reach * reach || PillarOnCooldown(cell.Cx, cell.Cz, target.Id)) continue;
                    _pillarCooldowns.Add(new PillarCooldown { Cx = cell.Cx, Cz = cell.Cz, TargetId = target.Id, Left = owner.Tuning.pillarFreezeCooldown });
                    var request = new StatusRequest
                    {
                        SourceId = owner.Id, TargetId = target.Id, StatusId = StatusSet.FrozenId, Tags = AugTag.FROST, LockDuration = seconds,
                    };
                    target.Freeze(in request);
                }
            }
        }

        bool PillarOnCooldown(int cx, int cz, int targetId)
        {
            for (int i = 0; i < _pillarCooldowns.Count; i++)
            {
                var c = _pillarCooldowns[i];
                if (c.Cx == cx && c.Cz == cz && c.TargetId == targetId) return true;
            }
            return false;
        }

        /// <summary>A glacier pillar ends in ice shards (never during a round reset: ClearTemporaryTerrain does not come here).</summary>
        void BurstPillar(int ownerId, int cx, int cz)
        {
            var owner = GetPlayer(ownerId);
            if (owner == null || owner.IsRemoved || !HazardsEnabled) return;
            int shards = Mathf.RoundToInt(owner.Stats.Get(StatIds.PillarShards, AugTag.TERRAIN));
            if (shards <= 0) return;
            float y = Terrain != null && Terrain.TryGetGroundHeight(cx + 0.5f, cz + 0.5f, out float g) ? g : owner.Position.y;
            float damage = owner.Stats.Get(StatIds.PillarShardDamage, AugTag.TERRAIN);
            for (int i = 0; i < shards; i++)
            {
                Vector3 dir = Quaternion.AngleAxis(360f * i / shards, Vector3.up) * Vector3.forward;
                Spawn(new SpawnRequest
                {
                    OwnerId = ownerId, Kind = OffensiveKind.Projectile, Tags = AugTag.PROJ | AugTag.FROST,
                    // Last generation: a shard raises no new pillar and creates nothing, so the series ends.
                    Generation = owner.Tuning.maxOffensiveGeneration,
                    Position = new Vector3(cx + 0.5f, y, cz + 0.5f) + dir * 0.75f, Direction = dir, Damage = damage, Range = 4f,
                });
            }
        }
    }
}
