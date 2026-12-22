using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Runs <see cref="inner"/> only for what a strike, a dash, a parry or a non-projectile spell does (the simulation sets
    /// <see cref="AugTag.CARRIERHIT"/> on those impacts), and only on the carriers of <see cref="carriers"/>.
    /// A projectile's own impact never passes, so a card can give a projectile one behaviour and everything else another.
    /// </summary>
    [Serializable]
    public sealed class OnCarrierEffect : IAugmentationEffect
    {
        public CarrierMask carriers = CarrierMask.All;
        [SerializeReference] public IAugmentationEffect inner;

        public void Execute(EffectContext context)
        {
            if (inner == null || !context.Args.SubjectTags.HasAny(AugTag.CARRIERHIT)) return;
            if ((carriers & Carriers.MaskOf(context.Args.Carrier)) == 0) return;
            inner.Execute(context);
        }
    }

    /// <summary>
    /// A delayed round blow where the action landed (Echo: the blow comes again 0.35 s later) or on the thrower when it fires
    /// (Boomerang: it comes back to you). Generation 0 only: a pulse does not make pulses.
    /// </summary>
    [Serializable]
    public sealed class PulseEffect : IAugmentationEffect
    {
        public bool followOwner;
        public string delayKey = "delay";
        public string damageFactorKey = "damageFactor";
        public string radiusKey = "radius";
        public float fallbackDamage = 8f;
        public AugTag tags;

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0) return;
            float damage = context.Args.Amount > 0f ? context.Args.Amount : fallbackDamage;
            world.Pulse(context.OwnerId, context.Args.Carrier, tags | (context.Args.SubjectTags & (AugTag.MELEE | AugTag.DASH | AugTag.DEF)),
                context.Args.Position, followOwner, context.GetValue(radiusKey, 1.6f), damage * context.GetValue(damageFactorKey, 0.6f),
                context.GetValue(delayKey, 0.35f), context.Args.Generation + 1);
        }
    }

    /// <summary>Ricochet away from the landing point: the nearest other enemy takes a share of the damage.</summary>
    [Serializable]
    public sealed class HitNearestEffect : IAugmentationEffect
    {
        public string radiusKey = "radius";
        public string damageFactorKey = "damageFactor";
        public float fallbackDamage = 8f;
        public AugTag tags;

        public void Execute(EffectContext context)
        {
            var world = context?.World as ICarrierWorld;
            if (world == null || context.Args.Generation > 0) return;
            float damage = context.Args.Amount > 0f ? context.Args.Amount : fallbackDamage;
            world.HitNearest(context.OwnerId, context.Args.Carrier, tags | (context.Args.SubjectTags & (AugTag.MELEE | AugTag.DASH | AugTag.DEF)),
                context.Args.Position, context.Args.TargetId, context.GetValue(radiusKey, 3.5f), damage * context.GetValue(damageFactorKey, 0.6f),
                context.Args.Generation + 1);
        }
    }

    /// <summary>Goes through: a line behind the landing point, in the direction of the action, hits whoever stands there.</summary>
    [Serializable]
    public sealed class PierceBehindEffect : IAugmentationEffect
    {
        public string lengthKey = "length";
        public string damageFactorKey = "damageFactor";
        public float fallbackDamage = 8f;
        public AugTag tags;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IDeployWorld;
            if (world == null || context.Args.Generation > 0) return;
            var dir = context.Args.Direction;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
            float damage = context.Args.Amount > 0f ? context.Args.Amount : fallbackDamage;
            var from = context.Args.Position + dir * 0.7f;
            world.LineStrike(context.OwnerId, from, from + dir * context.GetValue(lengthKey, 3f), 0.4f,
                damage * context.GetValue(damageFactorKey, 0.6f), tags | (context.Args.SubjectTags & (AugTag.MELEE | AugTag.DASH | AugTag.DEF)), 1);
        }
    }
}
