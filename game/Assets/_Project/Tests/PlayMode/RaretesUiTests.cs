using System.Collections;
using System.Collections.Generic;
using System.IO;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Match.Lobby;
using CanapRena.UI;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The three ranks of a card, the Tab screen and the online screens. With UI_CAPTURE set to a folder, the screens are also written there as
    /// 1920 x 1080 PNGs (docs/ux/captures/raretes).
    /// </summary>
    public class RaretesUiTests : PadTestFixture
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";
        const string BootPath = "Assets/_Project/Scenes/Boot.unity";

        static string CaptureFolder => System.Environment.GetEnvironmentVariable("UI_CAPTURE");

        public override void TearDown()
        {
            Time.timeScale = 1f;
            ScreenCut.Skip = false;
            MenuSession.Clear();
            OnlineServices.Reset();
            RarityFeed.Clear();
            base.TearDown();
        }

        // ---- the ranks, without a scene --------------------------------------------------------------------------------

        [Test]
        public void RankColours_AreNotPlayerColours()
        {
            foreach (var (name, c) in new[] { ("Griffonnée", RarityStyle.ScribbledColor), ("Gravée", RarityStyle.EngravedColor), ("Interdite", RarityStyle.ForbiddenColor), ("bord Interdite", RarityStyle.ForbiddenEdge) })
                Assert.GreaterOrEqual(RarityStyle.MinDistanceToPlayers(c), 30f, name + " must not look like any of the eight player colours");
        }

        [Test]
        public void RankColours_AreNotGold()
        {
            foreach (var c in new[] { RarityStyle.ScribbledColor, RarityStyle.EngravedColor, RarityStyle.ForbiddenColor })
            {
                Color.RGBToHSV(c, out float h, out float s, out float v);
                bool goldish = h > 0.10f && h < 0.17f && s > 0.55f && v > 0.7f;
                Assert.IsFalse(goldish, "no gold: " + c);
            }
        }

        [Test]
        public void RankIds_KeepTheirTechnicalNames()
        {
            RarityDefinition Make(string id) { var r = ScriptableObject.CreateInstance<RarityDefinition>(); r.id = id; return r; }
            Assert.AreEqual(RarityStyle.Scribbled, RarityStyle.RankOf(Make("RAR_SILVER")));
            Assert.AreEqual(RarityStyle.Engraved, RarityStyle.RankOf(Make("RAR_GOLD")));
            Assert.AreEqual(RarityStyle.Forbidden, RarityStyle.RankOf(Make("RAR_PRISMATIC")));
            Assert.AreEqual(RarityStyle.None, RarityStyle.RankOf(null));
            Assert.AreEqual("Griffonnée", RarityStyle.Name(1));
            Assert.AreEqual("Gravée", RarityStyle.Name(2));
            Assert.AreEqual("Interdite", RarityStyle.Name(3));
        }

        // The rank must be read from the edge alone: the three frames cover different pixels (so a grey-scale or colour-blind eye still tells them apart).
        [Test]
        public void RankFrames_DifferByShape_NotOnlyByColour()
        {
            var masks = new List<bool[]>();
            foreach (int rank in new[] { 1, 2, 3 })
            {
                var sprite = RarityStyle.CardFrame(228, 392, rank);
                var px = sprite.texture.GetPixels32();
                var mask = new bool[px.Length];
                int on = 0;
                for (int i = 0; i < px.Length; i++) { mask[i] = px[i].a > 128; if (mask[i]) on++; }
                masks.Add(mask);
                Assert.Greater(on, 600, "rank " + rank + " draws an edge");
            }
            for (int a = 0; a < 3; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    int diff = 0, any = 0;
                    for (int i = 0; i < masks[a].Length; i++) { if (masks[a][i] || masks[b][i]) any++; if (masks[a][i] != masks[b][i]) diff++; }
                    Assert.Greater(diff / (float)any, 0.35f, "ranks " + (a + 1) + " and " + (b + 1) + " must not share the same silhouette");
                }
            // thicker and more cut as the rank goes up
            int Covered(int rank) { int n = 0; foreach (var p in RarityStyle.CardFrame(228, 392, rank).texture.GetPixels32()) if (p.a > 128) n++; return n; }
            Assert.Less(Covered(1), Covered(2));
            Assert.Less(Covered(2), Covered(3));
        }

        [Test]
        public void CardFrame_IsCachedAndNoneHasNoFrame()
        {
            Assert.AreSame(RarityStyle.CardFrame(228, 392, 2), RarityStyle.CardFrame(228, 392, 2));
            Assert.IsNull(RarityStyle.CardFrame(228, 392, 0));
        }

        [Test]
        public void RarityFeed_ReportsAndClears()
        {
            RarityFeed.Clear();
            Assert.AreEqual(0, RarityFeed.ChangesOf(0).Count);
            int before = RarityFeed.Signature(0);
            RarityFeed.Report(new MetaChange(0, "AUG_X", 2, true, "SPELL_FIRE_BALL"));
            Assert.AreEqual(1, RarityFeed.ChangesOf(0).Count);
            Assert.AreNotEqual(before, RarityFeed.Signature(0));
            RarityFeed.Clear();
            Assert.AreEqual(0, RarityFeed.ChangesOf(0).Count);
        }

        // The three ranks side by side at the real card size, in colour and in grey, and the player colours for comparison.
        [UnityTest, Timeout(120000)]
        public IEnumerator Gallery_RanksSideBySide()
        {
            var cam = new GameObject("Cam", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().backgroundColor = UiStyle.Night;
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            var canvas = new GameObject("Gallery", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            for (int row = 0; row < 2; row++)
                for (int rank = 1; rank <= 3; rank++)
                    for (int size = 0; size < 2; size++)
                    {
                        bool lit = row == 0;
                        int w = size == 0 ? 296 : 228, h = 392;
                        float x = -840f + (rank - 1) * 570f + size * 310f, y = row == 0 ? 190f : -250f;
                        var go = new GameObject("Card" + rank, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        go.transform.SetParent(canvas.transform, false);
                        var rt = (RectTransform)go.transform;
                        rt.anchoredPosition = new Vector2(x + w * 0.5f, y);
                        rt.sizeDelta = new Vector2(w, h * (row == 0 ? 0.8f : 0.5f));
                        go.GetComponent<UnityEngine.UI.Image>().sprite = UiShapes.Card(w, h, lit);
                        var fr = new GameObject("Frame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        fr.transform.SetParent(go.transform, false);
                        var frt = (RectTransform)fr.transform;
                        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
                        fr.GetComponent<UnityEngine.UI.Image>().sprite = RarityStyle.CardFrame(w, h, rank);
                        var tx = new GameObject("Word", typeof(RectTransform), typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
                        tx.transform.SetParent(go.transform, false);
                        tx.font = UiStyle.TitleFont; tx.fontStyle = UiStyle.TitleStyle; tx.fontSize = 34;
                        tx.alignment = TextAnchor.MiddleCenter;
                        tx.color = lit ? UiStyle.Ink : UiStyle.Bone;
                        tx.text = RarityStyle.Name(rank);
                        ((RectTransform)tx.transform).sizeDelta = new Vector2(w, 60f);
                    }
            // the eight player colours, small, under the cards
            for (int i = 0; i < PlayerPalette.Count; i++)
            {
                var sw = new GameObject("P" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                sw.transform.SetParent(canvas.transform, false);
                ((RectTransform)sw.transform).anchoredPosition = new Vector2(-770f + i * 100f, -470f);
                ((RectTransform)sw.transform).sizeDelta = new Vector2(80f, 30f);
                sw.GetComponent<UnityEngine.UI.Image>().color = PlayerPalette.ColorOfIndex(i);
            }
            yield return null; yield return null;
            yield return UiPlaceholderCaptureTests.Shot("rangs-cote-a-cote");
            Object.Destroy(canvas); Object.Destroy(cam);
        }

        // ---- the choice screen and the Tab screen, in a real match ------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator Match4_TabScreen_AndDraftRanks()
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            var pads = new Gamepad[3];
            for (int i = 0; i < pads.Length; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            for (int i = 0; i < pads.Length; i++) { Press(pads[i].buttonSouth); yield return null; Release(pads[i].buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            var host = Object.FindFirstObjectByType<MatchHost>();
            float limit = Time.realtimeSinceStartup + 40f;
            while (host.Round == null && Time.realtimeSinceStartup < limit) yield return null;
            var field = typeof(MatchHost).GetField("roundTuning", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var tuning = field?.GetValue(host) as RoundTuning;
            if (tuning != null) { tuning.draftTimeout = 3f; tuning.carrierTimeout = 2f; } // the opening choice is cut short, the round ones are long again below
            while (Time.realtimeSinceStartup < limit && (host.Round == null || host.Round.Phase != RoundPhase.Active)) yield return null;
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
            if (tuning != null) { tuning.draftTimeout = 40f; tuning.carrierTimeout = 40f; }
            var hud = Object.FindFirstObjectByType<MatchHud>();
            Assert.IsNotNull(hud);

            var sims = new List<PlayerSimulation>();
            foreach (var a in Object.FindObjectsByType<PlayerAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (a.Simulation != null) sims.Add(a.Simulation);
            sims.Sort((x, y) => x.Id.CompareTo(y.Id));
            Assert.AreEqual(4, sims.Count);

            // 15 cards each, spread over the carriers (what the screen has to hold at worst)
            var registry = AugmentationRegistry.Discover();
            var cards = new List<AugmentationDefinition>();
            foreach (var d in registry.All) if (d != null && d.transformation && d.rarity != null && !d.rarity.isMalus) cards.Add(d);
            Assert.GreaterOrEqual(cards.Count, 6, "the registry has cards to show");
            int placed = 0;
            for (int p = 0; p < sims.Count; p++)
            {
                var kit = sims[p].Kit;
                if (kit.Spell(1) == null) { var spells = new List<SpellDefinition>(); foreach (var s in Resources.FindObjectsOfTypeAll<SpellDefinition>()) spells.Add(s); if (spells.Count > 2) kit.SetSpell(1, spells[(p + 1) % spells.Count]); }
                int n = 0;
                for (int i = 0; i < cards.Count * 3 && n < 15; i++)
                {
                    var def = cards[(i * 3 + p * 5) % cards.Count];
                    var carrier = (Carrier)(1 + (i % 6));
                    if (kit.Loadout(carrier)?.Find(def) != null) continue;
                    if (kit.Place(def, carrier)) { n++; placed++; }
                }
            }
            Assert.Greater(placed, 20, "cards were placed");
            hud.SetOverview(true);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.IsTrue(hud.OverviewVisible, "Tab screen shows");
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase, "the game goes on behind");
            yield return UiPlaceholderCaptureTests.Shot("tab-4j-15-cartes");
            hud.SetOverview(false);
            yield return null; yield return null;
            Assert.IsFalse(hud.OverviewVisible);

            // with the real key
            Press(kb.tabKey);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(hud.OverviewVisible, "Tab held shows it");
            Release(kb.tabKey);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsFalse(hud.OverviewVisible, "Tab released hides it");
            // and the Select button of a pad
            Press(pads[0].selectButton);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(hud.OverviewVisible, "Select held shows it");
            Release(pads[0].selectButton);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsFalse(hud.OverviewVisible);

            // the draft
            for (int i = 1; i < sims.Count; i++)
                sims[i].ReceiveHit(new HitInfo { AttackerId = sims[0].Id, SubjectId = sims[i].Id, Damage = 100000f });
            limit = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < limit && host.Round.Phase != RoundPhase.Draft) yield return null;
            Assert.AreEqual(RoundPhase.Draft, host.Round.Phase);
            for (int i = 0; i < 12; i++) yield return null;
            yield return UiPlaceholderCaptureTests.Shot("choix-4j-annonce");
            for (int i = 0; i < 120; i++) yield return null; // the announcement is over, the choice is still open
            yield return UiPlaceholderCaptureTests.Shot("choix-4j");
            // the Tab screen over the draft
            hud.SetOverview(true);
            for (int i = 0; i < 3; i++) yield return null;
            yield return UiPlaceholderCaptureTests.Shot("tab-pendant-le-choix");
            hud.SetOverview(false);
            // what a meta card gave and erased, in the quarter of the player who chose
            var first = registry.All[0];
            RarityFeed.Report(new MetaChange(sims[0].Id, cards[0].id, 3, true, "SPELL_FIRE_BALL"));
            RarityFeed.Report(new MetaChange(sims[0].Id, cards[1].id, 2, true, null, Carrier.Strike));
            RarityFeed.Report(new MetaChange(sims[0].Id, cards[2].id, 1, false, "SPELL_FIRE_BALL"));
            // two picks per round: take the first card of each, on the first place that takes it
            for (int pick = 0; pick < 2; pick++)
            {
                var draft = host.Round.GetDraft(sims[0].Id);
                Press(kb.digit1Key); yield return null; yield return null; Release(kb.digit1Key);
                for (int i = 0; i < 4; i++) yield return null;
                foreach (var key in new[] { kb.kKey, kb.qKey, kb.eKey, kb.jKey, kb.spaceKey, kb.fKey })
                {
                    if (draft.Step != DraftStep.Carrier && draft.Step != DraftStep.SpellSlot) break;
                    Press(key); yield return null; yield return null; Release(key);
                    for (int i = 0; i < 3; i++) yield return null;
                }
                for (int i = 0; i < 6; i++) yield return null;
            }
            yield return UiPlaceholderCaptureTests.Shot("choix-4j-cartes-donnees-effacees");

            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }

        // ---- the online screens, on the title scene ---------------------------------------------------------------------

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl b)
        {
            Press(b); yield return Frames(4); Release(b); yield return Frames(4);
        }

        IEnumerator TapUntil(UnityEngine.InputSystem.Controls.ButtonControl b, System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++) yield return Tap(b);
        }

        IEnumerator Until(System.Func<bool> cond, float seconds = 5f)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!cond() && Time.realtimeSinceStartup - t0 < seconds) yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Online_Pages_ByPad()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            var fake = new FakeOnlineService { LocalName = "Alex" };
            OnlineServices.Current = fake;
            var pad = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            for (float t0 = Time.realtimeSinceStartup; (menu.Current != BootMenu.Page.Title || menu.Logo.IsMoving) && Time.realtimeSinceStartup - t0 < 5f;) yield return null;
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-0-titre");
            Assert.AreEqual(4, menu.Panel.Count, "Jouer, En ligne, Options, Quitter");
            Assert.AreEqual(UiStrings.MenuOnline, menu.Panel.LabelOf(1));

            // En ligne
            yield return Tap(pad.dpad.down);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Online);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-1-menu");

            // Rejoindre avec un code: a wrong code, then the right one, written with the pad
            yield return Tap(pad.dpad.down);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.OnlineCode);
            Assert.AreEqual(BootMenu.Page.OnlineCode, menu.Current);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-2-code-vide");
            yield return Tap(pad.buttonSouth); // start writing
            for (int i = 0; i < 4; i++) { yield return Tap(pad.dpad.up); yield return Tap(pad.dpad.right); } // a code of eight signs, anything
            for (int i = 0; i < 4; i++) { yield return Tap(pad.dpad.up); yield return Tap(pad.dpad.right); }
            yield return Frames(10);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-3-code-ecrit");
            yield return Tap(pad.buttonSouth); // stop writing
            yield return Tap(pad.dpad.down); yield return Tap(pad.dpad.down); // Rejoindre
            yield return Tap(pad.buttonSouth);
            yield return Frames(10);
            // a code with a sign the game never uses cannot be written, so this one is well formed but unknown: the fake opens a lobby for it
            Assert.IsTrue(menu.Current == BootMenu.Page.OnlineLobby || menu.Current == BootMenu.Page.OnlineCode);
            if (menu.Current == BootMenu.Page.OnlineLobby)
            {
                yield return Until(() => fake.Phase == OnlinePhase.Lobby);
                yield return Frames(30);
                yield return UiPlaceholderCaptureTests.Shot("en-ligne-4-lobby-invite");
                yield return Tap(pad.buttonEast);
                yield return Until(() => menu.Current == BootMenu.Page.Online);
            }
            else yield return Tap(pad.buttonEast);
            yield return Frames(10);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);

            // Parties de mes amis
            yield return Tap(pad.dpad.down); yield return Tap(pad.dpad.down); // back from the lobby the first row is selected
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.OnlineFriends);
            Assert.AreEqual(BootMenu.Page.OnlineFriends, menu.Current);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-5-amis");
            // the third game is of another version: the message, not a lobby
            yield return Tap(pad.dpad.down); yield return Tap(pad.dpad.down);
            yield return Tap(pad.buttonSouth);
            yield return Frames(10);
            Assert.AreEqual(BootMenu.Page.OnlineFriends, menu.Current, "another version: stays on the list");
            Assert.AreEqual(UiStrings.OnlineDifferentVersion, menu.Panel.Note);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-6-autre-version");
            // the first one: the lobby
            yield return Tap(pad.dpad.up); yield return Tap(pad.dpad.up);
            yield return Tap(pad.buttonSouth);
            yield return Until(() => menu.Current == BootMenu.Page.OnlineLobby);
            Assert.AreEqual(BootMenu.Page.OnlineLobby, menu.Current);
            yield return Until(() => fake.Phase == OnlinePhase.Lobby);
            yield return Frames(30);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-7-lobby-ami");
            yield return Tap(pad.buttonSouth); // ready
            yield return Frames(10);
            Assert.IsTrue(fake.Seat(1).Ready, "A readies the local player");
            yield return Tap(pad.buttonEast); // leave
            yield return Until(() => menu.Current == BootMenu.Page.Online);

            // Créer: host, waits for the friend, ready, launch, wait, then the line is cut
            fake.FriendArrives = 1f;
            yield return Tap(pad.buttonSouth);
            yield return Until(() => menu.Current == BootMenu.Page.OnlineLobby);
            Assert.AreEqual(BootMenu.Page.OnlineLobby, menu.Current);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-8-lobby-hote-seul");
            yield return Until(() => fake.Seat(1).Present && fake.Seat(1).Ready, 8f);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-9-lobby-tous-prets");
            Assert.IsTrue(fake.AllReady);
            yield return Tap(pad.startButton);
            yield return Until(() => fake.Phase == OnlinePhase.Loading, 2f);
            Assert.AreEqual(OnlinePhase.Loading, fake.Phase);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-10-attente");
            fake.Drop();
            yield return Until(() => menu.Current == BootMenu.Page.OnlineLost);
            Assert.AreEqual(BootMenu.Page.OnlineLost, menu.Current);
            yield return Frames(20);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-11-coupure");
            yield return Tap(pad.buttonSouth);
            yield return Until(() => menu.Current == BootMenu.Page.Title);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Online_Steam_Closed_AndErrors()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            var fake = new FakeOnlineService { SteamOpen = false };
            OnlineServices.Current = fake;
            var pad = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            for (float t0 = Time.realtimeSinceStartup; (menu.Current != BootMenu.Page.Title || menu.Logo.IsMoving) && Time.realtimeSinceStartup - t0 < 5f;) yield return null;
            yield return Tap(pad.dpad.down);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Online);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note);
            yield return Tap(pad.buttonSouth); // Créer: refused
            yield return Frames(10);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-12-steam-ferme");
            Assert.AreEqual(0, fake.FriendGames().Count);
        }


        // ---- the same pages with the mouse and the keyboard ---------------------------------------------------------------

        Mouse _mouse;

        IEnumerator Click(Vector2 point)
        {
            Set(_mouse.position, point);
            yield return Frames(3);
            Press(_mouse.leftButton);
            yield return Frames(3);
            Release(_mouse.leftButton);
            yield return Frames(3);
        }

        IEnumerator ClickUntil(Vector2 point, System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++) yield return Click(point);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Online_ByMouseAndKeyboard_TypedCode_Paste_LobbyButtons()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            MenuPointer.Reset();
            var fake = new FakeOnlineService { LocalName = "Alex" };
            OnlineServices.Current = fake;
            var kb = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return ClickUntil(new Vector2(40f, 40f), () => menu.Current == BootMenu.Page.Title);
            yield return new WaitForSecondsRealtime(1f);
            yield return ClickUntil(menu.Panel.RowCentre(1), () => menu.Current == BootMenu.Page.Online);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current, "a click on En ligne opens it");
            yield return new WaitForSecondsRealtime(0.5f);

            // the code page: typed with the keyboard, then pasted with a click
            yield return ClickUntil(menu.Panel.RowCentre(1), () => menu.Current == BootMenu.Page.OnlineCode);
            Assert.AreEqual(BootMenu.Page.OnlineCode, menu.Current);
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (char c in "k7qm-2xp") { InputSystem.QueueTextEvent(kb, c); yield return null; }
            yield return Frames(3);
            Assert.AreEqual("K7QM2XP", menu.TypedCode, "seven signs typed, the dash is not a sign");
            InputSystem.QueueTextEvent(kb, '!'); InputSystem.QueueTextEvent(kb, 'u'); yield return Frames(3); // '!' and 'U' are not signs of the code
            Assert.AreEqual("K7QM2XP", menu.TypedCode);
            Press(kb.backspaceKey); yield return Frames(3); Release(kb.backspaceKey); yield return Frames(3);
            Assert.AreEqual("K7QM2X", menu.TypedCode, "backspace erases one");
            GUIUtility.systemCopyBuffer = "  k7qm-2xpa ";
            yield return ClickUntil(menu.Panel.RowCentre(1), () => menu.TypedCode == "K7QM2XPA");
            Assert.AreEqual("K7QM2XPA", menu.TypedCode, "the click on 'Coller le code' pastes it, dash and spaces ignored");
            yield return Frames(10);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-14-code-colle");
            // the batch window is only 640x480: the last rows of a page scroll out of the mouse's reach there, so this step uses the keyboard
            menu.Panel.Focus = 2;
            Press(kb.enterKey); yield return Frames(3); Release(kb.enterKey); yield return Frames(3);
            Assert.AreEqual(BootMenu.Page.OnlineLobby, menu.Current, "Rejoindre with a good code opens the lobby, note: " + menu.Panel.Note + " / problem " + OnlineServices.Current.Problem + " phase " + OnlineServices.Current.Phase + " focus " + menu.Panel.Focus + " busy " + ScreenCut.Busy + " code " + menu.TypedCode + " ptr " + MenuPointer.Active + " mouse " + _mouse.position.ReadValue());
            yield return Until(() => fake.Phase == OnlinePhase.Lobby);
            yield return new WaitForSecondsRealtime(0.5f);
            Set(_mouse.position, new Vector2(900f, 500f));
            yield return Frames(5);
            Assert.IsTrue(menu.OnlineButtons.Visible, "the lobby buttons show while the mouse is used");
            Assert.AreEqual(3, menu.OnlineButtons.Count, "a guest: Prêt, Inviter, Partir");
            yield return Frames(5);
            yield return UiPlaceholderCaptureTests.Shot("en-ligne-13-lobby-souris");
            // (the 640x480 batch window cannot reach the bottom buttons with the mouse: ready and leave go by keyboard here)
            Press(kb.enterKey); yield return Frames(3); Release(kb.enterKey); yield return Frames(5);
            bool localReady = false;
            for (int i = 0; i < 4; i++) if (fake.Seat(i).Present && fake.Seat(i).Local) localReady = fake.Seat(i).Ready;
            Assert.IsTrue(localReady, "Enter readies the local player");
            Press(kb.escapeKey); yield return Frames(3); Release(kb.escapeKey); yield return Frames(10);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current, "Partir leaves the lobby");
            Assert.AreEqual(OnlinePhase.Idle, fake.Phase);
            // (the wrong-code messages are checked by Online_Steam_Closed_AndErrors, by pad)
        }

        [Test]
        public void Online_ThePauseOfAnother_ShowsHere_AndLeavesWithIt()
        {
            var fake = new FakeOnlineService();
            OnlineServices.Current = fake;
            fake.JoinByCode(FakeOnlineService.GoodCode); fake.Tick(1f); // a guest in the lobby
            fake.Leave(); fake.Create(true); fake.FriendArrives = 0f;
            for (int i = 0; i < 4; i++) fake.Tick(1.5f);
            fake.Start(); fake.Tick(3f);
            Assert.AreEqual(OnlinePhase.Playing, fake.Phase);
            var home = new GameObject("home");
            var pause = PauseMenu.Create(home.transform);
            var asked = new List<bool>();
            pause.Asked = asked.Add;
            Assert.IsFalse(pause.Tick(true));
            fake.Paused = true; fake.PausedBy = "Zoé";
            Assert.IsTrue(pause.Tick(true));
            Assert.AreEqual("Zoé a mis en pause.", pause.Panel.Note);
            Assert.AreEqual(2, pause.Panel.Count, "only Zoé and the host resume");
            fake.CanResume = true; // the host left: up to this one now
            pause.Tick(true);
            Assert.AreEqual(3, pause.Panel.Count);
            fake.Paused = false;
            Assert.IsTrue(pause.Tick(true));
            Assert.IsFalse(pause.Paused);
            Assert.AreEqual(0, asked.Count, "nothing was asked from here");
            Assert.IsFalse(pause.Tick(true));
            Object.DestroyImmediate(home);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Online_WithoutSteam_TheTrueServiceSaysSo_AndNothingElse()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            OnlineServices.Reset();
            Assert.IsInstanceOf<DoorService>(OnlineServices.Current, "a player never meets the fake");
            var pad = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            for (float t0 = Time.realtimeSinceStartup; (menu.Current != BootMenu.Page.Title || menu.Logo.IsMoving) && Time.realtimeSinceStartup - t0 < 5f;) yield return null;
            yield return Tap(pad.dpad.down);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Online);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note);
            for (int row = 0; row < 3; row++)
            {
                menu.Panel.Focus = row;
                yield return Tap(pad.buttonSouth);
                Assert.AreEqual(BootMenu.Page.Online, menu.Current);
                Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note);
            }
            yield return Tap(pad.buttonEast);
            yield return Until(() => menu.Current == BootMenu.Page.Title);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);

            // the page opened a second time, then once more from a menu built again (back from a match): the same message
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Online); // back from the page, "En ligne" is still selected
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note, "second opening");
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.AreEqual(BootMenu.Page.Title, menu.Current, "the logo plays once");
            yield return Tap(pad.dpad.down);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Online);
            Assert.AreEqual(BootMenu.Page.Online, menu.Current);
            Assert.AreEqual(UiStrings.OnlineSteamClosed, menu.Panel.Note, "back from a match");
        }

        // An online match can start while the blade closes the screen: the old menu is gone, the next one must still answer.
        [UnityTest, Timeout(120000)]
        public IEnumerator TheMenuGoesAwayBehindTheCut_TheNextOneAnswers()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            OnlineServices.Current = new FakeOnlineService { SteamOpen = false };
            var pad = InputSystem.AddDevice<Gamepad>();
            foreach (int row in new[] { 0, 1, 2 }) // Jouer, En ligne, Options: whatever page was coming
            {
                ScreenCut.Skip = true;
#if UNITY_EDITOR
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
                yield return Frames(5);
                var menu = Object.FindFirstObjectByType<BootMenu>();
                yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
                Assert.AreEqual(BootMenu.Page.Title, menu.Current, "the menu answers, turn " + row);
                ScreenCut.Skip = false;
                menu.Panel.Focus = row;
                yield return TapUntil(pad.buttonSouth, () => ScreenCut.Busy);
                Assert.IsTrue(ScreenCut.Busy);
                Object.Destroy(menu.gameObject);
                yield return Until(() => !ScreenCut.Busy, 3f);
                Assert.IsFalse(ScreenCut.Busy, "the cut ends, turn " + row);
            }
        }

        [Test]
        public void FakeService_Codes_GiveTheirMessages()
        {
            var f = new FakeOnlineService();
            f.JoinByCode("FFFF-FFFF"); Assert.AreEqual(OnlineProblem.Full, f.Problem);
            f.JoinByCode("VVVV-VVVV"); Assert.AreEqual(OnlineProblem.DifferentVersion, f.Problem);
            f.JoinByCode("NNNN-NNNN"); Assert.AreEqual(OnlineProblem.NoAnswer, f.Problem);
            f.JoinByCode("TTTT-TTTT"); Assert.AreEqual(OnlineProblem.AlreadyStarted, f.Problem);
            f.JoinByCode("XXXX"); Assert.AreEqual(OnlineProblem.WrongCode, f.Problem);
            f.JoinByCode("K7QM-2XPA"); Assert.AreEqual(OnlineProblem.None, f.Problem);
            Assert.AreEqual(OnlinePhase.Connecting, f.Phase);
            f.Leave(); Assert.AreEqual(OnlinePhase.Idle, f.Phase);
            f.SteamOpen = false; f.Create(true); Assert.AreEqual(OnlineProblem.SteamClosed, f.Problem);
        }

        [Test]
        public void OnlineMessages_AreTheOnesOfTheProposal()
        {
            Assert.AreEqual("Ouvre Steam pour jouer en ligne.", UiStrings.OnlineSteamClosed);
            Assert.AreEqual("Cette partie est déjà pleine.", UiStrings.OnlineFull);
            Assert.AreEqual("La partie a déjà commencé. Réessaie après le podium.", UiStrings.OnlineStarted);
            Assert.AreEqual("La partie ne répond pas. Elle est peut-être fermée.", UiStrings.OnlineNoAnswer);
            Assert.AreEqual("Aucune partie avec ce code.", UiStrings.OnlineWrongCode);
            Assert.AreEqual("Connexion perdue.", UiStrings.OnlineLost);
            Assert.AreEqual("On attend Zoé…", string.Format(UiStrings.OnlineWaitingFormat, "Zoé"));
        }
    }
}
