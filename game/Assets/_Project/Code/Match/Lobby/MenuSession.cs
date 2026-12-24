using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// What travels between the Boot menus and the match scene: who joined (device per slot) and where to come back.
    /// Empty when a dev scene is started directly, which then behaves as before (its own lobby, A to replay).
    /// </summary>
    public static class MenuSession
    {
        public const string BootScene = "Boot";
        /// <summary>Scene that hosts a match started from the menus.</summary>
        public const string MatchScene = "IlotTest";

        public enum Entry { Title, Setup }

        /// <summary>Joined players of the menu lobby; null = not started from the menus.</summary>
        public static LobbyRoster Roster;
        public static string[] Labels = new string[LobbyRoster.MaxPlayers];
        /// <summary>Screen the Boot scene opens on.</summary>
        public static Entry ReturnTo = Entry.Title;

        public static bool FromMenu => Roster != null && Roster.Count > 0;

        /// <summary>Copies the menu players into the match lobby; false when there is none.</summary>
        public static bool CopyTo(LobbyRoster roster, string[] labels)
        {
            if (!FromMenu) return false;
            for (int i = 0; i < Roster.Count; i++)
            {
                if (!roster.TryJoin(Roster.DeviceAt(i), out int slot)) continue;
                labels[slot] = Labels[i];
                roster.SetColor(slot, Roster.ColorOf(i)); // the colour chosen in the menus travels with the player
            }
            return roster.Count > 0;
        }

        public static void Clear()
        {
            Roster = null;
            Labels = new string[LobbyRoster.MaxPlayers];
            ReturnTo = Entry.Title;
            MatchSettings.Reset();
            PlayerPalette.Reset(); // colours are chosen at each lobby: nothing is kept between two launches
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Clear();
    }
}
