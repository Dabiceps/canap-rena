using System;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Static relay of the round events for presentation scripts that cannot reference the match assembly (camera).
    /// The match host publishes, presentation subscribes; nothing flows back into the simulation.
    /// </summary>
    public static class RoundEventBus
    {
        public static event Action<RoundEvent> Raised;

        public static void Publish(in RoundEvent e) => Raised?.Invoke(e);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSubscribers() => Raised = null;
    }
}
