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
        public float Radius, Remaining, Pull, Touch;
        public AugTag Tags;
    }

    /// <summary>The shapes of the 12 base spells (KIT §5) built on the objects the world already has.</summary>
    public sealed partial class GameplayWorld
    {
        readonly List<WellState> _wells = new List<WellState>(4);
        public IReadOnlyList<WellState> Wells => _wells;

        Carrier _spellPrev;
        /// <summary>The cast being made (BUILDS.md): set by a spell that takes part in the engine (Tornade, Muraille), 0 for the others.</summary>
        int _spellLaunch;

        void BeginSpell(Carrier carrier, out Carrier previous) { previous = _carrier; _spellPrev = _carrier; _carrier = carrier; _spellLaunch = 0; }

        void EndSpell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float amount, int subjectId = -1)
        {
            _carrier = _spellPrev;
            // BUILDS.md: the first object of a spell names its cast. A spell that left no launch of its own (a held spell, a spark) is named by its object.
            int launch = _spellLaunch != 0 ? _spellLaunch : Carriers.IsSpell(carrier) && subjectId > 0 ? subjectId : 0;
            RememberStanding(subjectId, caster, carrier, tags, caster.Position, aim, amount, 1f, launch, 0UL, 0);
            if (launch != 0 && caster.Kit.Spell(Carriers.SpellSlot(carrier))?.shape is SpellShape held && held.MakesChildren)
            {
                RainStanding(caster, carrier, tags, aim, amount, launch);
                CardOrbsAtCast(caster, carrier, tags, held, aim, amount, launch, subjectId);
            }
            Emit(new GameplayEvent(GameplayEventKind.Cast, caster.Id, -1, subjectId, tags, caster.Position, aim, Carriers.SpellSlot(carrier)));
            Trigger(caster, TriggerKind.OnCast, carrier, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = subjectId, TargetId = -1, Position = caster.Position, Direction = aim, Amount = amount,
                Scale = launch != 0 ? 1f : 0f, LaunchId = launch,
            });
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
                if (ApplyHit(caster, target, h)) DispatchCarrierImpact(caster, carrier, tags, hit.SubjectId, target.Id, target.Position, h.Direction, hit.Damage);
            }
            EndSpell(caster, carrier, tags, aim, hit.Damage);
            if (circle) LeaveGround(caster, tags, caster.Position, radius);
            Emit(new GameplayEvent(GameplayEventKind.Explosion, caster.Id, -1, 0, tags, caster.Position + (circle ? Vector3.zero : aim * (range * 0.5f)), aim, circle ? radius : range * 0.5f));
        }

        /// <summary>A line on its way: the thread shows it, then it strikes the same place, wherever the caster went.</summary>
        public sealed class PendingLine
        {
            public int OwnerId;
            public Carrier Carrier;
            public AugTag Tags;
            public Vector3 From, Direction;
            public float Length, HalfWidth, Damage, Left;
            internal float Range, LeashYaw;
            internal bool LeashStarted;
            /// <summary>1 = the copy of a card. IgnoreId = the body it starts from, already struck.</summary>
            public int Generation, IgnoreId = -1;
            /// <summary>BUILDS.md: the cast it belongs to, the cards that acted on its ancestors, its size relative to the first strike.</summary>
            public int Launch;
            public ulong Lineage;
            public float Scale = 1f;
        }

        /// <summary>Launch of the line being struck: its hits count in the 60 damage per person.</summary>
        int _strikeLaunch;

        readonly List<PendingLine> _lines = new List<PendingLine>(4);
        public IReadOnlyList<PendingLine> Lines => _lines;

        internal void CastLine(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float warning)
        {
            BeginSpell(carrier, out _);
            var line = MakeLine(caster, carrier, tags, caster.Position, aim, caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags) * _castFactor, warning);
            line.Launch = NextObjectId(); _spellLaunch = line.Launch; // the first strike names the cast
            EndSpell(caster, carrier, tags, aim, line.Damage, line.Launch);
            if (warning > 0f) { _lines.Add(line); return; }
            float factor = _castFactor;
            _castFactor = 1f; // already in the line
            FireLine(line);
            _castFactor = factor;
        }

        PendingLine MakeLine(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 from, Vector3 aim, float damage, float warning)
        {
            var stats = caster.Kit.Stats(carrier);
            float range = stats.Get(StatIds.SpellRange, tags);
            return new PendingLine
            {
                OwnerId = caster.Id, Carrier = carrier, Tags = tags, From = from, Direction = aim, Length = FreeLine(from, aim, range), Range = range,
                HalfWidth = Mathf.Max(0.1f, stats.Get(StatIds.SpellRadius, tags)), Damage = damage, Left = warning,
            };
        }

        /// <summary>How far a line goes: a block stops it.</summary>
        float FreeLine(Vector3 from, Vector3 aim, float range)
        {
            float length = 0f;
            while (length < range && !LineBlocked(from + aim * Mathf.Min(range, length + 0.1f))) length += 0.1f;
            return Mathf.Min(length, range);
        }

        bool LineBlocked(Vector3 at) => Terrain != null && SolidAt(Terrain, at.x, at.z, at.y, 0.1f, 0.9f);

        void FireLine(PendingLine line)
        {
            var caster = GetPlayer(line.OwnerId);
            if (caster == null || caster.IsRemoved || line.Length <= 0f) return;
            var before = new List<float>(_players.Count);
            for (int i = 0; i < _players.Count; i++) before.Add(_players[i].Health);
            var previous = _carrier;
            _carrier = line.Carrier;
            _strikeLaunch = line.Launch;
            line.HalfWidth *= 1f + Mathf.Min(1f, GrowStep(caster, line.Carrier, line.Tags, line.Length * 0.4f)); // Avalanche: the longer it is, the wider it strikes
            LineStrike(caster.Id, line.From, line.From + line.Direction * line.Length, line.HalfWidth, line.Damage, line.Tags, line.Generation, line.IgnoreId);
            _strikeLaunch = 0;
            { float carry = 0f; int count = 0; for (float d = 2f; d <= line.Length; d += 2f) SowAlong(caster, line.Carrier, line.Tags, ref carry, ref count, 2f, line.From + line.Direction * d, line.Direction, line.Launch, line.Lineage, line.Scale, line.Damage); }
            int moments = 0;
            _inMoment = true;
            for (int i = 0; i < before.Count; i++)
                if (_players[i].Health < before[i]) { moments++; DispatchCarrierImpact(caster, line.Carrier, line.Tags, line.Launch != 0 ? line.Launch : -1, _players[i].Id, _players[i].Position, line.Direction, line.Damage, line.Generation, line.Launch, line.Lineage, line.Scale); }
            if (moments == 0 && line.Launch != 0) DispatchCarrierImpact(caster, line.Carrier, line.Tags, line.Launch, -1, line.From + line.Direction * line.Length, line.Direction, line.Damage, line.Generation, line.Launch, line.Lineage, line.Scale); // it struck nobody: the place is the moment
            _inMoment = false;
            if (CardOn(caster.Kit.Loadout(line.Carrier), SpellMagnetId)) MagnetMoment(caster, -1, line.From + line.Direction * (line.Length * 0.5f)); // Aimant: bodies and shots drawn to the middle of the lane
            _carrier = previous;
        }

        void StepLines(float dt)
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                line.Left -= dt;
                var owner = GetPlayer(line.OwnerId);
                if (owner != null && !owner.IsRemoved) // Laisse: the thread follows the aim until it strikes
                {
                    float turn = LeashTurn(owner, line.Carrier, line.Tags, ref line.LeashYaw, ref line.LeashStarted, dt);
                    if (turn != 0f) { line.Direction = Quaternion.AngleAxis(turn, Vector3.up) * line.Direction; line.Length = FreeLine(line.From, line.Direction, line.Range); }
                }
                if (line.Left > Epsilon) continue;
                _lines.RemoveAt(i--);
                FireLine(line);
            }
        }

        internal void CastZone(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            float range = stats.Get(StatIds.SpellRange, tags);
            Vector3 at = AimPoint(caster, aim, range);
            Spawn(new SpawnRequest
            {
                OwnerId = caster.Id, Kind = OffensiveKind.Zone, Carrier = carrier, Tags = tags, Position = at,
                Duration = spell != null ? spell.duration : 4f, Damage = stats.Get(StatIds.SpellDamage, tags), Radius = stats.Get(StatIds.SpellRadius, tags),
            });
            EndSpell(caster, carrier, tags, aim, stats.Get(StatIds.SpellDamage, tags));
            DispatchCarrierImpact(caster, carrier, tags, -1, -1, at, aim, 0f);
        }

        internal void CastWall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            Vector3 side = new Vector3(-aim.z, 0f, aim.x);
            float width = 3f * (spell != null && spell.radius > 0f ? stats.Get(StatIds.SpellRadius, tags) / spell.radius : 1f);
            Vector3 start = caster.Position + aim * 2.2f - side * (width * 0.5f);
            _placeTags = tags & ElementMix.Elements;
            PlaceTerrain(caster.Id, start, side, TemporaryKind.Pillar, spell != null ? spell.duration : 6f, 3, width);
            _placeTags = AugTag.None;
            EndSpell(caster, carrier, tags, aim, 0f);
            Emit(new GameplayEvent(GameplayEventKind.ZoneStarted, caster.Id, -1, 0, tags, caster.Position + aim * 2.2f, aim, width * 0.5f));
            DispatchCarrierImpact(caster, carrier, tags, -1, -1, caster.Position + aim * 2.2f, aim, 0f);
        }

        internal void CastWell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var stats = caster.Kit.Stats(carrier);
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            Vector3 at = AimPoint(caster, aim, Mathf.Min(stats.Get(StatIds.SpellRange, tags), 6f));
            _wells.Add(new WellState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Position = at, Tags = tags & ElementMix.Elements,
                Radius = stats.Get(StatIds.SpellRadius, tags), Remaining = spell != null ? spell.duration : 4f,
                Pull = Mathf.Max(0.5f, stats.Get(StatIds.SpellKnockback, tags)),
            });
            EndSpell(caster, carrier, tags, aim, 0f);
            Emit(new GameplayEvent(GameplayEventKind.ZoneStarted, caster.Id, -1, 0, tags, at, aim, stats.Get(StatIds.SpellRadius, tags)));
            DispatchCarrierImpact(caster, carrier, tags, -1, -1, at, aim, 0f);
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
            DispatchCarrierImpact(caster, carrier, tags, -1, -1, caster.Position + aim * 1.5f, aim, 0f);
        }

        /// <summary>Where a thrown zone or a well lands: on the nearest enemy roughly along the aim and in range, else at the end of the range.</summary>
        Vector3 AimPoint(PlayerSimulation caster, Vector3 aim, float range)
        {
            PlayerSimulation best = null;
            float bestDistance = range + 1f;
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                if (p == caster || p.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(p.Position - caster.Position);
                float distance = offset.magnitude;
                if (distance > range || distance < Epsilon || Vector3.Angle(aim, offset) > 20f || distance >= bestDistance) continue;
                best = p;
                bestDistance = distance;
            }
            if (best != null) return PlayerSimulation.Planar(best.Position);
            Vector3 at = caster.Position + aim * range;
            if (Terrain != null && !Terrain.TryGetGroundHeight(at.x, at.z, out _)) at = caster.Position + aim * (range * 0.5f);
            return at;
        }

        /// <summary>Wells pull every body and every shot toward their centre, then let them go when they end.</summary>
        void StepWells(float dt)
        {
            for (int i = _wells.Count - 1; i >= 0; i--)
            {
                var well = _wells[i];
                well.Remaining -= dt;
                if (well.Remaining <= 0f) { _wells.RemoveAt(i); continue; }
                well.Touch -= dt;
                if (well.Touch <= 0f)
                {
                    well.Touch = 0.5f;
                    ContactHits(GetPlayer(well.OwnerId), well.Carrier, AugTag.PROJ, well.Position, well.Position, well.Radius);
                }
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
