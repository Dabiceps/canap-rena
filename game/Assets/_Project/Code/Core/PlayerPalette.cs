using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>
    /// Player colours shared by the presentation and the UI. 8 colours exist; each of the 4 slots shows one of them (the 4 first by default:
    /// slot 0 red, 1 blue, 2 yellow, 3 green). The lobby chooses who has which and publishes the result with <see cref="Apply"/>; everything
    /// else keeps calling <see cref="Get"/> / <see cref="Name"/> with the player id (= the slot). Never used for spells.
    /// </summary>
    public static class PlayerPalette
    {
        public const int Count = 8, Slots = 4;

        static readonly Color[] Colors =
        {
            new Color32(0xE8, 0x45, 0x3C, 0xFF), // 0 Rouge
            new Color32(0x3C, 0x8D, 0xE8, 0xFF), // 1 Bleu
            new Color32(0xF2, 0xC2, 0x30, 0xFF), // 2 Jaune
            new Color32(0x4C, 0xBF, 0x6B, 0xFF), // 3 Vert
            new Color32(0xB0, 0x5C, 0xE0, 0xFF), // 4 Violet
            new Color32(0xFF, 0x8A, 0xB8, 0xFF), // 5 Rose
            new Color32(0x1E, 0xC8, 0xD8, 0xFF), // 6 Turquoise
            new Color32(0xF2, 0xF2, 0xF2, 0xFF), // 7 Blanc
        };

        static readonly string[] Names = { "Rouge", "Bleu", "Jaune", "Vert", "Violet", "Rose", "Turquoise", "Blanc" };

        static readonly int[] Chosen = { 0, 1, 2, 3 };

        /// <summary>Goes up each time the assignment changes: caches of materials made from a colour check it.</summary>
        public static int Version { get; private set; }

        public static Color ColorOfIndex(int index) => Colors[WrapIndex(index)];
        public static string NameOfIndex(int index) => Names[WrapIndex(index)];

        /// <summary>The colour index (0..7) a slot shows.</summary>
        public static int IndexOf(int playerId) => Chosen[Wrap(playerId)];

        public static Color Get(int playerId) => Colors[IndexOf(playerId)];

        public static string Name(int playerId) => Names[IndexOf(playerId)];

        /// <summary>Publishes the colour index of each of the 4 slots (null = the defaults).</summary>
        public static void Apply(int[] indices)
        {
            bool changed = false;
            for (int i = 0; i < Slots; i++)
            {
                int v = indices != null && i < indices.Length ? WrapIndex(indices[i]) : i;
                if (Chosen[i] != v) { Chosen[i] = v; changed = true; }
            }
            if (changed) Version++;
        }

        public static void Reset() => Apply(null);

        static int Wrap(int id) => ((id % Slots) + Slots) % Slots;
        static int WrapIndex(int index) => ((index % Count) + Count) % Count;
    }
}
