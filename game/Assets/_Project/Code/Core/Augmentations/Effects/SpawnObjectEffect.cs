using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Creates an offensive object (zone, explosion, shard...). Respects the generation rule of GDD §4.3.</summary>
    [Serializable]
    public sealed class SpawnObjectEffect : IAugmentationEffect
    {
        public OffensiveKind kind = OffensiveKind.Zone;
        public AugTag tags;
        public bool followSubject;
        public string durationKey = "duration";
        public string damageKey = "damage";
        public string radiusKey = "radius";
        [Tooltip("Optional: when set, damage = the subject's Args.Amount x this value (ex. Flipper: an explosion at 60 % of the rebounding projectile) instead of damageKey.")]
        public string damageFactorKey;
        public int maxSourceGeneration = 1;

        public void Execute(EffectContext context)
        {
            if (context?.World == null) return;
            if (!context.Tracked && context.Args.Generation > maxSourceGeneration) return; // a card of a carrier makes leaf objects (a blast, a zone): no limit but the cast's
            float scale = kind == OffensiveKind.Explosion || kind == OffensiveKind.Zone ? context.SubjectScale : 1f;
            var request = new SpawnRequest
            {
                OwnerId = context.OwnerId,
                SourceAugmentationId = context.Source?.Definition != null ? context.Source.Definition.id : null,
                Kind = kind,
                Tags = tags,
                Generation = context.Args.Generation + 1,
                Follow = !followSubject ? FollowKind.None : context.Trigger == TriggerKind.OnDash ? FollowKind.Owner : FollowKind.Projectile,
                FollowSubjectId = followSubject ? context.Args.SubjectId : 0,
                Position = context.Args.Position,
                Direction = context.Args.Direction,
                Duration = context.GetValue(durationKey),
                Damage = string.IsNullOrEmpty(damageFactorKey) ? context.GetValue(damageKey) : context.Args.Amount * context.GetValue(damageFactorKey, 1f),
                Radius = context.GetValue(radiusKey) * scale,
                Lineage = context.LineageAfter, Scale = context.SubjectScale, LaunchId = context.Args.LaunchId,
            };
            if (scale != 1f) request.Damage *= scale;
            context.World.Spawn(in request);
        }
    }
}
