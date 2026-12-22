using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>Where vibrations go. The real one drives a gamepad; tests use a fake.</summary>
    public interface IRumbleOutput
    {
        /// <summary>Motor speeds 0-1 of one player's pad: low = heavy (weight), high = light (precision).</summary>
        void Set(int playerId, float low, float high);
        void StopAll();
    }

    /// <summary>
    /// Turns events into vibrations (FEEL §2), only on the pad of the player concerned: the strongest value per motor, 300 ms at most.
    /// Never carries information alone (the image and the sound say the same). All values are estimates.
    /// </summary>
    public sealed class RumbleMixer
    {
        public const float MaxSeconds = 0.3f;
        public const float HeavyDamage = 20f;
        const float ContinuousInterval = 0.5f;

        struct Burst { public float Low, High, Left; }

        readonly IRumbleOutput _output;
        readonly Func<int, float> _scale;
        readonly Dictionary<int, List<Burst>> _pulses = new Dictionary<int, List<Burst>>();
        readonly Dictionary<int, float> _lastContinuous = new Dictionary<int, float>();
        readonly Dictionary<int, bool> _wasOn = new Dictionary<int, bool>();
        float _clock;

        /// <param name="scale">Per-player intensity 0-1 (option), null = full.</param>
        public RumbleMixer(IRumbleOutput output, Func<int, float> scale = null)
        {
            _output = output;
            _scale = scale;
        }

        public void Pulse(int playerId, float low, float high, float milliseconds)
        {
            if (playerId < 0 || (low <= 0f && high <= 0f)) return;
            if (!_pulses.TryGetValue(playerId, out var list)) _pulses[playerId] = list = new List<Burst>(4);
            list.Add(new Burst { Low = low, High = high, Left = Math.Min(milliseconds / 1000f, MaxSeconds) });
        }

        public void Handle(in GameplayEvent e)
        {
            switch (e.Kind)
            {
                case GameplayEventKind.Dash: Pulse(e.PlayerId, 0f, 0.35f, 60f); break;
                case GameplayEventKind.DashReady: Pulse(e.PlayerId, 0f, 0.15f, 30f); break;
                case GameplayEventKind.DashBlocked: Pulse(e.PlayerId, 0.2f, 0.2f, 60f); break;
                case GameplayEventKind.Strike: Pulse(e.PlayerId, 0f, 0.15f, 40f); break;
                case GameplayEventKind.Cast: Pulse(e.PlayerId, 0.1f, 0.3f, 50f); break;
                case GameplayEventKind.Hit: OnHit(in e); break;
                case GameplayEventKind.Parried:
                    Pulse(e.PlayerId, 0.3f, 0.8f, 90f);
                    Pulse(e.OtherId, 0.5f, 0.2f, 120f);
                    break;
                case GameplayEventKind.Death:
                    if (e.OtherId >= 0 && e.OtherId != e.PlayerId) Pulse(e.OtherId, 0.7f, 0.7f, 180f);
                    Pulse(e.PlayerId, 1f, 0.6f, 300f);
                    break;
                case GameplayEventKind.Fall:
                    Pulse(e.PlayerId, 0.6f, 0f, 250f);
                    if (e.OtherId >= 0 && e.OtherId != e.PlayerId) Pulse(e.OtherId, 0.2f, 0.5f, 100f);
                    break;
            }
        }

        void OnHit(in GameplayEvent e)
        {
            if (e.PlayerId == e.OtherId) return; // damage to self
            if (e.Continuous)
            {
                if (_lastContinuous.TryGetValue(e.OtherId, out float last) && _clock - last < ContinuousInterval) return;
                _lastContinuous[e.OtherId] = _clock;
                Pulse(e.OtherId, 0.15f, 0f, 50f);
                return;
            }
            bool heavy = e.Amount >= HeavyDamage;
            bool spell = e.Tags.HasAny(AugTag.PROJ) && !e.Tags.HasAny(AugTag.MELEE);
            if (spell)
            {
                Pulse(e.PlayerId, 0f, 0.3f, 50f);
                Pulse(e.OtherId, 0.4f, 0.3f, 100f);
            }
            else if (heavy)
            {
                Pulse(e.PlayerId, 0.6f, 0.5f, 130f);
                Pulse(e.OtherId, 0.9f, 0.5f, 200f);
            }
            else
            {
                Pulse(e.PlayerId, 0.15f, 0.45f, 70f);
                Pulse(e.OtherId, 0.5f, 0.3f, 120f);
            }
        }

        public void Handle(in RoundEvent e, System.Collections.Generic.IReadOnlyList<int> playerIds)
        {
            switch (e.Kind)
            {
                case RoundEventKind.RoundStarted:
                    StopAll();
                    for (int i = 0; i < playerIds.Count; i++) Pulse(playerIds[i], 0.2f, 0.4f, 80f);
                    break;
                case RoundEventKind.RoundWon:
                    StopAll();
                    Pulse(e.PlayerId, 0.4f, 0.4f, 300f);
                    break;
                case RoundEventKind.RoundDrawn:
                case RoundEventKind.DraftOpened:
                case RoundEventKind.VoteOpened:
                case RoundEventKind.MatchWon:
                    StopAll();
                    break;
            }
        }

        public void Update(float dt)
        {
            _clock += dt;
            foreach (var pair in _pulses)
            {
                var list = pair.Value;
                float low = 0f, high = 0f;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var p = list[i];
                    low = Math.Max(low, p.Low);
                    high = Math.Max(high, p.High);
                    p.Left -= dt;
                    if (p.Left <= 0f) list.RemoveAt(i); else list[i] = p;
                }
                float scale = _scale != null ? Math.Max(0f, Math.Min(1f, _scale(pair.Key))) : 1f;
                bool on = low > 0f || high > 0f;
                if (!on && !(_wasOn.TryGetValue(pair.Key, out var was) && was)) continue;
                _wasOn[pair.Key] = on;
                _output.Set(pair.Key, low * scale, high * scale);
            }
        }

        /// <summary>Pause, end of round, disconnection, quit: every motor to 0 and every pulse forgotten.</summary>
        public void StopAll()
        {
            foreach (var list in _pulses.Values) list.Clear();
            _wasOn.Clear();
            _output.StopAll();
        }
    }
}
