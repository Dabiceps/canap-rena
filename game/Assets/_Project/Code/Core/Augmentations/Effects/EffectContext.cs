using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Everything an effect may read or act upon. Filled by AugmentationLoadout, reused between calls.</summary>
    public sealed class EffectContext
    {
        public int OwnerId;
        public StatSheet OwnerStats;
        public IEffectWorld World;
        public AugmentationInstance Source;
        public TriggerKind Trigger;
        public TriggerArgs Args;

        public int Level => Source != null ? Source.Level : 1;

        /// <summary>
        /// True when this card must not make anything here (BUILDS.md): a card of a carrier acts once per lineage, so it is blocked when it already
        /// acted on an ancestor of the subject; a card that is not tracked (global) keeps the generation rule, <paramref name="maxSourceGeneration"/>.
        /// </summary>
        public bool Blocked(int maxSourceGeneration)
        {
            if (Tracked) return (Args.Lineage & Source.Bit) != 0UL;
            return Args.Generation > maxSourceGeneration;
        }

        /// <summary>True when the card is tracked and the subject belongs to a cast of BUILDS.md (Args.LaunchId): the lineage rules, not the generation cap.</summary>
        public bool Tracked => Source != null && Source.Bit != 0UL && Args.LaunchId != 0;

        /// <summary>What the children of this card carry: the lineage of the subject plus the card itself.</summary>
        public ulong LineageAfter => Tracked ? Args.Lineage | Source.Bit : 0UL;

        /// <summary>Size of the subject relative to the first shot of the cast (1 when it is not known).</summary>
        public float SubjectScale => Args.Scale > 0f ? Args.Scale : 1f;

        /// <summary>Value of <paramref name="key"/> for the source augmentation at its current level.</summary>
        public float GetValue(string key, float fallback = 0f)
        {
            if (Source != null && Source.Definition != null && Source.Definition.TryGetValue(key, Level, out float v)) return v;
            return fallback;
        }
    }

    /// <summary>Data describing what fired the trigger (the subject: projectile, strike, dash...).</summary>
    public struct TriggerArgs
    {
        public AugTag SubjectTags;
        /// <summary>Carrier that fired the trigger (None = the player itself).</summary>
        public Carrier Carrier;
        public int SubjectId;
        public int TargetId;
        /// <summary>Generation of the subject (GDD §4.3: base spell g0, child g+1, max depth 2).</summary>
        public int Generation;
        /// <summary>Magnitude of the subject: damage of the projectile / strike / hit that fired the trigger (0 if none).</summary>
        public float Amount;
        /// <summary>Strength of a weapon blow relative to the reference one (effects follow it, ARMES §3). 0 = not a weapon blow: 1.</summary>
        public float Strength;
        /// <summary>Radius of the subject when it has one (OnExplosion), else 0.</summary>
        public float Radius;
        public Vector3 Position;
        public Vector3 Direction;
        /// <summary>OnStrike: rank of the blow in the chain (1, 2, 3...). 0 elsewhere.</summary>
        public int Chain;
        /// <summary>Bits of the cards that already acted on the ancestors of the subject (EffectContext.Blocked).</summary>
        public ulong Lineage;
        /// <summary>Size of the subject relative to the first shot of its cast (0 = not known, read as 1).</summary>
        public float Scale;
        /// <summary>The cast the subject belongs to: the 40 objects and the 60 damage per person are counted per launch (0 = none).</summary>
        public int LaunchId;
    }
}
