using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Retour: a spark left on the ground. Pressed again, the caster flies back to it as lightning and hurts whoever stands on the way.</summary>
    public sealed class RecallState : LotObject
    {
        public Vector3 Spark;
        public float Remaining, Elapsed, HalfWidth;
        internal override float Size { get => HalfWidth; set => HalfWidth = value; }
    }

    public sealed partial class GameplayWorld
    {
        readonly List<RecallState> _recalls = new List<RecallState>(2);
        public IReadOnlyList<RecallState> Recalls => _recalls;
        const float RecallHalfWidth = 0.4f, RecallStep = 0.25f, SmallRecallSeconds = 0.35f, SmallRecallReach = 5f;

        RecallState RecallOf(int ownerId, Carrier carrier)
        {
            for (int i = 0; i < _recalls.Count; i++) if (_recalls[i].Generation == 0 && _recalls[i].OwnerId == ownerId && _recalls[i].Carrier == carrier) return _recalls[i];
            return null;
        }

        internal void CastRecall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float seconds)
        {
            BeginSpell(carrier, out _);
            _recalls.RemoveAll(r => r.Generation == 0 && r.OwnerId == caster.Id && r.Carrier == carrier);
            var spark = new RecallState { Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = caster.Position, Direction = Flat(aim, caster.Facing), HalfWidth = RecallHalfWidth, Spark = caster.Position, Remaining = seconds > 0f ? seconds : 4f };
            spark.Launch = spark.Id;
            spark.Damage = caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags) * _castFactor;
            _recalls.Add(spark);
            EndSpell(caster, carrier, tags, aim, spark.Damage, spark.Id);
        }

        /// <summary>The child of the return: a small spark is planted further along the way, then a small lightning runs to it from where it was born. The caster does not move.</summary>
        internal bool CopyRecall(PlayerSimulation owner, in SpawnRequest r)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing), from = StandingPlace(owner.Position, r.Position);
            if (_dropping || _sowing || _impacting > 0) from = r.Position;
            var spark = StandingChild(owner, in r, from, dir, new RecallState { Remaining = SmallRecallSeconds });
            spark.HalfWidth = Mathf.Max(0.2f, RecallHalfWidth * spark.Scale);
            spark.Spark = StandingPlace(from, from + dir * Mathf.Max(1.5f, SmallRecallReach * spark.Scale));
            _recalls.Add(spark);
            return true;
        }

        internal bool CanRecall(PlayerSimulation caster, Carrier carrier) => RecallOf(caster.Id, carrier) != null;

        /// <summary>
        /// The return. It never kills its caster: it stops on the last standing place of the way (a block or the void on the line, a spark above the void),
        /// and that place is the farthest it flies, 10 m at most.
        /// </summary>
        internal void FireRecall(PlayerSimulation caster, Carrier carrier)
        {
            var r = RecallOf(caster.Id, carrier);
            if (r == null) return;
            _recalls.Remove(r);
            var stats = caster.Kit.Stats(carrier);
            float reach = stats.Get(StatIds.SpellRange, r.Tags);
            if (reach <= 0f) reach = 10f;
            Vector3 from = caster.Position, to = r.Spark;
            Vector3 way = PlayerSimulation.Planar(to - from);
            float length = Mathf.Min(way.magnitude, reach);
            Vector3 dir = way.sqrMagnitude > Epsilon ? way.normalized : caster.Facing;
            Vector3 landing = from;
            for (float d = RecallStep; d <= length + 1e-3f; d += RecallStep)
            {
                Vector3 at = from + dir * Mathf.Min(d, length);
                at.y = from.y;
                if (LineBlocked(at)) break;               // a closed way: stop before it
                Vector3 stand = at;
                if (!CanStand(ref stand)) continue;       // the void: fly over, but never land on it
                landing = stand;
            }
            r.Damage = Mathf.Max(r.Damage, stats.Get(StatIds.SpellDamage, r.Tags) * _castFactor);
            RecallStrike(caster, r, from, landing, dir, stats.Get(StatIds.SpellKnockback, r.Tags) * stats.Get(StatIds.Knockback, r.Tags));
            caster.Teleport(landing);
            Emit(new GameplayEvent(GameplayEventKind.Blink, caster.Id, -1, r.Id, r.Tags, from, dir, PlayerSimulation.Planar(landing - from).magnitude));
        }

        void RecallStrike(PlayerSimulation caster, RecallState r, Vector3 from, Vector3 to, Vector3 dir, float knockback)
        {
            var previous = _carrier;
            _carrier = r.Carrier;
            Vector3 line = PlayerSimulation.Planar(to - from);
            float length = line.magnitude, damage = Mathf.Min(r.Damage, caster.Tuning.maxHitDamage);
            LotGrow(caster, r, length); // Avalanche: the longer the way, the wider the lightning
            for (float d = 2f; d <= length; d += 2f) SowAlong(caster, r.Carrier, r.Tags, ref r.SowCarry, ref r.SowCount, 2f, from + dir * d, dir, r.Launch, r.Lineage, r.Scale, r.Damage);
            bool any = false;
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == caster || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - from);
                float k = line.sqrMagnitude > Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, line) / line.sqrMagnitude) : 0f;
                float reachTo = r.HalfWidth + target.HitRadius;
                if ((offset - line * k).sqrMagnitude > reachTo * reachTo) continue;
                if (!ApplyHit(caster, target, new HitInfo
                {
                    AttackerId = caster.Id, SubjectId = r.Id, Carrier = r.Carrier, Tags = r.Tags, Generation = r.Generation, LaunchId = r.Launch, Damage = damage, Knockback = knockback * Heavy(r), Direction = dir,
                })) continue;
                any = true;
                QuietMoment(r, target.Id, target.Position, dir, damage);
            }
            if (!any) QuietMoment(r, -1, to, dir, damage); // it met nobody: its arrival is the moment
            _carrier = previous;
        }

        void StepRecalls(float dt)
        {
            for (int i = 0; i < _recalls.Count; i++)
            {
                var r = _recalls[i];
                var owner = GetPlayer(r.OwnerId);
                r.Elapsed += dt;
                r.Age += dt;
                r.Remaining -= dt;
                if (r.Generation > 0 && r.Remaining <= Epsilon && !LotOwnerGone(r))
                {
                    _recalls.RemoveAt(i--);
                    Vector3 way = PlayerSimulation.Planar(r.Spark - r.Position);
                    RecallStrike(owner, r, r.Position, r.Spark, Flat(way, r.Direction), r.Knockback * r.Scale);
                    Emit(new GameplayEvent(GameplayEventKind.LineStrike, owner.Id, -1, Mathf.RoundToInt(r.HalfWidth * 100f), r.Tags, r.Position, Flat(way, r.Direction), way.magnitude));
                    continue;
                }
                float turn = owner != null ? LotTurn(owner, r, dt) : 0f; // Laisse: the spark turns around its caster with the aim
                if (turn != 0f)
                {
                    Vector3 pivot = r.Generation > 0 ? r.Position : owner.Position;
                    Vector3 at = pivot + Quaternion.AngleAxis(turn, Vector3.up) * PlayerSimulation.Planar(r.Spark - pivot);
                    if (CanStand(ref at)) r.Spark = at;
                }
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || r.Remaining <= Epsilon) _recalls.RemoveAt(i--);
            }
        }

        void ClearRecalls() => _recalls.Clear();
    }
}
