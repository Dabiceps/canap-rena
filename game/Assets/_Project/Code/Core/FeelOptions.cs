namespace CanapRena.Core
{
    /// <summary>Kept for the callers of FEEL §4: everything is stored by <see cref="GameOptions"/>, the one source the menu writes.</summary>
    public static class FeelOptions
    {
        public static float ShakeScale
        {
            get => GameOptions.ShakeScale;
            set => GameOptions.CameraShake = value > 0f;
        }

        public static float RumbleScale(int playerId) => GameOptions.RumbleScale(playerId);
        public static void SetRumbleScale(int playerId, float value) => GameOptions.SetRumbleScale(playerId, value);

        public static bool ReducedFlashes
        {
            get => GameOptions.ReducedFlashes;
            set => GameOptions.ReducedFlashes = value;
        }

        /// <summary>The painted blood of the blows (drops, stains). Off = the blows keep their impact and their sparks.</summary>
        public static bool Blood
        {
            get => GameOptions.Blood;
            set => GameOptions.Blood = value;
        }
    }
}
