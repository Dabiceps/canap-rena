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
    }
}
