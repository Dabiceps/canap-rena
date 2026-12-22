using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// A second, smaller explosion next to each explosion of the owner (AUG_PRISM_CHAIN: OnExplosion). Generation guard:
    /// an explosion above maxSourceGeneration never chains, so the series is finite (GDD §4.3).
    /// </summary>
    [Serializable]
    public sealed class ChainExplosionEffect : IAugmentationEffect
    {
        public string distanceKey = "distance";
        public string radiusFactorKey = "radiusFactor";
        public int maxSourceGeneration = 1;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > maxSourceGeneration) return;
            float radius = context.Args.Radius * context.GetValue(radiusFactorKey, 1f);
            if (radius <= 0f) return;
            world.ChainExplosion(context.OwnerId, context.Args.Position, context.GetValue(distanceKey), radius,
                context.Args.Amount, context.Args.SubjectTags, context.Args.Generation + 1);
        }
    }
}
