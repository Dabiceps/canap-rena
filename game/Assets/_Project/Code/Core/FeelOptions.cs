using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>Feel options (FEEL §4): camera shake 0 / 50 / 100 %, vibration 0-100 % per player, reduced flashes. Saved in PlayerPrefs.</summary>
    public static class FeelOptions
    {
        const string ShakeKey = "feel.shake", RumbleKey = "feel.rumble.", FlashKey = "feel.reducedFlashes";

        /// <summary>0, 0.5 or 1.</summary>
        public static float ShakeScale
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(ShakeKey, 1f));
            set => PlayerPrefs.SetFloat(ShakeKey, Mathf.Clamp01(Mathf.Round(value * 2f) / 2f));
        }

        public static float RumbleScale(int playerId) => Mathf.Clamp01(PlayerPrefs.GetFloat(RumbleKey + playerId, 1f));
        public static void SetRumbleScale(int playerId, float value) => PlayerPrefs.SetFloat(RumbleKey + playerId, Mathf.Clamp01(value));

        public static bool ReducedFlashes
        {
            get => PlayerPrefs.GetInt(FlashKey, 0) != 0;
            set => PlayerPrefs.SetInt(FlashKey, value ? 1 : 0);
        }
    }
}
