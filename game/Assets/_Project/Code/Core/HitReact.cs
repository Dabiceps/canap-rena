using System;
using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>
    /// "Somebody was hit" for the looks (FEEL §1): the victim's ring, health bar and body react. Raised by the presentation on a real blow
    /// (never a zone tick), read by whoever draws the victim. Looks only: nothing here reaches the simulation.
    /// </summary>
    public static class HitReact
    {
        public const float WhiteSeconds = 0.05f, RingSeconds = 0.15f, RingScale = 1.5f, BarShakeSeconds = 0.3f;

        public static event Action<int> Hurt;

        public static void Raise(int victimId) => Hurt?.Invoke(victimId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Hurt = null;
    }
}
