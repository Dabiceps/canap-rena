using CanapRena.Core.Augmentations;
using System.Collections;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Match;
using CanapRena.Match.Lobby;
using CanapRena.UI;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The menus with a mouse: a simulated mouse walks every screen up to a match, takes cards and comes back to the title; a still
    /// mouse never steals a pad's selection; the mouse of one player never picks for another; the click targets follow every window size.
    /// </summary>
    public class MenuMouseTests : InputTestFixture
    {
        const string BootPath = "Assets/_Project/Scenes/Boot.unity";

        Mouse _mouse;
        float _volume, _music;
        bool _shake;

        public override void Setup()
        {
            base.Setup();
            _volume = GameOptions.Volume;
            _music = GameOptions.MusicVolume;
            _shake = GameOptions.CameraShake;
            MenuPointer.Reset();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            ScreenCut.Skip = false;
            GameOptions.Volume = _volume;
            GameOptions.MusicVolume = _music;
            GameOptions.CameraShake = _shake;
            GameOptions.Save();
            MenuSession.Clear();
            MenuPointer.Reset();
            base.TearDown();
        }

        IEnumerator LoadBoot()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
        }

        static IEnumerator Leave()
        {
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyMouse" + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(active);
        }

        // ---- the walk -------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Mouse_WalksTitleOptionsLobbyAndSetup_AndLaunchesAMatch()
        {
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return LoadBoot();
            var menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.IsNotNull(menu);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(BootMenu.Page.Intro, menu.Current);

            // the intro: a click anywhere (the mouse that has not moved yet does not count as "used", a click does)
            yield return ClickUntil(new Vector2(40f, 40f), () => menu.Current == BootMenu.Page.Title);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current, "a click leaves the intro");
            yield return new WaitForSecondsRealtime(1f);

            // hover moves the one selection, the hint speaks of the mouse
            yield return MoveTo(menu.Panel.RowCentre(2));
            Assert.AreEqual(2, menu.Panel.Focus, "hovering Options selects it");
            StringAssert.Contains("Clic", menu.Panel.HintText);
            Assert.IsTrue(MenuPointer.Active);
            yield return Shot("souris-titre");

            // options: a click opens, a slider is dragged, a toggle is clicked, the right button goes back
            yield return ClickUntil(menu.Panel.RowCentre(2), () => menu.Current == BootMenu.Page.Options);
            Assert.AreEqual(BootMenu.Page.Options, menu.Current);
            yield return Frames(10);
            yield return new WaitForSecondsRealtime(0.4f); // a screen ignores the mouse for its first quarter second
            yield return Shot("souris-options");
            yield return MoveTo(menu.Panel.TrackPoint(0, 0.3f));
            Press(_mouse.leftButton); yield return Frames(3);
            Assert.AreEqual(0.3f, GameOptions.Volume, 0.051f, "pressing on the track sets the volume there");
            Set(_mouse.position, menu.Panel.TrackPoint(0, 0.8f)); yield return Frames(3);
            Assert.AreEqual(0.8f, GameOptions.Volume, 0.051f, "dragging follows the pointer");
            Set(_mouse.position, menu.Panel.TrackPoint(0, 0.8f) + new Vector2(0f, 300f)); yield return Frames(3);
            Assert.AreEqual(0.8f, GameOptions.Volume, 0.051f, "the drag goes on when the pointer leaves the row");
            Release(_mouse.leftButton); yield return Frames(3);
            bool shake = GameOptions.CameraShake;
            int shakeRow = GameOptions.HasMusic ? 2 : 1;
            yield return ClickUntil(menu.Panel.RowCentre(shakeRow), () => GameOptions.CameraShake != shake);
            Assert.AreEqual(!shake, GameOptions.CameraShake, "a click on a toggle flips it");
            yield return ClickUntil(menu.Panel.RowCentre(shakeRow), () => GameOptions.CameraShake == shake);
            Assert.AreEqual(shake, GameOptions.CameraShake);
            yield return RightClickUntil(() => menu.Current == BootMenu.Page.Title);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current, "the right button goes back");

            // lobby: join with a click on a seat, change colour with the arrows, "Continuer"
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClickUntil(menu.Panel.RowCentre(0), () => menu.Current == BootMenu.Page.Lobby);
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.IsTrue(menu.LobbyButtons.Visible, "the lobby buttons show while the mouse is used");
            yield return MoveTo(menu.Lobby.SeatCentre(2));
            yield return Shot("souris-lobby-0");
            yield return ClickUntil(menu.Lobby.SeatCentre(2), () => menu.Lobby.Decor.Stage.HeroCount == 1);
            Assert.AreEqual(1, menu.Lobby.Decor.Stage.HeroCount, "a click on a free seat joins with the keyboard");
            string before = PlayerPalette.Name(0);
            yield return ClickUntil(menu.Lobby.ArrowCentre(0, 1), () => PlayerPalette.Name(0) != before);
            Assert.AreNotEqual(before, PlayerPalette.Name(0), "the right arrow changes the colour");
            yield return ClickUntil(menu.Lobby.ArrowCentre(0, -1), () => PlayerPalette.Name(0) == before);
            Assert.AreEqual(before, PlayerPalette.Name(0), "the left arrow brings it back");
            yield return Frames(3);
            yield return Shot("souris-lobby-1");
            yield return ClickUntil(menu.LobbyButtons.RowCentre(0), () => menu.Current == BootMenu.Page.Setup);
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current, "Continuer goes to the settings");

            // settings: arrows step both ways, the right button goes back to the lobby and the player is still there
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClickUntil(menu.Panel.ValuePoint(1, 1), () => menu.Panel.ValueOf(1) == "1");
            Assert.AreEqual("1", menu.Panel.ValueOf(1), "a click steps the bots up");
            yield return ClickUntil(menu.Panel.ValuePoint(1, 1), () => menu.Panel.ValueOf(1) == "2");
            Assert.AreEqual("2", menu.Panel.ValueOf(1));
            yield return ClickUntil(menu.Panel.ValuePoint(1, -1), () => menu.Panel.ValueOf(1) == "1");
            Assert.AreEqual("1", menu.Panel.ValueOf(1), "the left arrow steps down");
            yield return Shot("souris-reglages");
            yield return RightClickUntil(() => menu.Current == BootMenu.Page.Lobby);
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current);
            Assert.AreEqual(1, menu.Lobby.Decor.Stage.HeroCount);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return ClickUntil(menu.LobbyButtons.RowCentre(0), () => menu.Current == BootMenu.Page.Setup);
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClickUntil(menu.Panel.RowCentre(4), () => SceneManager.GetActiveScene().name == MenuSession.MatchScene); // Lancer
            yield return Frames(10);
            Assert.AreEqual(MenuSession.MatchScene, SceneManager.GetActiveScene().name, "Lancer starts the match");
            yield return Leave();
        }

        // ---- the choices of a match, and the way back ---------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Mouse_DraftsFightsPausesAndLeaves_ToTheTitle()
        {
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            ScreenCut.Skip = true;
            // the match as the menus leave it: the keyboard player and one bot (the walk through the menus has its own test)
            MenuSession.Roster = new LobbyRoster();
            MenuSession.Roster.TryJoin(LobbyRoster.KeyboardDevice, out int seat);
            MenuSession.Labels = new string[LobbyRoster.MaxPlayers];
            MenuSession.Labels[seat] = UiStrings.KeyboardLabel;
            MatchSettings.BotCount = 1;
            PlayerPalette.Apply(MenuSession.Roster.ColorsOfSlots());
            SceneManager.LoadScene(MenuSession.MatchScene);
            yield return Frames(10);

            // the draft: hover lights a card, a click takes it; a held click never becomes a strike
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return WaitFor(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 90f, "the draft opens");
            var hud = Object.FindFirstObjectByType<MatchHud>();
            hud.DismissLaw(); // the cards answer only once the announcement is gone
            var source = Object.FindFirstObjectByType<PlayerInputSource>();
            Assert.IsNotNull(source, "the keyboard player has a source");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return MoveTo(hud.DraftCardCentre(0, 1)); // the mouse hovers the second offer: it is lit, the keys say "Clic"
            yield return Shot("souris-tirage");
            bool shotQuestion = false;
            float limit = Time.realtimeSinceStartup + 120f;
            while (host.Round.Phase == RoundPhase.Draft && Time.realtimeSinceStartup < limit)
            {
                var draft = host.Round.GetDraft(0);
                if (draft == null || draft.Finished) { yield return null; continue; }
                if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot)
                {
                    if (!shotQuestion) { shotQuestion = true; yield return MoveTo(hud.DraftPortCentre(0, Carrier.Dash)); yield return Shot("souris-surquoi"); }
                    foreach (var carrier in new[] { Carrier.Strike, Carrier.Dash, Carrier.Parry, Carrier.Spell1, Carrier.Spell2, Carrier.Spell3 })
                    {
                        if (draft.Step != DraftStep.Carrier && draft.Step != DraftStep.SpellSlot) break;
                        if (!hud.DraftVisible(0)) break;
                        yield return Click(hud.DraftPortCentre(0, carrier));
                    }
                }
                else if (!draft.HasChosen)
                {
                    yield return MoveTo(hud.DraftCardCentre(0, 0));
                    // the click is held: the fight must see neither the press nor the hold
                    Press(_mouse.leftButton);
                    yield return Frames(3);
                    var held = source.ReadCommand();
                    Assert.IsFalse(held.Strike, "a click on a card is not a strike");
                    Assert.IsFalse(held.StrikeHeld, "a held click on a card is not a held strike");
                    Release(_mouse.leftButton);
                    yield return Frames(3);
                }
                else yield return null;
            }
            Assert.AreNotEqual(RoundPhase.Draft, host.Round.Phase, "the mouse alone completes the draft");
            yield return WaitFor(() => host.Round.Phase == RoundPhase.Active, 60f, "the fight starts after the draft");
            yield return new WaitForSecondsRealtime(0.5f);

            // in the fight the mouse strikes as before, and a press taken by a menu is not carried over
            Press(_mouse.leftButton);
            yield return null; // read before the next fixed step takes the press
            var fight = source.ReadCommand();
            Assert.IsTrue(fight.Strike, "in the fight a click strikes");
            Assert.IsTrue(fight.StrikeHeld, "and a held click is a held strike");
            Release(_mouse.leftButton); yield return Frames(3);

            // pause: Esc opens it, the mouse drives it, the right button resumes, "Quitter" leaves
            var kb = Keyboard.current;
            yield return Tap(kb.escapeKey);
            Assert.AreEqual(0f, Time.timeScale, "paused");
            yield return MoveTo(new Vector2(30f, 30f)); // somewhere off the rows
            var pause = Object.FindFirstObjectByType<PauseMenu>();
            yield return MoveTo(pause.Panel.RowCentre(1));
            Assert.AreEqual(1, pause.Panel.Focus);
            yield return Shot("souris-pause");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return RightClick();
            Assert.AreEqual(1f, Time.timeScale, "the right button resumes");
            yield return Frames(3);
            var afterPause = source.ReadCommand();
            Assert.IsFalse(afterPause.Strike, "the click that closed the pause did not strike");
            Assert.IsFalse(afterPause.Spell, "nor cast");
            yield return Tap(kb.escapeKey);
            yield return MoveTo(pause.Panel.RowCentre(2));
            yield return new WaitForSecondsRealtime(0.4f); // the pause ignores clicks for its first quarter second
            yield return ClickUntil(pause.Panel.RowCentre(2), () => SceneManager.GetActiveScene().name == MenuSession.BootScene);
            yield return Frames(10);
            Assert.AreEqual(MenuSession.BootScene, SceneManager.GetActiveScene().name, "Quitter goes back to the menu");
            var back = Object.FindFirstObjectByType<BootMenu>().Current;
            Assert.IsTrue(back == BootMenu.Page.Intro || back == BootMenu.Page.Title, "back on the title screen, not further in: " + back);
            yield return Leave();
        }

        // ---- a pad, and a mouse that does not move ----------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator Pad_WithAParkedMouse_KeepsTheSelection_AndTheMouseTakesOverOnlyWhenItMoves()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return LoadBoot();
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0, menu.Panel.Focus);

            // the mouse is used, then parked on the first row
            yield return MoveTo(menu.Panel.RowCentre(1));
            Assert.AreEqual(1, menu.Panel.Focus);
            Assert.IsTrue(MenuPointer.Active);
            yield return MoveTo(menu.Panel.RowCentre(0));
            Assert.AreEqual(0, menu.Panel.Focus);
            // the pad takes the menu back: the selection goes down, the cursor hides, the keys are the pad's
            yield return Tap(pad.dpad.down);
            Assert.AreEqual(1, menu.Panel.Focus);
            Assert.IsFalse(MenuPointer.Active, "a pad press takes the menu back from the mouse");
            Assert.IsFalse(Cursor.visible, "the cursor hides");
            StringAssert.DoesNotContain("Clic", menu.Panel.HintText);
            // a mouse that does not move never steals the selection, however long it stays on a row
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1, menu.Panel.Focus, "a still mouse keeps its hands off");
            Assert.IsFalse(MenuPointer.Active);
            yield return Tap(pad.dpad.down);
            Assert.AreEqual(2, menu.Panel.Focus, "the pad still drives");
            // a bump of the desk (a few pixels) is not a decision either
            Set(_mouse.position, menu.Panel.RowCentre(0) + new Vector2(2f, 1f)); yield return Frames(3);
            Set(_mouse.position, menu.Panel.RowCentre(0) + new Vector2(0f, 2f)); yield return Frames(3);
            Assert.AreEqual(2, menu.Panel.Focus, "a tremble of the mouse does not take the selection");
            // a real move does
            yield return MoveTo(menu.Panel.RowCentre(0) + new Vector2(60f, 0f));
            Assert.AreEqual(0, menu.Panel.Focus, "a mouse that moves takes the selection");
            StringAssert.Contains("Clic", menu.Panel.HintText);
            Assert.IsTrue(Cursor.visible);
            // and a hover does not click: the pad confirms what the mouse had selected
            yield return Tap(pad.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current);
            yield return Leave();
        }

        // ---- two players on the couch -----------------------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Mouse_ActsOnlyForTheKeyboardPlayer_NeverForAPadPlayer()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return LoadBoot();
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            yield return new WaitForSecondsRealtime(1f);
            yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Lobby);
            yield return Tap(pad.buttonSouth); // the pad joins first: seat 1
            Assert.AreEqual(1, menu.Lobby.Decor.Stage.HeroCount);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClickUntil(menu.Lobby.SeatCentre(3), () => menu.Lobby.Decor.Stage.HeroCount == 2); // the mouse (keyboard player) joins: seat 2
            Assert.AreEqual(2, menu.Lobby.Decor.Stage.HeroCount);
            string padColour = PlayerPalette.Name(0);
            yield return Click(menu.Lobby.ArrowCentre(0, 1)); // the arrow of the PAD player's seat: not the mouse's to use
            Assert.AreEqual(padColour, PlayerPalette.Name(0), "the mouse never changes the colour of a pad player");
            yield return Click(menu.LobbyButtons.RowCentre(0));
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Click(menu.Panel.RowCentre(4));
            yield return Frames(10);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return WaitFor(() => host.Round != null && host.Round.Phase == RoundPhase.Draft, 90f, "the draft opens");
            var hud = Object.FindFirstObjectByType<MatchHud>();
            hud.DismissLaw(); // the cards answer only once the announcement is gone
            yield return new WaitForSecondsRealtime(0.6f);
            var padDraft = host.Round.GetDraft(0);
            var mouseDraft = host.Round.GetDraft(1);
            Assert.IsFalse(padDraft.HasChosen);
            Assert.IsFalse(mouseDraft.HasChosen);
            var padStep = padDraft.Step;
            // a click on a card of the pad player's quarter does nothing for him
            yield return Click(hud.DraftCardCentre(0, 0));
            yield return Frames(5);
            Assert.IsFalse(padDraft.HasChosen, "the mouse does not pick for the pad player");
            Assert.AreEqual(padStep, padDraft.Step);
            yield return Shot("souris-canape");
            // a click in the keyboard player's own quarter does
            var before = mouseDraft.Step;
            yield return Click(hud.DraftCardCentre(1, 0));
            yield return Frames(5);
            Assert.IsTrue(mouseDraft.HasChosen || mouseDraft.Step != before, "the mouse picks for the keyboard player");
            Assert.IsFalse(padDraft.HasChosen, "and still not for the pad");
            // the pad player picks with the pad as before
            yield return Tap(pad.buttonSouth);
            Assert.IsTrue(padDraft.HasChosen || padDraft.Step != padStep, "the pad still picks with its own button");
            var boot = SceneManager.GetActiveScene();
            yield return Leave();
        }

        // ---- every window size ------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator Targets_FollowEveryWindowSize_AndAShortWindowScrolls()
        {
            var cam = new GameObject("MouseCam", typeof(Camera)).GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            var root = new GameObject("MouseRoot");
            var panel = MenuPanel.Create(root.transform, "TestPanel");
            panel.PanelCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            panel.PanelCanvas.worldCamera = cam;
            panel.PanelCanvas.planeDistance = 1f;
            panel.RowTop = 214f;
            panel.RowStep = 94f;
            panel.RowHeight = 80f;
            panel.SetRows("Volume", "Secousse", "Rotation", "Flashs", "Plein écran", "Vibrations", "Retour");
            panel.SetValue(0, "50 %");
            panel.SetSlider(0, 0.5f);
            ScreenCut.Skip = true;
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(1024, 1024), new Vector2Int(800, 1200), new Vector2Int(640, 360), new Vector2Int(3440, 1440) })
            {
                var rt = new RenderTexture(size.x, size.y, 16);
                cam.targetTexture = rt;
                yield return Frames(3);
                panel.Show(true);
                yield return Frames(2);
                float range = panel.ScrollRange;
                for (int i = 0; i < panel.Count; i++)
                {
                    panel.Focus = i; // the focused row is always on screen
                    yield return Frames(2);
                    var centre = panel.RowCentre(i);
                    Assert.IsTrue(centre.y > 0f && centre.y < size.y, $"{size}: row {i} is on screen after it is selected ({centre})");
                    Assert.AreEqual(i, panel.RowAt(centre), $"{size}: the centre of row {i} is on row {i}");
                    Assert.AreEqual(i, panel.RowAt(centre + new Vector2(-20f, 0f)), $"{size}: the hilt side of row {i} is generous");
                }
                panel.Focus = 0;
                yield return Frames(2);
                // between two rows there is no dead strip: a point halfway belongs to one of them
                var a = panel.RowCentre(0); var b = panel.RowCentre(1);
                Assert.GreaterOrEqual(panel.RowAt((a + b) * 0.5f), 0, $"{size}: no gap between rows");
                // the slider track follows the window: its middle gives about half
                Assert.AreEqual(0.5f, panel.SliderFraction(0, panel.TrackPoint(0, 0.5f)), 0.02f, $"{size}: slider");
                Debug.Log($"[MouseTargets] {size.x}x{size.y}: scroll range {range:F0}");
                cam.targetTexture = null;
                rt.Release();
            }
            Object.Destroy(root);
            Object.Destroy(cam.gameObject);
        }

        /// <summary>
        /// A capture that leaves the screens as they were: the shared capture turns every overlay canvas into a camera canvas at one pixel per
        /// unit for good, which would carry the mouse targets off the small batch window. Put back, the walk goes on.
        /// </summary>
        static IEnumerator Shot(string name)
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("UI_CAPTURE"))) yield break;
            var saved = new System.Collections.Generic.List<(Canvas canvas, UnityEngine.UI.CanvasScaler scaler, UnityEngine.UI.CanvasScaler.ScaleMode mode, float factor)>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                    saved.Add((canvas, scaler, scaler != null ? scaler.uiScaleMode : default, scaler != null ? scaler.scaleFactor : 1f));
                }
            yield return UiPlaceholderCaptureTests.Shot(name);
            foreach (var s in saved)
            {
                if (s.canvas == null) continue;
                s.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                if (s.scaler != null) { s.scaler.uiScaleMode = s.mode; s.scaler.scaleFactor = s.factor; }
            }
            foreach (var text in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) text.SetAllDirty();
            yield return null;
        }

        // ---- helpers ---------------------------------------------------------------------------------------------------

        IEnumerator MoveTo(Vector2 point)
        {
            Set(_mouse.position, point);
            yield return Frames(3);
        }

        IEnumerator Click(Vector2 point)
        {
            Set(_mouse.position, point);
            yield return Frames(3);
            Press(_mouse.leftButton);
            yield return Frames(3);
            Release(_mouse.leftButton);
            yield return Frames(3);
        }

        /// <summary>A press that the simulated input may lose at a cold start (known, coordination/sessions/ui.md): tries again, up to 3 times.</summary>
        IEnumerator ClickUntil(Vector2 point, System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++) yield return Click(point);
        }

        IEnumerator RightClickUntil(System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++) yield return RightClick();
        }

        IEnumerator RightClick()
        {
            Press(_mouse.rightButton);
            yield return Frames(3);
            Release(_mouse.rightButton);
            yield return Frames(3);
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return Frames(3);
            Release(button);
            yield return Frames(3);
        }

        IEnumerator TapUntil(ButtonControl button, System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++)
            {
                Press(button);
                yield return Frames(4);
                Release(button);
                yield return Frames(4);
            }
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float seconds, string message)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsTrue(condition(), message);
        }
    }
}
