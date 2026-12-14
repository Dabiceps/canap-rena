using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Makes the owner dash by themself after a warning (MAL_HICCUP: Periodic 5 s). Telegraph duration from the level values.</summary>
    [Serializable]
    public sealed class ForcedDashEffect : IAugmentationEffect
    {
        public string telegraphKey = "telegraph";

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null) return;
            world.RequestForcedDash(context.OwnerId, context.GetValue(telegraphKey, 0.5f));
        }
    }
}
