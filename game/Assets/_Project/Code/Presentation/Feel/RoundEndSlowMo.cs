using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The end of a round (FEEL: "pose du gagnant et ralenti 0,6 s"): the time slows for 0.6 real seconds. The simulation only takes
    /// fixed steps of its own size, so it stays the same, just seen slower. It is counted in real time, so a menu never waits for it,
    /// and it gives up at once if anybody else touches the time scale (the pause).
    /// </summary>
    public sealed class RoundEndSlowMo : MonoBehaviour
    {
        public const float Scale = 0.35f, Seconds = 0.6f;

        float _until;
        bool _active;

        void OnEnable() => RoundEventBus.Raised += OnRoundEvent;

        void OnDisable()
        {
            RoundEventBus.Raised -= OnRoundEvent;
            Stop();
        }

        void OnRoundEvent(RoundEvent e)
        {
            if (e.Kind == RoundEventKind.RoundWon && Mathf.Approximately(Time.timeScale, 1f))
            {
                _active = true;
                _until = Time.unscaledTime + Seconds;
                Time.timeScale = Scale;
            }
            else if (_active && (e.Kind == RoundEventKind.DraftOpened || e.Kind == RoundEventKind.MatchWon || e.Kind == RoundEventKind.VoteOpened)) Stop();
        }

        void Update()
        {
            if (!_active) return;
            if (!Mathf.Approximately(Time.timeScale, Scale)) { _active = false; return; } // somebody else owns the time now (pause)
            if (Time.unscaledTime >= _until) Stop();
        }

        void Stop()
        {
            if (_active && Mathf.Approximately(Time.timeScale, Scale)) Time.timeScale = 1f;
            _active = false;
        }
    }
}
