using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Throws a fraction of the damage taken back at the attacker (AUG_DEF_THORNS: OnHurt, 30 %), with a knockback. Reads TargetId (attacker) and Amount of the OnHurt args.</summary>
    [Serializable]
    public sealed class ReflectDamageEffect : IAugmentationEffect
    {
        public string ratioKey = "ratio";
        public string knockbackKey = "knockback";
        public AugTag tags = AugTag.DEF;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null || context.Args.TargetId < 0 || context.Args.TargetId == context.OwnerId) return;
            float amount = context.Args.Amount * context.GetValue(ratioKey);
            if (amount > 0f) world.ReflectDamage(context.OwnerId, context.Args.TargetId, amount, context.GetValue(knockbackKey), tags);
        }
    }
}
