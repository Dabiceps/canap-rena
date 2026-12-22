using CanapRena.Gameplay;

namespace CanapRena.Presentation
{
    /// <summary>
    /// When the sound of one player's strike starts, on the clock of the simulation: the whoosh peaks as the damage begins, a shot rings
    /// as it leaves, a cancelled preparation silences what had started. Pure: call <see cref="Step"/> once per image.
    /// </summary>
    public sealed class StrikeCue
    {
        public enum Order { None, Lift, Whoosh, Shot, Cancel }

        /// <summary>Peak of the files epee_* and epee_vite_* after their start (s).</summary>
        public const float SlowPeak = 0.11f, FastPeak = 0.04f;
        /// <summary>From this startup, the preparation is long enough to be heard (heavy sword).</summary>
        public const float LiftFrom = 0.25f;
        const float SimulationStep = 0.02f;

        int _strike = -1;
        bool _lifted, _done, _landed;

        public static bool IsFast(float startup) => startup < SlowPeak;

        /// <param name="delay">Seconds of the simulation to wait before the sound starts (less than one step).</param>
        public Order Step(int strike, PlayerAction action, float time, float startup, bool ranged, out float delay)
        {
            delay = 0f;
            bool preparing = action == PlayerAction.StrikeStartup, landed = action == PlayerAction.StrikeActive || action == PlayerAction.StrikeRecovery;
            if (strike != _strike)
            {
                if (!preparing && !landed) return Order.None;
                _strike = strike;
                _lifted = _done = _landed = false;
            }
            if (_landed) return Order.None;
            if (landed)
            {
                _landed = true;
                if (_done) return Order.None;
                _done = true;
                return ranged ? Order.Shot : Order.Whoosh; // a slow image skipped the preparation: late is better than nothing
            }
            if (!preparing)
            {
                _landed = true;
                return _lifted || _done ? Order.Cancel : Order.None;
            }
            if (ranged || _done) return Order.None;
            float wait = startup - (IsFast(startup) ? FastPeak : SlowPeak) - time;
            if (wait < SimulationStep)
            {
                _done = true;
                delay = wait > 0f ? wait : 0f;
                return Order.Whoosh;
            }
            if (_lifted || startup < LiftFrom) return Order.None;
            _lifted = true;
            return Order.Lift;
        }
    }
}
