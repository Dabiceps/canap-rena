using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Gives the owner a short shield (AUG_DASH_GUARD: OnDashEnd, 15 PV for 2 s).</summary>
    [Serializable]
    public sealed class ShieldEffect : IAugmentationEffect
    {
        public string amountKey = "shield";
        public string durationKey = "shieldDuration";

        public void Execute(EffectContext context)
        {
            (context?.World as IDeployWorld)?.GrantShield(context.OwnerId, context.GetValue(amountKey), context.GetValue(durationKey));
        }
    }
}
