namespace CanapRena.Core
{
    /// <summary>
    /// Choices made in the menus and read when a match starts. Shared contract: the UI writes it, the match reads it.
    /// Defaults = what the game did before the menus existed, so tests and dev scenes keep their behaviour.
    /// Maps are the TextAssets of Resources/Maps (asset name = MapId, displayed name = "name" in the JSON).
    /// </summary>
    public static class MatchSettings
    {
        /// <summary>Asset name in Resources/Maps. Empty = the map set in the scene.</summary>
        public static string MapId = "";
        /// <summary>Bots added to the human players (total capped at 4).</summary>
        public static int BotCount;
        /// <summary>Random map events (GDD 6.3).</summary>
        public static bool EventsEnabled;
        /// <summary>Rounds to win. 0 = the value of RoundTuning.</summary>
        public static int TargetScore;
        /// <summary>Weapon and spell choices, one card per round with "Sur quoi ?". On by default; tests that predate the kit turn it off.</summary>
        public static bool KitEnabled = true;

        public static void Reset()
        {
            MapId = "";
            BotCount = 0;
            EventsEnabled = false;
            TargetScore = 0;
            KitEnabled = true;
        }

        // Statics survive Play when domain reload is off.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Reset();
    }
}
