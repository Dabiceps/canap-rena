using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Retour: a spark left on the ground. Pressed again, the caster flies back to it as lightning and hurts whoever stands on the way.</summary>
    public sealed class RecallState
    {
        public int Id, OwnerId;
        public Carrier Carrier;
        public AugTag Tags;
        public Vector3 Spark;
        public float Remaining, Elapsed;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<RecallState> _recalls = new List<RecallState>(2);
        public IReadOnlyList<RecallState> Recalls => _recalls;
        const float RecallHalfWidth = 0.4f, RecallStep = 0.25f;

        RecallState RecallOf(int ownerId, Carrier carrier)
        {
            for (int i = 0; i < _recalls.Count; i++) if (_recalls[i].OwnerId == ownerId && _recalls[i].Carrier == carrier) return _recalls[i];
            return null;
        }

        internal void CastRecall(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float seconds)
        {
            BeginSpell(carrier, out _);
            _recalls.RemoveAll(r => r.OwnerId == caster.Id && r.Carrier == carrier);
            var spark = new RecallState { Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Spark = caster.Position, Remaining = seconds > 0f ? seconds : 4f };
            _recalls.Add(spark);
            EndSpell(caster, carrier, tags, aim, 0f, spark.Id);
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
            var hit = SpellHit(caster, carrier, r.Tags, stats, dir);
            hit.Damage = Mathf.Min(hit.Damage * _castFactor, caster.Tuning.maxHitDamage);
            var previous = _carrier;
            _carrier = carrier;
            Vector3 line = PlayerSimulation.Planar(landing - from);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == caster || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - from);
                float k = line.sqrMagnitude > Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, line) / line.sqrMagnitude) : 0f;
                float reachTo = RecallHalfWidth + target.HitRadius;
                if ((offset - line * k).sqrMagnitude > reachTo * reachTo) continue;
                var h = hit;
                h.Direction = dir;
                if (ApplyHit(caster, target, h)) DispatchCarrierImpact(caster, carrier, r.Tags, hit.SubjectId, target.Id, target.Position, dir, hit.Damage);
            }
            _carrier = previous;
            caster.Teleport(landing);
            Emit(new GameplayEvent(GameplayEventKind.Blink, caster.Id, -1, r.Id, r.Tags, from, dir, line.magnitude));
        }

        void StepRecalls(float dt)
        {
            for (int i = 0; i < _recalls.Count; i++)
            {
                var r = _recalls[i];
                var owner = GetPlayer(r.OwnerId);
                r.Elapsed += dt;
                r.Remaining -= dt;
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || r.Remaining <= Epsilon) _recalls.RemoveAt(i--);
            }
        }

        void ClearRecalls() => _recalls.Clear();
    }
}
