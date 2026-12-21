using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Lays a mine where the trigger happened (AUG_DASH_MINE: OnDash, the departure point).</summary>
    [Serializable]
    public sealed class MineEffect : IAugmentationEffect
    {
        public string armKey = "armTime";
        public string triggerRadiusKey = "triggerRadius";
        public string radiusKey = "radius";
        public string damageKey = "damage";
        public string maxKey = "max";
        public AugTag tags = AugTag.DASH | AugTag.EXPLO;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > 1) return;
            world.PlaceMine(context.OwnerId, context.Args.Position, context.GetValue(armKey), context.GetValue(triggerRadiusKey),
                context.GetValue(radiusKey), context.GetValue(damageKey), (int)Math.Round(context.GetValue(maxKey, 1f)), tags,
                context.Args.Generation + 1);
        }
    }
}
