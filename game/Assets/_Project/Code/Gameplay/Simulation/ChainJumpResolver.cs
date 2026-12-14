using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Chain jump (AUG_ELEM_SHOCK): nearest living players around a target, never the owner nor the origin. Damage goes
    /// through GameplayWorld.DealDirectDamage (no OnHit, no OnHurt, no loop), credited to the owner; then the status is applied
    /// to each target hit, which may trigger a reaction. No allocation: selection in a stack buffer.
    /// </summary>
    public static class ChainJumpResolver
    {
        public const int MaxTargetsCap = 8;

        public static int Resolve(GameplayWorld world, int ownerId, int fromTargetId, int maxTargets, float radius, float damage, AugTag tags, int generation, in StatusRequest status)
        {
            var owner = world?.GetPlayer(ownerId);
            var from = world?.GetPlayer(fromTargetId);
            if (owner == null || from == null || maxTargets <= 0 || radius <= 0f) return 0;
            int cap = maxTargets > MaxTargetsCap ? MaxTargetsCap : maxTargets;
            float r2 = radius * radius;
            Vector3 origin = PlayerSimulation.Planar(from.Position);

            System.Span<int> ids = stackalloc int[MaxTargetsCap];
            System.Span<float> d2s = stackalloc float[MaxTargetsCap];
            int count = 0;
            var players = world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p.Id == ownerId || p.Id == fromTargetId || p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                Vector3 delta = PlayerSimulation.Planar(p.Position) - origin;
                float d2 = delta.sqrMagnitude;
                if (d2 > r2) continue;
                int at = count;
                while (at > 0 && (d2s[at - 1] > d2 || (d2s[at - 1] == d2 && ids[at - 1] > p.Id))) at--;
                if (at >= cap) continue;
                int last = count < cap ? count : cap - 1;
                for (int k = last; k > at; k--) { ids[k] = ids[k - 1]; d2s[k] = d2s[k - 1]; }
                ids[at] = p.Id;
                d2s[at] = d2;
                if (count < cap) count++;
            }

            int hits = 0;
            bool hasStatus = !string.IsNullOrEmpty(status.StatusId);
            for (int n = 0; n < count; n++)
            {
                var target = world.GetPlayer(ids[n]);
                if (target == null || target.State != PlayerLifeState.Alive) continue;
                if (!world.DealDirectDamage(ownerId, target.Id, damage, tags)) continue;
                hits++;
                if (hasStatus && target.State == PlayerLifeState.Alive)
                {
                    var request = status;
                    request.TargetId = target.Id;
                    world.ApplyStatus(in request);
                }
            }
            return hits;
        }
    }
}
