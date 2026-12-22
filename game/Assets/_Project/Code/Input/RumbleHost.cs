using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanapRena.Input
{
    /// <summary>
    /// Drives the vibration of each player's gamepad from the gameplay and round events. Installed by itself in a match scene;
    /// only the pad concerned vibrates, everything stops on pause, at the end of a round, on disconnection and on quit.
    /// </summary>
    public sealed class RumbleHost : MonoBehaviour, IRumbleOutput
    {
        RumbleMixer _mixer;
        GameplayWorldHost _host;
        readonly Dictionary<int, Gamepad> _pads = new Dictionary<int, Gamepad>();
        readonly List<int> _ids = new List<int>();
        bool _paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindFirstObjectByType<PlayerInputSource>() == null || FindFirstObjectByType<RumbleHost>() != null) return;
            new GameObject("RumbleHost").AddComponent<RumbleHost>();
        }

        void OnEnable()
        {
            _mixer = new RumbleMixer(this, FeelOptions.RumbleScale);
            RoundEventBus.Raised += OnRound;
        }

        void OnDisable()
        {
            RoundEventBus.Raised -= OnRound;
            if (_host != null) _host.GameplayEventRaised -= OnEvent;
            _host = null;
            StopAll();
        }

        void OnApplicationQuit() => StopAll();

        void OnRound(RoundEvent e)
        {
            RefreshPads();
            _mixer.Handle(in e, _ids);
        }

        void OnEvent(GameplayEvent e) => _mixer.Handle(in e);

        void RefreshPads()
        {
            _pads.Clear();
            _ids.Clear();
            foreach (var agent in FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
            {
                if (agent.Simulation == null) continue;
                _ids.Add(agent.Simulation.Id);
                if ((agent.CommandSource != null ? agent.CommandSource : agent.GetComponent<PlayerCommandSource>()) is PlayerInputSource source && source.BoundGamepad != null) _pads[agent.Simulation.Id] = source.BoundGamepad;
            }
            _ids.Sort();
        }

        void Update()
        {
            if (_host == null && GameplayWorldHost.Current != null)
            {
                _host = GameplayWorldHost.Current;
                _host.GameplayEventRaised += OnEvent;
                RefreshPads();
            }
            if (Time.timeScale <= 0f)
            {
                if (!_paused) { _paused = true; _mixer.StopAll(); }
                return;
            }
            _paused = false;
            _mixer.Update(Time.unscaledDeltaTime);
        }

        public void Set(int playerId, float low, float high)
        {
            if (_pads.TryGetValue(playerId, out var pad) && pad != null && pad.added) pad.SetMotorSpeeds(low, high);
        }

        public void StopAll()
        {
            foreach (var pad in _pads.Values) if (pad != null && pad.added) { pad.SetMotorSpeeds(0f, 0f); pad.ResetHaptics(); }
        }
    }
}
