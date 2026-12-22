using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Shortens the cooldowns (Corps à corps: a blow of the weapon; Dos au mur: every tick while low).</summary>
    [Serializable]
    public sealed class CooldownCutEffect : IAugmentationEffect
    {
        public string secondsKey = "seconds";
        [Tooltip("0 = always. Else only while the health is under this fraction.")]
        public float belowHealth;
        [Tooltip("Only hits that come from the strike (the weapon).")]
        public bool strikeOnly;

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null) return;
            if (strikeOnly && context.Args.Carrier != Carrier.Strike) return;
            if (belowHealth > 0f && world.HealthFraction(context.OwnerId) >= belowHealth) return;
            world.CutCooldowns(context.OwnerId, context.GetValue(secondsKey));
        }
    }

    /// <summary>Retour de flamme: the carrier also hits behind the owner.</summary>
    [Serializable]
    public sealed class BehindStrikeEffect : IAugmentationEffect
    {
        public string lengthKey = "length";
        public string factorKey = "factor";
        public float fallbackDamage = 10f;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > 0) return;
            var back = -context.Args.Direction;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f) return;
            back.Normalize();
            float damage = (context.Args.Amount > 0f ? context.Args.Amount : fallbackDamage) * context.GetValue(factorKey, 0.5f);
            world.LineStrike(context.OwnerId, context.Args.Position, context.Args.Position + back * context.GetValue(lengthKey, 2.5f), 0.7f, damage, AugTag.None, 1);
        }
    }

    /// <summary>Grappin: a hit of the carrier pulls the target toward the owner instead of pushing it.</summary>
    [Serializable]
    public sealed class PullEffect : IAugmentationEffect
    {
        public string speedKey = "speed";

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0 || context.Args.TargetId < 0) return;
            world.PullToward(context.OwnerId, context.Args.TargetId, context.GetValue(speedKey, 8f));
        }
    }

    /// <summary>Échange: a hit of the carrier swaps the places of the two players.</summary>
    [Serializable]
    public sealed class SwapPlacesEffect : IAugmentationEffect
    {
        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0 || context.Args.TargetId < 0) return;
            world.SwapPlaces(context.OwnerId, context.Args.TargetId);
        }
    }

    /// <summary>Relais: when the carrier hits, another shot leaves the target.</summary>
    [Serializable]
    public sealed class RelayShotEffect : IAugmentationEffect
    {
        public string factorKey = "factor";

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0 || context.Args.TargetId < 0 || context.Args.Amount <= 0f) return;
            world.RelayShot(context.OwnerId, context.Args.TargetId, context.Args.Amount * context.GetValue(factorKey, 0.7f), AugTag.PROJ);
        }
    }

    /// <summary>Doublé: casting a spell brings back the previous one.</summary>
    [Serializable]
    public sealed class DoublePreviousEffect : IAugmentationEffect
    {
        public string delayKey = "delay";
        public string factorKey = "factor";

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0 || !Carriers.IsSpell(context.Args.Carrier)) return;
            world.DoublePrevious(context.OwnerId, context.Args.Carrier, context.GetValue(delayKey, 0.25f), context.GetValue(factorKey, 0.4f));
        }
    }
}
