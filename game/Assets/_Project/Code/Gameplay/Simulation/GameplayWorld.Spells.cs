using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public sealed class WellState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public Vector3 Position;
        public float Radius, Remaining, Pull;
    }

    /// <summary>The shapes of the 12 base spells (KIT §5) built on the objects the world already has.</summary>
    public sealed partial class GameplayWorld
    {
        readonly List<WellState> _wells = new List<WellState>(4);
        public IReadOnlyList<WellState> Wells => _wells;

        Carrier _spellPrev;

        void BeginSpell(Carrier carrier, out Carrier previous) { previous = _carrier; _spellPrev = _carrier; _carrier = carrier; }

        void EndSpell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float amount, int subjectId = -1)
        {
            _carrier = _spellPrev;
            Emit(new GameplayEvent(GameplayEventKind.Cast, caster.Id, -1, subjectId, tags, caster.Position, aim, Carriers.SpellSlot(carrier)));
            Trigger(caster, TriggerKind.OnCast, carrier, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = subjectId, TargetId = -1, Position = caster.Position, Direction = aim, Amount = amount,
            });
        }

        /// <summary>What a fire, ice or lightning spell does without any card: a burn, a slow, a jolt.</summary>
        void ApplyBaseElement(PlayerSimulation attacker, PlayerSimulation target, in HitInfo hit)
        {
            if (!Carriers.IsSpell(hit.Carrier) || target.State != PlayerLifeState.Alive || hit.Tags.HasAny(AugTag.REACTION)) return;
            var t = target.Tuning;
            if (hit.Tags.HasAny(AugTag.FIRE))
                ApplyStatus(new StatusRequest { SourceId = attacker.Id, TargetId = target.Id, StatusId = "burn", Tags = AugTag.FIRE, Duration = t.baseBurnSeconds, DamagePerSecond = t.baseBurnPerSecond, MaxStacks = 1 });
            if (hit.Tags.HasAny(AugTag.FROST))
                ApplyStatus(new StatusRequest { SourceId = attacker.Id, TargetId = target.Id, StatusId = "frost", Tags = AugTag.FROST, Duration = t.baseFrostSeconds, SlowPerStack = t.baseFrostSlow, MaxStacks = t.baseFrostStacks, LockDuration = t.baseFrostLock });
            if (hit.Tags.HasAny(AugTag.SHOCK))
                ApplyStatus(new StatusRequest { SourceId = attacker.Id, TargetId = target.Id, StatusId = "shock", Tags = AugTag.SHOCK, Duration = t.baseShockSeconds, MaxStacks = 1 });
        }

        HitInfo SpellHit(PlayerSimulation caster, Carrier carrier, AugTag tags, StatSheet stats, Vector3 direction)
            => new HitInfo
            {
                AttackerId = caster.Id, Carrier = carrier, Tags = tags, Generation = 0, Direction = direction,
                SubjectId = NextObjectId(),
                Damage = stats.Get(StatIds.SpellDamage, tags),
                Knockback = stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags),
            };

        internal void CastArea(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, bool circle)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            float range = stats.Get(StatIds.SpellRange, tags) + (circle ? 0f : 0f);
            float half = spell != null ? spell.arc * 0.5f : 45f;
            var hit = SpellHit(caster, carrier, tags, stats, aim);
            float radius = circle ? stats.Get(StatIds.SpellRadius, tags) : range;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == caster || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - caster.Position);
                float distance = offset.magnitude;
                if (distance > radius + target.HitRadius) continue;
                var h = hit;
                h.Direction = circle || distance < Epsilon ? (distance < Epsilon ? aim : offset / distance) : aim;
                if (!circle && distance > Epsilon && Vector3.Angle(aim, offset) > half) continue;
                ApplyHit(caster, target, h);
            }
            EndSpell(caster, carrier, tags, aim, hit.Damage);
            Emit(new GameplayEvent(GameplayEventKind.Explosion, caster.Id, -1, 0, tags, caster.Position + (circle ? Vector3.zero : aim * (range * 0.5f)), aim, circle ? radius : range * 0.5f));
        }

        internal void CastLine(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            float range = stats.Get(StatIds.SpellRange, tags);
            float damage = stats.Get(StatIds.SpellDamage, tags);
            float half = Mathf.Max(0.1f, stats.Get(StatIds.SpellRadius, tags));
            LineStrike(caster.Id, caster.Position, caster.Position + aim * range, half, damage, tags, 0);
            EndSpell(caster, carrier, tags, aim, damage);
        }

        internal void CastZone(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            float range = stats.Get(StatIds.SpellRange, tags);
            Vector3 at = caster.Position + aim * range;
            if (Terrain != null && !Terrain.TryGetGroundHeight(at.x, at.z, out _)) at = caster.Position + aim * (range * 0.5f);
            Spawn(new SpawnRequest
            {
                OwnerId = caster.Id, Kind = OffensiveKind.Zone, Carrier = carrier, Tags = tags, Position = at,
                Duration = spell != null ? spell.duration : 4f, Damage = stats.Get(StatIds.SpellDamage, tags), Radius = stats.Get(StatIds.SpellRadius, tags),
            });
            EndSpell(caster, carrier, tags, aim, stats.Get(StatIds.SpellDamage, tags));
        }

        internal void CastWall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            Vector3 side = new Vector3(-aim.z, 0f, aim.x);
            float width = 3f;
            Vector3 start = caster.Position + aim * 2.2f - side * (width * 0.5f);
            PlaceTerrain(caster.Id, start, side, TemporaryKind.Pillar, spell != null ? spell.duration : 6f, 3, width);
            EndSpell(caster, carrier, tags, aim, 0f);
            Emit(new GameplayEvent(GameplayEventKind.ZoneStarted, caster.Id, -1, 0, tags, caster.Position + aim * 2.2f, aim, width * 0.5f));
        }

        internal void CastWell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            Vector3 at = caster.Position + aim * Mathf.Min(stats.Get(StatIds.SpellRange, tags), 6f);
            if (Terrain != null && !Terrain.TryGetGroundHeight(at.x, at.z, out _)) at = caster.Position + aim * 2f;
            _wells.Add(new WellState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Position = at,
                Radius = stats.Get(StatIds.SpellRadius, tags), Remaining = spell != null ? spell.duration : 4f,
                Pull = Mathf.Max(0.5f, stats.Get(StatIds.SpellKnockback, tags)),
            });
            EndSpell(caster, carrier, tags, aim, 0f);
            Emit(new GameplayEvent(GameplayEventKind.ZoneStarted, caster.Id, -1, 0, tags, at, aim, stats.Get(StatIds.SpellRadius, tags)));
        }

        internal void CastDouble(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            // Provisional: the double shoots with the first other spell of the caster (the "next spell" rule needs a queue).
            for (int i = 0; i < Carriers.SpellSlots; i++)
            {
                var other = Carriers.Spell(i);
                if (other != carrier && caster.Kit.HasSpell(i)) { _carrier = other; break; }
            }
            SpawnDecoy(caster.Id, caster.Position + aim * 1.5f, aim, spell != null ? spell.duration : 5f, 0.5f, 1, 0);
            _carrier = carrier;
            EndSpell(caster, carrier, tags, aim, 0f);
        }

        /// <summary>Wells pull every body and every shot toward their centre, then let them go when they end.</summary>
        void StepWells(float dt)
        {
            for (int i = _wells.Count - 1; i >= 0; i--)
            {
                var well = _wells[i];
                well.Remaining -= dt;
                if (well.Remaining <= 0f) { _wells.RemoveAt(i); continue; }
                for (int t = 0; t < _players.Count; t++)
                {
                    var p = _players[t];
                    if (p.Id == well.OwnerId || p.State != PlayerLifeState.Alive) continue;
                    Vector3 offset = PlayerSimulation.Planar(well.Position - p.Position);
                    float distance = offset.magnitude;
                    if (distance > well.Radius * 2f || distance < 0.3f) continue;
                    p.Pull(offset / distance * well.Pull * dt);
                }
                for (int j = 0; j < _projectiles.Count; j++)
                {
                    var pr = _projectiles[j];
                    if (!pr.Alive || pr.OwnerId == well.OwnerId) continue;
                    Vector3 offset = PlayerSimulation.Planar(well.Position - pr.Position);
                    float distance = offset.magnitude;
                    if (distance > well.Radius * 2f || distance < 0.2f) continue;
                    Vector3 bent = (pr.Direction + offset / distance * (well.Pull * dt * 0.5f));
                    if (bent.sqrMagnitude > Epsilon) pr.Direction = bent.normalized;
                }
            }
        }
    }
}
