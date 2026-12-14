namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// What the simulation exposes to status effects (burn, frost...). Separate from IEffectWorld so existing
    /// worlds and fakes stay valid; an effect asks for it with <c>context.World as IStatusWorld</c>.
    /// </summary>
    public interface IStatusWorld
    {
        void ApplyStatus(in StatusRequest request);
    }

    /// <summary>
    /// A status is data on the player hit, not code in the combat. One generic shape covers damage over time
    /// (burn), slow with stacks (frost) and a lock when the stacks are full (freeze).
    /// </summary>
    public struct StatusRequest
    {
        public int SourceId;
        public int TargetId;
        public string StatusId;
        public AugTag Tags;
        /// <summary>Seconds, refreshed by each application.</summary>
        public float Duration;
        /// <summary>Damage per second, per stack.</summary>
        public float DamagePerSecond;
        /// <summary>Fraction of move speed lost per stack (0.12 = -12 %).</summary>
        public float SlowPerStack;
        /// <summary>Stacks cap (min 1).</summary>
        public int MaxStacks;
        /// <summary>When the stacks reach MaxStacks (MaxStacks > 1): the target is locked this many seconds and the stacks reset. 0 = no lock.</summary>
        public float LockDuration;
    }
}
