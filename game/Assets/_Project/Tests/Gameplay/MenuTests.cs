using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Match.Lobby;
using CanapRena.UI;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed class MenuTests
    {
        [SetUp] public void Reset() => MenuSession.Clear();
        [TearDown] public void Restore() => MenuSession.Clear();

        static List<MatchSetup.Map> TwoMaps() => new List<MatchSetup.Map> { new MatchSetup.Map("A", "Alpha"), new MatchSetup.Map("B", "Beta") };

        [Test]
        public void Setup_OneHuman_NeedsABot()
        {
            var setup = new MatchSetup(1, TwoMaps());
            Assert.AreEqual(1, setup.Bots, "one human starts with one bot");
            setup.StepBots(-1);
            Assert.IsFalse(setup.CanStart);
            setup.StepBots(-1);
            Assert.AreEqual(3, setup.Bots, "wraps to the cap of 4 players");
            Assert.IsTrue(setup.CanStart);
        }

        [Test]
        public void Setup_FourHumans_NoBot()
        {
            var setup = new MatchSetup(4, TwoMaps());
            setup.StepBots(1);
            Assert.AreEqual(0, setup.Bots);
            Assert.IsTrue(setup.CanStart);
        }

        [Test]
        public void Setup_WritesMatchSettings_AndComesBackWithThem()
        {
            var setup = new MatchSetup(2, TwoMaps());
            setup.StepMap(1); // random -> first
            setup.StepMap(1); // second
            setup.ToggleEvents();
            setup.StepScore(3);
            setup.Apply();
            Assert.AreEqual("B", MatchSettings.MapId);
            Assert.IsTrue(MatchSettings.EventsEnabled);
            Assert.AreEqual(3, MatchSettings.TargetScore);
            var again = new MatchSetup(2, TwoMaps());
            Assert.AreEqual("Beta", again.MapLabel);
            Assert.IsTrue(again.Events);
        }

        [Test]
        public void Setup_RandomDrawsAListedMap_EmptyListWritesNothing()
        {
            new MatchSetup(2, TwoMaps()).Apply();
            CollectionAssert.Contains(new[] { "A", "B" }, MatchSettings.MapId);
            var empty = new MatchSetup(2, new List<MatchSetup.Map>());
            empty.StepMap(1);
            empty.Apply();
            Assert.AreEqual("", MatchSettings.MapId);
            Assert.AreEqual(UiStrings.MapDefault, empty.MapLabel);
        }

        /// <summary>The test island was drawn one game in eight (client, 2026-12-24): only the maps with their own look are offered.</summary>
        [Test]
        public void Maps_TheTestIslandIsNeverOffered_ButStaysThereForTheTests()
        {
            var ids = MatchSetup.LoadMaps().ConvertAll(m => m.Id);
            CollectionAssert.DoesNotContain(ids, "ILOT");
            Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Maps/ILOT"));
            Assert.GreaterOrEqual(ids.Count, 7);
            foreach (var id in ids) StringAssert.Contains("\"view\"", UnityEngine.Resources.Load<UnityEngine.TextAsset>("Maps/" + id).text, id + " has no look");
        }

        [Test]
        public void Session_CopiesJoinedDevicesInOrder()
        {
            var menu = new LobbyRoster();
            menu.TryJoin(12, out _);
            menu.TryJoin(LobbyRoster.KeyboardDevice, out _);
            MenuSession.Roster = menu;
            MenuSession.Labels = new[] { "Manette 1", "Clavier", null, null };
            var match = new LobbyRoster();
            var labels = new string[LobbyRoster.MaxPlayers];
            Assert.IsTrue(MenuSession.CopyTo(match, labels));
            Assert.AreEqual(12, match.DeviceAt(0));
            Assert.AreEqual("Clavier", labels[1]);
        }

        [Test]
        public void Icons_EveryCardHasItsOwnBadge_AndADistinctPicture()
        {
            var registry = AugmentationRegistry.Discover();
            var seen = new Dictionary<string, string>();
            foreach (var def in registry.All)
            {
                var sprite = AugmentationIcons.Get(def.id, def);
                Assert.IsNotNull(sprite, def.id);
                string picture = Hash128Of(sprite.texture);
                Assert.IsFalse(seen.ContainsKey(picture), def.id + " looks like " + (seen.ContainsKey(picture) ? seen[picture] : ""));
                seen[picture] = def.id;
            }
        }

        [Test]
        public void Icons_UnknownCardFallsBackOnItsFamily()
        {
            Assert.IsFalse(AugmentationIcons.HasBadge("AUG_PROJ_NEW_ONE"));
            Assert.AreEqual("PROJ", AugmentationIcons.FamilyOf("AUG_PROJ_NEW_ONE"));
            Assert.AreEqual("MAL", AugmentationIcons.FamilyOf("MAL_NEW"));
            Assert.AreEqual("STAT", AugmentationIcons.FamilyOf("SOMETHING"));
            Assert.IsNotNull(AugmentationIcons.Get("AUG_PROJ_NEW_ONE"));
        }

        [Test]
        public void PicturesPreparedAhead_AreTheSame()
        {
            SpriteCanvas Draw(int w)
            {
                var c = new SpriteCanvas(w, 60);
                c.Poly(new[] { new Vector2(3f, 5f), new Vector2(w - 9f, 12f), new Vector2(w - 30f, 55f), new Vector2(20f, 41f) }, new Color(0.7f, 0.31f, 0.12f, 0.8f), Color.black, 4f);
                return c;
            }
            Color32[] Pixels(Sprite s) => s.texture.GetPixels32();
            var direct = SpriteStore.Get("test-direct", () => Draw(120));
            SpriteStore.Prepare(() => SpriteStore.Get("test-ahead", () => Draw(120)));
            for (int i = 0; i < 2000 && SpriteStore.Waiting > 0; i++) { SpriteStore.Advance(); System.Threading.Thread.Sleep(1); }
            Assert.AreEqual(0, SpriteStore.Waiting);
            var ahead = SpriteStore.Get("test-ahead", () => throw new System.Exception("drawn twice"));
            CollectionAssert.AreEqual(Pixels(direct), Pixels(ahead));
            SpriteStore.Prepare(() => SpriteStore.Get("test-hurry", () => Draw(120))); // asked for before it was turned into a sprite
            CollectionAssert.AreEqual(Pixels(direct), Pixels(SpriteStore.Get("test-hurry", () => Draw(120))));
        }

        [Test]
        public void Shapes_BladeIsDrawnAndInkEdged()
        {
            var sprite = UiShapes.Blade(500, 84);
            Assert.AreEqual(500, (int)sprite.rect.width);
            var tex = sprite.texture;
            var middle = tex.GetPixel(250, 42);
            Assert.Greater(middle.a, 0.99f, "inside the blade");
            Assert.Greater(middle.r, 0.5f, "steel, not ink");
            Assert.AreEqual(0f, tex.GetPixel(499, 83).a, 0.01f, "outside the blade (cut tip, top right)");
            Assert.AreSame(sprite, UiShapes.Blade(500, 84), "cached");
        }

        [Test]
        public void Shapes_HiltIsInThePlayerColour()
        {
            var sprite = UiShapes.Guard(80, PlayerPalette.Get(1));
            Assert.AreEqual(136, (int)sprite.rect.width);
            Assert.AreEqual(116, (int)sprite.rect.height);
        }

        [Test]
        public void Hints_NamesFollowTheDevice()
        {
            Assert.AreEqual("Croix", HintBar.KeyName(InputFamily.PlayStation, HintAction.Confirm));
            Assert.AreEqual("A", HintBar.KeyName(InputFamily.Xbox, HintAction.Confirm));
            Assert.AreEqual("Entrée", HintBar.KeyName(InputFamily.Keyboard, HintAction.Confirm));
            Assert.AreEqual("Échap", HintBar.KeyName(InputFamily.Keyboard, HintAction.Back));
        }

        [Test]
        public void Options_RumbleAndFlashesAreStoredPerPlayer()
        {
            float old = GameOptions.RumbleScale(2);
            bool oldFlash = GameOptions.ReducedFlashes;
            GameOptions.SetRumbleScale(2, 0.5f);
            GameOptions.ReducedFlashes = true;
            Assert.AreEqual(0.5f, GameOptions.RumbleScale(2), 0.001f);
            Assert.AreEqual(1f, GameOptions.RumbleScale(1), 0.001f, "other players keep their own value");
            Assert.IsTrue(GameOptions.ReducedFlashes);
            GameOptions.SetRumbleScale(2, old);
            GameOptions.ReducedFlashes = oldFlash;
        }

        static string Hash128Of(UnityEngine.Texture2D texture)
        {
            var hash = new UnityEngine.Hash128();
            hash.Append(texture.GetRawTextureData());
            return hash.ToString();
        }
    }
}
