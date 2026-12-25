using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public sealed partial class GameplayWorld
    {
        const float ShardAngle = 20f, ShardRange = 4f, ShardRadius = 0.2f, ShardShare = 0.8f; // 8 damage for a spike of 10
        const int ShardsOnChilled = 2; // added on a target that already had a frost mark: 3 -> 5

        /// <summary>Pic fendu: the spike breaks on <paramref name="target"/>, the shards leave from its back in a fan. The fan touches each player once, never the target.</summary>
        void BreakSpike(ProjectileState spike, PlayerSimulation target, bool chilled)
        {
            int count = spike.SplitShards + (chilled ? ShardsOnChilled : 0);
            if (spike.LaunchId > 0) count = Mathf.Min(count, Mathf.Max(0, (GetPlayer(spike.OwnerId)?.Tuning.maxObjectsPerLaunch ?? 40) - LiveInLaunch(spike.LaunchId))); // the 40 of the cast
            Vector3 dir = PlayerSimulation.Planar(spike.Direction).normalized;
            Vector3 back = target.Position + dir * (target.HitRadius + 0.1f);
            back.y = spike.Position.y;
            var touched = new List<int>(4) { target.Id };
            var previous = _carrier;
            _carrier = spike.Carrier;
            _childBirth = true; // a shard is born like a child: it never orbits, rains or follows the leash
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Quaternion.AngleAxis((i - (count - 1) * 0.5f) * ShardAngle, Vector3.up) * dir;
                var shard = CreateProjectile(spike.OwnerId, back, d, spike.Tags, Mathf.Max(1, spike.Generation),
                    spike.Damage * ShardShare, spike.Speed, ShardRadius, spike.Knockback, ShardRange);
                shard.Shard = true;
                shard.LaunchId = spike.LaunchId; shard.Lineage = spike.Lineage; shard.Scale = spike.Scale; // the shards count in the 40 and the 60 of the cast
                shard.Frost = spike.Frost;
                shard.IgnoreTargetId = target.Id;
                shard.HitIds = touched;
            }
            _childBirth = false;
            _carrier = previous;
            spike.SplitShards = 0; // it breaks once, even with a card that lets it go on
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, spike.OwnerId, target.Id, spike.Id, spike.Tags, back, dir, count));
        }
    }
}
