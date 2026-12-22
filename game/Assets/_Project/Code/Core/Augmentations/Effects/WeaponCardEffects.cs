using System;
using UnityEngine;
using CanapRena.Core;

namespace CanapRena.Core.Augmentations
{
    /// <summary>The wielder is carried forward and cuts everyone on the way (Traversée, 3rd blow of the light sword).</summary>
    [Serializable]
    public sealed class PropelEffect : IAugmentationEffect
    {
        public string distanceKey = "distance";
        public string damageKey = "damage";
        public AugTag tags = AugTag.MELEE | AugTag.DASH;
        [Tooltip("Only every Nth blow of the chain (3 = the third). 0 = every blow.")]
        public int everyNth;

        public void Execute(EffectContext context)
        {
            var carrier = context?.World as ICarrierWorld;
            var deploy = context?.World as IDeployWorld;
            if (carrier == null || deploy == null || context.Args.Generation > 0) return;
            if (everyNth > 0 && (context.Args.Chain <= 0 || context.Args.Chain % everyNth != 0)) return;
            var dir = context.Args.Direction;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
            float distance = context.GetValue(distanceKey, 4f);
            deploy.LineStrike(context.OwnerId, context.Args.Position, context.Args.Position + dir * distance, 0.6f, context.GetValue(damageKey, 12f), tags, 1);
            carrier.Propel(context.OwnerId, dir, distance);
        }
    }

    /// <summary>A second hit on the target a moment later, wherever it went, optionally throwing it (Ombre cousue, Brochette).</summary>
    [Serializable]
    public sealed class DelayedHitEffect : IAugmentationEffect
    {
        public string delayKey = "delay";
        public string damageFactorKey = "damageFactor";
        public string throwKey;
        public float fallbackDamage = 10f;
        public AugTag tags = AugTag.MELEE;
        [Tooltip("Only hits that come from the strike (the weapon).")]
        public bool strikeOnly = true;

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (strikeOnly && context != null && context.Args.Carrier != Carrier.Strike) return;
            if (world == null || context.Args.Generation > 0 || context.Args.TargetId < 0) return;
            float damage = context.Args.Amount > 0f ? context.Args.Amount : fallbackDamage;
            world.DelayedHit(context.OwnerId, context.Args.Carrier, tags, context.Args.TargetId, damage * context.GetValue(damageFactorKey, 0.6f),
                context.GetValue(delayKey, 1f), string.IsNullOrEmpty(throwKey) ? 0f : context.GetValue(throwKey), context.Args.Direction, context.Args.Generation + 1);
        }
    }
}
