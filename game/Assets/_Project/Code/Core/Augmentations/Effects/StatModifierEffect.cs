using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Adds a modifier to the owner's stats. Use with the Passive trigger: it is reapplied on each level up.</summary>
    [Serializable]
    public sealed class StatModifierEffect : IAugmentationEffect
    {
        public string statId;
        [Tooltip("Used only when no phase is set (then the default phase of this op applies).")]
        public StatOp op;
        [Tooltip("Resolution phase of the modifier; its statOp replaces op. Empty = default phase of op.")]
        public ResolutionPhase phase;
        public string valueKey;
        public AugTag scope;

        public void Execute(EffectContext context)
        {
            if (context?.OwnerStats == null || string.IsNullOrEmpty(statId)) return;
            var effectiveOp = phase != null ? phase.statOp : op;
            float value = context.GetValue(valueKey, effectiveOp == StatOp.Multiply ? 1f : 0f);
            var modifier = phase != null
                ? new StatModifier(phase, value, scope, context.Source)
                : new StatModifier(op, value, scope, context.Source);
            context.OwnerStats.AddModifier(statId, modifier);
        }
    }
}
