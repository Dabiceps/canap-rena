using System;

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
        public int maxSourceGeneration = 1;

        public void Execute(EffectContext context)
        {
            if (context?.World == null) return;
            if (context.Args.Generation > maxSourceGeneration) return;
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
                Damage = context.GetValue(damageKey),
                Radius = context.GetValue(radiusKey),
            };
            context.World.Spawn(in request);
        }
    }
}
