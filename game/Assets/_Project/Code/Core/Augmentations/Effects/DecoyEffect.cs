using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Leaves a clone that casts one base spell (AUG_DASH_DECOY: OnDash).</summary>
    [Serializable]
    public sealed class DecoyEffect : IAugmentationEffect
    {
        public string durationKey = "duration";
        public string fireDelayKey = "fireDelay";
        public string maxKey = "max";

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > 1) return;
            world.SpawnDecoy(context.OwnerId, context.Args.Position, context.Args.Direction, context.GetValue(durationKey),
                context.GetValue(fireDelayKey), (int)Math.Round(context.GetValue(maxKey, 1f)), context.Args.Generation + 1);
        }
    }
}
