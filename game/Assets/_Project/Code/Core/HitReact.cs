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

        /// <summary>A parry succeeded: the weapon of this player flashes white (<see cref="ParrySeconds"/>).</summary>
        public static event Action<int> Parried;
        public const float ParrySeconds = 0.1f;

        public static void Raise(int victimId) => Hurt?.Invoke(victimId);
        public static void RaiseParry(int parrierId) => Parried?.Invoke(parrierId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Hurt = null; Parried = null; }
    }
}
