using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Damages the owner (MAL_HOTPOTATO: Periodic 15 s, 40 damage). Amount from the level values.</summary>
    [Serializable]
    public sealed class SelfDamageEffect : IAugmentationEffect
    {
        public string damageKey = "damage";
        public AugTag tags = AugTag.EXPLO;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null) return;
            float amount = context.GetValue(damageKey);
            if (amount > 0f) world.DamageSelf(context.OwnerId, amount, tags);
        }
    }
}
