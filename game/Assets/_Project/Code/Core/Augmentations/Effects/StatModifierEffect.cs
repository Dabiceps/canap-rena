using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Adds a modifier to the owner's stats. Use with the Passive trigger: it is reapplied on each level up.</summary>
    [Serializable]
    public sealed class StatModifierEffect : IAugmentationEffect
    {
        public string statId;
        public StatOp op;
        public string valueKey;
        public AugTag scope;

        public void Execute(EffectContext context)
        {
            if (context?.OwnerStats == null || string.IsNullOrEmpty(statId)) return;
            float value = context.GetValue(valueKey, op == StatOp.Multiply ? 1f : 0f);
            context.OwnerStats.AddModifier(statId, new StatModifier(op, value, scope, context.Source));
        }
    }
}
