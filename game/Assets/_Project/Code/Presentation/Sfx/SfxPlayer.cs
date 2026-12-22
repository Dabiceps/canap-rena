using System;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Placeholder sound player, hooked at launch (no scene change). Finds the GameplayWorldHost by polling (the scene may be
    /// reloaded on replay), plays short 2D clips from a small AudioSource pool on gameplay events, and watches the round
    /// controller (countdown, go, draft pick) by polling its public state. One-way: the simulation never knows this code.
    /// Respects the <c>-mute</c> launch option (nothing is loaded, nothing plays).
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        const int PoolSize = 16; // FEEL §4: 16 voices, the impacts first
        const float MasterVolume = 0.6f;
        const float PitchSpread = 0.05f;
        const float ScanInterval = 0.4f;
        const float MinRepeat = 0.04f; // same clip, same moment: one play only (no stacking on multi-hits)
        const int MaxPlayers = 4;

        enum Id { Strike, Hit, Dash, Spell, Death, Explosion, Countdown, Pick, Body, Fall, Ready, Refused, Count }

        static readonly string[] ClipNames = { "strike", "hit", "dash", "spell", "death", "explosion", "countdown", "pick", "hit", "dash", "pick", "hit" };
        static readonly float[] ClipVolumes = { 0.8f, 1f, 0.6f, 0.8f, 1f, 1f, 0.7f, 0.8f, 0.7f, 0.7f, 0.4f, 0.5f };

        readonly AudioClip[] _clips = new AudioClip[(int)Id.Count];
        readonly float[] _lastPlayed = new float[(int)Id.Count];
        readonly bool[] _chosen = new bool[MaxPlayers];
        AudioSource[] _sources;
        int _next;
        GameplayWorldHost _host;
        float _nextScan;
        RoundPhase _phase = RoundPhase.Idle;
        int _lastTick = -1;
        System.Random _rng;
        readonly SoundGate _gate = new SoundGate((int)Id.Count, MaxPlayers);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (IsMuted()) return;
            if (FindAnyObjectByType<SfxPlayer>() != null) return;
            var go = new GameObject("SfxPlayer");
            DontDestroyOnLoad(go);
            go.AddComponent<SfxPlayer>();
        }

        static bool IsMuted()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "-mute", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void Awake()
        {
            _rng = new System.Random(20260);
            for (int i = 0; i < _clips.Length; i++)
            {
                _clips[i] = Resources.Load<AudioClip>("Sfx/" + ClipNames[i]);
                _lastPlayed[i] = -10f;
            }
            _sources = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f; // 2D
                _sources[i] = s;
            }
        }

        void OnDestroy()
        {
            if (_host != null) _host.GameplayEventRaised -= OnEvent;
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                if (_host == null)
                {
                    _host = FindAnyObjectByType<GameplayWorldHost>();
                    if (_host != null) _host.GameplayEventRaised += OnEvent;
                }
            }
            WatchRound();
        }

        void OnEvent(GameplayEvent e)
        {
            switch (e.Kind)
            {
                case GameplayEventKind.Strike: Play(Id.Strike); break;
                case GameplayEventKind.Hit: OnHit(in e); break;
                case GameplayEventKind.Dash: Play(Id.Dash); break;
                case GameplayEventKind.Cast: Play(Id.Spell); break;
                case GameplayEventKind.Death: Play(Id.Death); break;
                case GameplayEventKind.DashReady: PlayPitched(Id.Ready, 1.8f); break; // a small click
                case GameplayEventKind.SpellReady: if (e.Amount >= 3f) PlayPitched(Id.Ready, 1.5f); break;
                case GameplayEventKind.PressRefused: PlayPitched(Id.Refused, 0.35f); break; // a dull "toc"
                case GameplayEventKind.Fall: PlayPitched(Id.Fall, 0.45f); break; // the moment the ground goes (provisional: the dash air, low)
                case GameplayEventKind.Explosion: Play(Id.Explosion); break;
            }
        }

        // The round controller exposes its state, not an event stream, to this assembly: poll the phase.
        void WatchRound()
        {
            var round = _host != null ? _host.Round : null;
            if (round == null) { _phase = RoundPhase.Idle; return; }

            var phase = round.Phase;
            if (phase != _phase)
            {
                if (phase == RoundPhase.Countdown) _lastTick = -1;
                else if (_phase == RoundPhase.Countdown && phase == RoundPhase.Active) PlayPitched(Id.Countdown, 1.5f); // go
                if (phase == RoundPhase.Draft) SnapshotChosen(round); // stale choices from the last draft must not ring
                _phase = phase;
            }

            if (phase == RoundPhase.Countdown)
            {
                int tick = (int)round.PhaseTime;
                if (tick != _lastTick)
                {
                    _lastTick = tick;
                    PlayPitched(Id.Countdown, 1f);
                }
            }
            else if (phase == RoundPhase.Draft)
            {
                for (int p = 0; p < MaxPlayers; p++)
                {
                    var d = round.GetDraft(p);
                    bool has = d != null && d.HasChosen;
                    if (has && !_chosen[p]) Play(Id.Pick);
                    _chosen[p] = has;
                }
            }
        }

        void SnapshotChosen(RoundController round)
        {
            for (int p = 0; p < MaxPlayers; p++)
            {
                var d = round.GetDraft(p);
                _chosen[p] = d != null && d.HasChosen;
            }
        }

        // The weapon says "it hit", the body says "it is him": two sounds, the body lower, one pitch per player.
        void OnHit(in GameplayEvent e)
        {
            if (e.Continuous || e.PlayerId == e.OtherId) return; // zones and burns: nothing here
            float now = Time.unscaledTime;
            if (!_gate.Allow((int)Id.Hit, e.OtherId, now)) return;
            PlayPitched(Id.Hit, 1f + ((float)_rng.NextDouble() * 2f - 1f) * PitchSpread, gated: true);
            PlayPitched(Id.Body, 0.75f - 0.07f * Mathf.Clamp(e.OtherId, 0, MaxPlayers - 1), gated: true);
        }

        void Play(Id id)
        {
            float pitch = 1f + ((float)_rng.NextDouble() * 2f - 1f) * PitchSpread;
            PlayPitched(id, pitch);
        }

        void PlayPitched(Id id, float pitch, bool gated = false)
        {
            var clip = _clips[(int)id];
            if (clip == null || _sources == null) return;
            float now = Time.unscaledTime;
            if (!gated && now - _lastPlayed[(int)id] < MinRepeat) return;
            _lastPlayed[(int)id] = now;

            var s = _sources[_next];
            _next = (_next + 1) % PoolSize; // round robin: the oldest sound is stolen when all 8 are busy
            s.clip = clip;
            s.pitch = pitch;
            s.volume = MasterVolume * ClipVolumes[(int)id];
            s.Play();
        }
    }
}
