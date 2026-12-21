using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Damages everything on the path of the trigger subject (FUS_THUNDERSTEP: OnBlink). Reads the arrival point, the
    /// direction and the length (Args.Amount) of the blink.
    /// </summary>
    [Serializable]
    public sealed class LineStrikeEffect : IAugmentationEffect
    {
        public string damageKey = "damage";
        public string halfWidthKey = "halfWidth";
        public AugTag tags = AugTag.DASH | AugTag.SHOCK;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > 1) return;
            var to = context.Args.Position;
            var from = to - context.Args.Direction * context.Args.Amount;
            world.LineStrike(context.OwnerId, from, to, context.GetValue(halfWidthKey), context.GetValue(damageKey), tags,
                context.Args.Generation + 1);
        }
    }
}
