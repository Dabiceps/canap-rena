using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>One effect plugged on one generic trigger. Effects are composed in the inspector via [SerializeReference].</summary>
    [Serializable]
    public sealed class EffectBinding
    {
        public TriggerKind trigger;
        [Tooltip("The trigger subject (projectile, strike...) must carry all these tags. None = any subject.")]
        public AugTag subjectFilter;
        [Tooltip("Seconds between two fires, Periodic only.")]
        [Min(0f)] public float period;
        [SerializeReference] public IAugmentationEffect effect;
    }
}
