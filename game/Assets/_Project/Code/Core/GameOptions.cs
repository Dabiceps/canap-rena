using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>Player options (title and pause menus), saved in PlayerPrefs. Presentation reads them; the menus write them.</summary>
    public static class GameOptions
    {
        const string VolumeKey = "opt.volume", ShakeKey = "opt.shake", RotationKey = "opt.rotation", FullscreenKey = "opt.fullscreen";
        public const float VolumeStep = 0.1f;

        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(Mathf.Round(value * 10f) / 10f)); AudioListener.volume = Heard(Volume); }
        }

        const string MusicKey = "opt.music";
        static float _music = -1f;
        static bool? _hasMusic;
        /// <summary>Resources names: one menu theme, and one fight theme (Music/combat) or a folder of them (Music/combat/...). Drop the files there, nothing else to do.</summary>
        public const string MenuMusic = "Music/menu", FightMusic = "Music/combat";

        /// <summary>True once a theme is in the project; the menus show the music line only then.</summary>
        public static bool HasMusic => _hasMusic ??= Resources.Load<AudioClip>(MenuMusic) != null || Resources.LoadAll<AudioClip>(FightMusic).Length > 0;

        /// <summary>Volume of the music alone, under Volume. Read every frame by the music player: kept in memory.</summary>
        public static float MusicVolume
        {
            get => _music >= 0f ? _music : _music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.7f));
            set { _music = Mathf.Clamp01(Mathf.Round(value * 10f) / 10f); PlayerPrefs.SetFloat(MusicKey, _music); }
        }

        public static bool CameraShake
        {
            get => PlayerPrefs.GetInt(ShakeKey, 1) != 0;
            set => PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0);
        }

        /// <summary>Camera shake as a scale (0 = off, 1 = full): the one source for the shake, written by the menu (CameraShake).</summary>
        public static float ShakeScale => CameraShake ? 1f : 0f;

        const string RumbleKey = "opt.rumble.", FlashKey = "opt.reducedFlashes";

        /// <summary>Vibration per player, 0-1 (no menu line yet).</summary>
        public static float RumbleScale(int playerId) => Mathf.Clamp01(PlayerPrefs.GetFloat(RumbleKey + playerId, 1f));
        public static void SetRumbleScale(int playerId, float value) => PlayerPrefs.SetFloat(RumbleKey + playerId, Mathf.Clamp01(value));

        /// <summary>Fewer flashes (no menu line yet).</summary>
        public static bool ReducedFlashes
        {
            get => PlayerPrefs.GetInt(FlashKey, 0) != 0;
            set => PlayerPrefs.SetInt(FlashKey, value ? 1 : 0);
        }

        const string BloodKey = "opt.blood";
        /// <summary>Painted blood on the blows (no menu line yet).</summary>
        public static bool Blood
        {
            get => PlayerPrefs.GetInt(BloodKey, 1) != 0;
            set => PlayerPrefs.SetInt(BloodKey, value ? 1 : 0);
        }

        public static bool CameraRotation
        {
            get => PlayerPrefs.GetInt(RotationKey, 1) != 0;
            set => PlayerPrefs.SetInt(RotationKey, value ? 1 : 0);
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Screen.fullScreen = value; }
        }

        public static void Save() => PlayerPrefs.Save();

        // The automatic runs of the editor (batch mode) are silent from the first image, whatever the saved volume: somebody may be playing
        // on the same computer. The sounds still start, so the tests can follow them. The game and the open editor never come here.
        static bool Silent => Application.isEditor && Application.isBatchMode;
        /// <summary>The volume really given to the listener.</summary>
        public static float Heard(float volume) => Silent ? 0f : volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void SilenceEarly() { if (Silent) AudioListener.volume = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SilenceBeforeTheLogo() => SilenceEarly();

        // Saved choices apply from the first scene; nothing saved = nothing changed (-mute keeps the listener paused anyway).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            if (PlayerPrefs.HasKey(VolumeKey) && !AudioListener.pause) AudioListener.volume = Heard(Volume);
            if (PlayerPrefs.HasKey(FullscreenKey)) Screen.fullScreen = Fullscreen;
        }
    }
}
