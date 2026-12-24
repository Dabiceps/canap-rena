using CanapRena.Core;
using CanapRena.Match.Lobby;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed class ColorChoiceTests
    {
        static LobbyRoster Two()
        {
            var r = new LobbyRoster();
            r.TryJoin(LobbyRoster.KeyboardDevice, out _);
            r.TryJoin(5, out _);
            return r;
        }

        [TearDown] public void Reset() => PlayerPalette.Reset();

        [Test]
        public void Defaults_AreTheFourFirstColours()
        {
            var r = Two();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, r.ColorsOfSlots());
        }

        [Test]
        public void Cycle_SkipsAColourAnotherPlayerHolds()
        {
            var r = Two(); // slot 0 red, slot 1 blue
            Assert.IsTrue(r.CycleColor(0, 1));
            Assert.AreEqual(2, r.ColorOf(0), "blue is held by player 2: yellow");
            Assert.IsTrue(r.CycleColor(0, -1));
            Assert.AreEqual(0, r.ColorOf(0), "back to red, skipping blue again");
            Assert.IsTrue(r.CycleColor(0, -1));
            Assert.AreEqual(7, r.ColorOf(0), "wraps round");
        }

        [Test]
        public void Cycle_NeverGivesTwoPlayersTheSameColour_BotsIncluded()
        {
            var r = new LobbyRoster();
            for (int d = 0; d < 4; d++) r.TryJoin(10 + d, out _);
            for (int n = 0; n < 60; n++) r.CycleColor(n % 4, n % 3 == 0 ? -1 : 1);
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (int c in r.ColorsOfSlots()) Assert.IsTrue(seen.Add(c), "colour " + c + " twice");
            var two = Two();
            two.CycleColor(0, 1); two.CycleColor(1, 1);
            seen.Clear();
            foreach (int c in two.ColorsOfSlots()) Assert.IsTrue(seen.Add(c), "bots take colours nobody holds: " + c + " twice");
        }

        [Test]
        public void Leaving_FreesTheColour_AndTheOthersKeepTheirs()
        {
            var r = new LobbyRoster();
            r.TryJoin(1, out _); r.TryJoin(2, out _); r.TryJoin(3, out _);
            r.SetColor(2, 6); // third player turquoise
            r.Leave(2);       // second player leaves: the third moves to slot 1 with its colour
            Assert.AreEqual(2, r.Count);
            Assert.AreEqual(6, r.ColorOf(1));
            Assert.IsTrue(r.SetColor(0, 1), "blue was freed by the player who left");
            // a new player takes the default colour of its slot, or the first colour nobody holds
            r.TryJoin(9, out int slot);
            Assert.AreEqual(2, slot);
            Assert.AreEqual(2, r.ColorOf(2), "yellow: the default of slot 3, nobody holds it");
        }

        [Test]
        public void SetColor_RefusesATakenColour()
        {
            var r = Two();
            Assert.IsFalse(r.SetColor(0, 1));
            Assert.IsTrue(r.SetColor(0, 5));
            Assert.AreEqual(5, r.ColorOf(0));
        }

        [Test]
        public void Palette_FollowsTheRoster_AndResets()
        {
            var r = Two();
            r.SetColor(1, 6);
            PlayerPalette.Apply(r.ColorsOfSlots());
            Assert.AreEqual(PlayerPalette.ColorOfIndex(6), PlayerPalette.Get(1));
            Assert.AreEqual("Turquoise", PlayerPalette.Name(1));
            int v = PlayerPalette.Version;
            PlayerPalette.Apply(r.ColorsOfSlots());
            Assert.AreEqual(v, PlayerPalette.Version, "nothing changed");
            PlayerPalette.Reset();
            Assert.AreEqual("Bleu", PlayerPalette.Name(1));
        }

        [Test]
        public void Palette_EightColours_FarApart_NoGold_FourFirstUnchanged()
        {
            Assert.AreEqual(new Color32(0xE8, 0x45, 0x3C, 0xFF), (Color32)PlayerPalette.ColorOfIndex(0));
            Assert.AreEqual(new Color32(0x3C, 0x8D, 0xE8, 0xFF), (Color32)PlayerPalette.ColorOfIndex(1));
            Assert.AreEqual(new Color32(0xF2, 0xC2, 0x30, 0xFF), (Color32)PlayerPalette.ColorOfIndex(2));
            Assert.AreEqual(new Color32(0x4C, 0xBF, 0x6B, 0xFF), (Color32)PlayerPalette.ColorOfIndex(3));
            for (int a = 0; a < 8; a++)
            {
                if (a >= 4)
                {
                    Color.RGBToHSV(PlayerPalette.ColorOfIndex(a), out float h, out float s, out _);
                    Assert.IsFalse(s > 0.35f && h > 0.08f && h < 0.19f, PlayerPalette.NameOfIndex(a) + " is gold");
                }
                for (int b = a + 1; b < 8; b++)
                    Assert.Greater(Distance(PlayerPalette.ColorOfIndex(a), PlayerPalette.ColorOfIndex(b)), 70f, PlayerPalette.NameOfIndex(a) + " / " + PlayerPalette.NameOfIndex(b));
            }
        }

        // "redmean" colour distance on 0..255: weighs the channels like the eye does, so brightness counts as much as hue
        static float Distance(Color x, Color y)
        {
            float r1 = x.r * 255f, g1 = x.g * 255f, b1 = x.b * 255f, r2 = y.r * 255f, g2 = y.g * 255f, b2 = y.b * 255f;
            float rm = (r1 + r2) * 0.5f, dr = r1 - r2, dg = g1 - g2, db = b1 - b2;
            return Mathf.Sqrt((2f + rm / 256f) * dr * dr + 4f * dg * dg + (2f + (255f - rm) / 256f) * db * db);
        }
    }
}
