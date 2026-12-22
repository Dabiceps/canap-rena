using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The looping themes (Resources/Music/menu, and Resources/Music/combat: one file or a folder), on their own sources, across the
    /// scenes. Each round draws its fight theme (ThemePicker); the old one fades out under the new one. Without any file, nothing is
    /// created and the game sounds as before. With one side only, the other is silent. Silent with -mute.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        // The files are all at -23.5 LUFS (docs/audio/da/musique): at the default options, about 15 dB under a hit, 8 under the countdown, above the steps.
        const float MasterVolume = 0.38f;
        const float ScanInterval = 0.4f;

        readonly MusicMix _mix = new MusicMix();
        AudioSource _menu, _fight, _leaving; // _leaving: the fight theme of the round before, on its way out
        AudioClip[] _fights;
        ThemePicker _picker;
        int _round = -1;
        float _swap = 1f; // 0 = the theme before, 1 = the theme of this round
        GameplayWorldHost _host;
        float _nextScan;

        public AudioSource MenuSource => _menu;
        public AudioSource FightSource => _fight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SfxPlayer.IsMuted() || !GameOptions.HasMusic) return;
            Create(Resources.Load<AudioClip>(GameOptions.MenuMusic), Resources.LoadAll<AudioClip>(GameOptions.FightMusic));
        }

        public static MusicPlayer Create(AudioClip menu, params AudioClip[] fights)
        {
            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            var player = go.AddComponent<MusicPlayer>();
            player._menu = player.AddSource(menu);
            player._fights = System.Array.FindAll(fights, c => c != null);
            player._picker = new ThemePicker(player._fights.Length, System.Environment.TickCount);
            player._fight = player.AddSource(null);
            player._leaving = player.AddSource(null);
            return player;
        }

        AudioSource AddSource(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = 0; // never the one that is cut
            s.volume = 0f;
            return s;
        }

        void OnEnable() => SfxPlayer.Heavy += _mix.Blow;
        void OnDisable() => SfxPlayer.Heavy -= _mix.Blow;

        void Update()
        {
            if (_host == null && Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                _host = FindAnyObjectByType<GameplayWorldHost>();
            }
            var round = _host != null ? _host.Round : null;
            var phase = round != null ? round.Phase : RoundPhase.Idle;
            bool fight = phase != RoundPhase.Idle && phase != RoundPhase.MatchEnd; // the podium comes back to the calm theme
            bool quiet = fight && (phase == RoundPhase.Draft || phase == RoundPhase.Vote || phase == RoundPhase.Countdown || Time.timeScale == 0f);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (!fight) _round = -1;
            else if (round.RoundNumber != _round) { _round = round.RoundNumber; NextTheme(); }
            _swap = Mathf.MoveTowards(_swap, 1f, dt / MusicMix.FadeTime);
            _mix.Step(dt, fight, quiet);
            Apply(_menu, _mix.Menu);
            Apply(_fight, _mix.Fight * Mathf.Sin(_swap * Mathf.PI * 0.5f));
            Apply(_leaving, _swap < 1f ? _mix.Fight * Mathf.Cos(_swap * Mathf.PI * 0.5f) : 0f);
        }

        void NextTheme()
        {
            int before = _picker.Current, now = _picker.Next();
            if (now == before) return; // one theme or none: it goes on
            (_fight, _leaving) = (_leaving, _fight);
            _fight.Stop();
            _fight.clip = _fights[now];
            _fight.volume = 0f;
            _swap = _mix.Fight > 0f && _leaving.clip != null ? 0f : 1f; // out of the menu, the menu fade is enough
        }

        // A theme starts from its beginning when it comes in and stops once it is out.
        static void Apply(AudioSource s, float volume)
        {
            if (s.clip == null) return;
            s.volume = volume * MasterVolume * GameOptions.MusicVolume;
            if (volume > 0f && !s.isPlaying) s.Play();
            else if (volume <= 0f && s.isPlaying) s.Stop();
        }
    }
}
