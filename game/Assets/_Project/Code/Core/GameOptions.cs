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
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(Mathf.Round(value * 10f) / 10f)); AudioListener.volume = Volume; }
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

        // Saved choices apply from the first scene; nothing saved = nothing changed (-mute keeps the listener paused anyway).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            if (PlayerPrefs.HasKey(VolumeKey) && !AudioListener.pause) AudioListener.volume = Volume;
            if (PlayerPrefs.HasKey(FullscreenKey)) Screen.fullScreen = Fullscreen;
        }
    }
}
