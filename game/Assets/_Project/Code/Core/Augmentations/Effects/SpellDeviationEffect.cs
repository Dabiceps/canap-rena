using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>One base spell out of <c>everyN</c> leaves with a random angle error (MAL_WOBBLY). Use on OnCast.</summary>
    [Serializable]
    public sealed class SpellDeviationEffect : IAugmentationEffect
    {
        public string everyNKey = "everyN";
        public string maxAngleKey = "maxAngle";

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null || context.Args.Generation != 0 || context.Args.SubjectId < 0) return;
            int everyN = (int)Math.Round(context.GetValue(everyNKey, 1f));
            world.DeviateSpell(context.OwnerId, context.Args.SubjectId, everyN, context.GetValue(maxAngleKey));
        }
    }
}
