using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Heals the owner by a fraction of the damage of the subject (AUG_DEF_VAMP: OnHit, 12 % +5 points per level). Fraction from the level values.</summary>
    [Serializable]
    public sealed class HealOnHitEffect : IAugmentationEffect
    {
        public string fractionKey = "fraction";

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null) return;
            float amount = context.Args.Amount * context.GetValue(fractionKey);
            if (amount > 0f) world.HealSelf(context.OwnerId, amount);
        }
    }
}
