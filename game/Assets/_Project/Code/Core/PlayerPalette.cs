using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>Fixed player colours shared by the presentation and the UI. Beyond 4 players the palette wraps.</summary>
    public static class PlayerPalette
    {
        static readonly Color[] Colors =
        {
            new Color32(0xE8, 0x45, 0x3C, 0xFF), // P0 red
            new Color32(0x3C, 0x8D, 0xE8, 0xFF), // P1 blue
            new Color32(0xF2, 0xC2, 0x30, 0xFF), // P2 yellow
            new Color32(0x4C, 0xBF, 0x6B, 0xFF), // P3 green
        };

        static readonly string[] Names = { "Rouge", "Bleu", "Jaune", "Vert" };

        public static Color Get(int playerId) => Colors[Wrap(playerId)];

        public static string Name(int playerId) => Names[Wrap(playerId)];

        static int Wrap(int id)
        {
            int n = Colors.Length;
            return ((id % n) + n) % n;
        }
    }
}
