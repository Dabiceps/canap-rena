using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The two looping themes (Resources/Music/menu and Resources/Music/combat), on their own sources, across the scenes. Without any
    /// file, nothing is created and the game sounds as before. With one file only, the other side is silent. Silent with -mute.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const float MasterVolume = 0.5f;
        const float ScanInterval = 0.4f;

        readonly MusicMix _mix = new MusicMix();
        AudioSource _menu, _fight;
        GameplayWorldHost _host;
        float _nextScan;

        public AudioSource MenuSource => _menu;
        public AudioSource FightSource => _fight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SfxPlayer.IsMuted() || !GameOptions.HasMusic) return;
            Create(Resources.Load<AudioClip>(GameOptions.MenuMusic), Resources.Load<AudioClip>(GameOptions.FightMusic));
        }

        public static MusicPlayer Create(AudioClip menu, AudioClip fight)
        {
            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            var player = go.AddComponent<MusicPlayer>();
            player._menu = player.AddSource(menu);
            player._fight = player.AddSource(fight);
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
            bool quiet = fight && (phase == RoundPhase.Draft || phase == RoundPhase.Vote || Time.timeScale == 0f);
            _mix.Step(Mathf.Min(Time.unscaledDeltaTime, 0.1f), fight, quiet);
            Apply(_menu, _mix.Menu);
            Apply(_fight, _mix.Fight);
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
