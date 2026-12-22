using System.Collections;
using CanapRena.Core;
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
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>Title -> lobby -> settings -> match -> pause -> podium -> title, with two simulated gamepads only.</summary>
    public class MenuFlowTests : InputTestFixture
    {
        const string BootPath = "Assets/_Project/Scenes/Boot.unity";

        Gamepad _first, _second;

        // a failure half way must not leave the menu players to the next tests
        public override void TearDown()
        {
            Time.timeScale = 1f;
            ScreenCut.Skip = false;
            MenuSession.Clear();
            base.TearDown();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ScreenCut_RunsTheChangeOnceWhileCovered()
        {
            ScreenCut.Skip = false;
            int runs = 0;
            ScreenCut.Run(() => runs++);
            Assert.IsTrue(ScreenCut.Busy, "the cut is under way");
            float limit = Time.realtimeSinceStartup + 3f;
            while (ScreenCut.Busy && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsFalse(ScreenCut.Busy, "the cut ends");
            Assert.AreEqual(1, runs);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Font_CoversTheCardCharacters()
        {
            Assert.IsTrue(UiStyle.UsesCustomFont, "Alegreya Sans must cover accents, Œ, « », × (else the old font is used)");
            var cam = new GameObject("FontCam", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().backgroundColor = UiStyle.Night;
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            var go = new GameObject("FontSample", typeof(Canvas));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            string[] lines = { "Œil du cyclone — « Éclair » ×2,5", "àâäéèêëîïôöùûüç ÀÉÈÊ ’ … 0123456789 %" };
            for (int i = 0; i < lines.Length; i++)
            {
                var t = new GameObject("T" + i, typeof(RectTransform), typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
                t.transform.SetParent(go.transform, false);
                t.font = i == 0 ? UiStyle.TitleFont : UiStyle.BodyFont;
                t.fontStyle = i == 0 ? UiStyle.TitleStyle : UiStyle.BodyStyle;
                t.fontSize = 64;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.rectTransform.anchoredPosition = new Vector2(0f, 120f - i * 140f);
                t.rectTransform.sizeDelta = new Vector2(1800f, 120f);
                t.text = lines[i];
            }
            yield return Frames(3);
            yield return UiPlaceholderCaptureTests.Shot("police");
            Object.Destroy(go);
            Object.Destroy(cam);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Hints_FollowTheDevice()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            var ps = InputSystem.AddDevice<UnityEngine.InputSystem.DualShock.DualShockGamepad>();
            var kb = InputSystem.AddDevice<Keyboard>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.IsNotNull(menu);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tap(ps.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            yield return new WaitForSecondsRealtime(1f);
            yield return UiPlaceholderCaptureTests.Shot("touches-ps");
            yield return Tap(kb.downArrowKey);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return UiPlaceholderCaptureTests.Shot("touches-clavier");
            yield return Tap(ps.buttonSouth); // Options
            yield return new WaitForSecondsRealtime(1f);
            yield return UiPlaceholderCaptureTests.Shot("options-ps");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Title_PressDuringTheLogoClimb_IsNotLost_AndRowsComeAfterIt()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            var pad = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Tap(pad.buttonSouth);
            if (menu.Current != BootMenu.Page.Title) yield return TapUntil(pad.buttonSouth, () => menu.Current == BootMenu.Page.Title);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            Assert.IsTrue(menu.Logo.IsMoving, "the logo is climbing");
            yield return Tap(pad.buttonSouth); // during the climb: Play
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current, "a press during the climb is not blocked");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Lobby_FourPlayers_HeroesStandInTheirRings()
        {
            ScreenCut.Skip = true;
            BootMenu.ResetIntro();
            var pads = new Gamepad[4];
            for (int i = 0; i < 4; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return TapUntil(pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Title);
            // wait for the end of the climb itself (not a guessed time): the logo is in place, then the rows have slid in
            for (float t0 = Time.realtimeSinceStartup; (menu.Current != BootMenu.Page.Title || menu.Logo.IsMoving) && Time.realtimeSinceStartup - t0 < 5f;) yield return null;
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            Assert.IsFalse(menu.Logo.IsMoving, "the logo has arrived");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return UiPlaceholderCaptureTests.Shot("menu-titre-4");
            yield return TapUntil(pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Lobby);
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current);
            yield return new WaitForSecondsRealtime(0.5f);
            // the first hero to appear: the worst frame around the join (model and materials loaded, first draw of the camera)
            float firstWorst = 0f;
            Press(pads[0].buttonSouth);
            for (int f = 0; f < 12; f++) { yield return null; if (f == 0) Release(pads[0].buttonSouth); firstWorst = Mathf.Max(firstWorst, Time.unscaledDeltaTime); }
            Debug.Log($"LOBBY_FIRSTHERO worst frame {firstWorst * 1000f:F1} ms");
            for (int i = 1; i < 4; i++) yield return Tap(pads[i].buttonSouth);
            var stage = menu.Lobby.Decor.Stage;
            Assert.AreEqual(4, stage.HeroCount);
            Assert.IsTrue(stage.Rendering, "the camera of the heroes is on in the lobby");
            for (int i = 0; i < 4; i++) Assert.IsNotNull(stage.HeroOf(i), "a hero in seat " + i);
            Assert.IsNull(stage.HeroOf(0).GetComponentInChildren<Transform>().Find("EpeeLegere"), "no weapon");
            for (int i = 0; i < 4; i++)
            {
                var skin = stage.HeroOf(i).GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(skin.sharedMesh.subMeshCount + 1, skin.sharedMaterials.Length, "the outline comes on top of the body, not in its place");
                for (int m = 0; m < skin.sharedMesh.subMeshCount; m++) Assert.Less(((Vector4)(PlayerPalette.Get(i) - skin.sharedMaterials[m].GetColor("_TeamColor"))).magnitude, 0.01f, "tunic of seat " + i);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            yield return UiPlaceholderCaptureTests.Shot("menu-lobby-4");
            // frame time of the lobby with four heroes (CPU side of the batch run, indicative)
            float sum = 0f; int n = 0, worst = 0;
            float worstDt = 0f;
            for (int i = 0; i < 120; i++) { yield return null; float dt = Time.unscaledDeltaTime; sum += dt; n++; if (dt > worstDt) { worstDt = dt; worst = i; } }
            Debug.Log($"LOBBY_FRAMETIME 4 heroes: mean {sum / n * 1000f:F2} ms ({n / sum:F0} fps), worst {worstDt * 1000f:F1} ms at frame {worst}");
            // the ends of the sash hang once the heroes stand still
            for (int i = 0; i < 4; i++)
                foreach (var b in stage.HeroOf(i).GetComponentsInChildren<Transform>())
                    if (b.name.StartsWith("Bout")) Assert.Less(Vector3.Angle(b.up, Vector3.down), 60f, b.name + " hangs, seat " + i);
            // and one long frame followed by short ones does not throw them
            float swing = 0f;
            for (int hitch = 0; hitch < 3; hitch++)
            {
                System.Threading.Thread.Sleep(120);
                for (int f = 0; f < 40; f++)
                {
                    yield return null;
                    for (int i = 0; i < 4; i++)
                        foreach (var b in stage.HeroOf(i).GetComponentsInChildren<Transform>())
                            if (b.name.StartsWith("Bout")) swing = Mathf.Max(swing, Vector3.Angle(b.up, Vector3.down));
                }
            }
            Debug.Log($"LOBBY_SASH after long frames: at most {swing:F0} degrees from the vertical");
            Assert.Less(swing, 60f, "the sash is not thrown by a long frame");
            // even turned upside down it falls back: it cannot stay caught above the thigh
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            var cloth = stage.HeroOf(0).GetComponent<CanapRena.MapArt.HeroCloth>();
            foreach (var chain in (IEnumerable)cloth.GetType().GetField("_chains", any).GetValue(cloth))
            {
                T Of<T>(string field) => (T)chain.GetType().GetField(field, any).GetValue(chain);
                if (!Of<bool>("Strip")) continue;
                Vector3[] point = Of<Vector3[]>("Point"), before = Of<Vector3[]>("Before");
                for (int i = 1; i < point.Length; i++) point[i] = before[i] = point[0] + Vector3.up * (0.12f * i);
            }
            yield return new WaitForSecondsRealtime(1.5f);
            string fallen = "";
            foreach (var b in stage.HeroOf(0).GetComponentsInChildren<Transform>())
                if (b.name.StartsWith("Bout")) { fallen += $"{Vector3.Angle(b.up, Vector3.down):F0} "; }
            Debug.Log("LOBBY_FLIP degrees 1.5 s after being turned up: " + fallen);
            foreach (var b in stage.HeroOf(0).GetComponentsInChildren<Transform>())
                if (b.name.StartsWith("Bout")) Assert.Less(Vector3.Angle(b.up, Vector3.down), 60f, b.name + " falls back");
            // leaving removes the hero of that seat
            yield return Tap(pads[3].buttonEast);
            Assert.AreEqual(3, stage.HeroCount);
            // the menu hides the camera when the page changes
            yield return Tap(pads[1].buttonEast);
            yield return Tap(pads[2].buttonEast);
            Assert.AreEqual(1, stage.HeroCount);
            yield return UiPlaceholderCaptureTests.Shot("menu-lobby-1");
            yield return Tap(pads[0].buttonEast);
            yield return Tap(pads[0].buttonEast);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            Assert.IsFalse(stage.Rendering, "the camera of the heroes is off outside the lobby");
            var boot = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("EmptyFour"));
            yield return SceneManager.UnloadSceneAsync(boot);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Title_Match_Podium_Title_WithGamepads()
        {
            ScreenCut.Skip = true; // the cut itself has its own test; here pages change at once
            BootMenu.ResetIntro();
            _first = InputSystem.AddDevice<Gamepad>();
            _second = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.IsNotNull(menu, "the Boot scene must open the menu");
            Assert.AreEqual(BootMenu.Page.Intro, menu.Current, "the logo plays first");
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.IsTrue(menu.Logo.Cut01, "the blade has cut the logo");
            yield return UiPlaceholderCaptureTests.Shot("menu-intro");
            yield return Tap(_first.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return UiPlaceholderCaptureTests.Shot("menu-titre");

            // options (and the vibration page) and back
            yield return Tap(_first.dpad.down);
            yield return Tap(_first.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Options, menu.Current);
            yield return UiPlaceholderCaptureTests.Shot("menu-options");
            for (int i = 0; i < (GameOptions.HasMusic ? 6 : 5); i++) yield return Tap(_first.dpad.down);
            yield return Tap(_first.buttonSouth);
            Assert.AreEqual("Vibrations", menu.Panel.Title);
            yield return UiPlaceholderCaptureTests.Shot("menu-vibrations");
            yield return Tap(_first.buttonEast);
            Assert.AreEqual("Options", menu.Panel.Title);
            yield return Tap(_first.buttonEast);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);

            // lobby
            yield return Tap(_first.dpad.up);
            yield return Tap(_first.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Lobby, menu.Current);
            Assert.AreEqual(0, menu.Lobby.Decor.Stage.HeroCount, "nobody has joined: rings only");
            yield return Frames(3);
            yield return UiPlaceholderCaptureTests.Shot("menu-lobby-0");
            yield return Tap(_first.buttonSouth);
            yield return Tap(_second.buttonSouth);
            Assert.AreEqual(2, menu.Lobby.Decor.Stage.HeroCount, "a hero stands in the ring of each player who joined");
            yield return Frames(3);
            yield return UiPlaceholderCaptureTests.Shot("menu-lobby");
            yield return Tap(_first.startButton);
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current);
            Assert.AreEqual(2, menu.Panel.Decor.Stage.HeroCount, "the settings show the players, small");
            yield return Frames(3);
            yield return UiPlaceholderCaptureTests.Shot("menu-reglages");

            // events on, launch
            yield return Tap(_first.dpad.up);
            yield return Tap(_first.dpad.up);
            yield return Tap(_first.dpad.right);
            yield return Tap(_first.startButton);
            yield return Frames(10);
            Assert.AreEqual(MenuSession.MatchScene, SceneManager.GetActiveScene().name);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return WaitFor(() => host.Round != null && host.Round.Phase == RoundPhase.Active, 60f, "the match must start without a second lobby");

            // pause stops the game, resume restarts it
            yield return Tap(_second.startButton);
            Assert.AreEqual(0f, Time.timeScale, "paused");
            yield return UiPlaceholderCaptureTests.Shot("menu-pause");
            yield return Tap(_second.buttonEast);
            Assert.AreEqual(1f, Time.timeScale, "resumed");

            // play rounds to the end: the first player wins each one
            float limit = Time.realtimeSinceStartup + 300f;
            while (host.Round.Phase != RoundPhase.MatchEnd && Time.realtimeSinceStartup < limit)
            {
                Time.timeScale = 8f;
                if (host.Round.Phase == RoundPhase.Active) KillAllButFirst();
                yield return null;
            }
            Time.timeScale = 1f;
            Assert.AreEqual(RoundPhase.MatchEnd, host.Round.Phase, "the match must end");
            float wait = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < wait) yield return null;
            var end = Object.FindFirstObjectByType<MatchEndMenu>();
            Assert.IsNotNull(end, "podium choices");
            yield return UiPlaceholderCaptureTests.Shot("menu-podium");

            // change map -> settings, then back to lobby and title
            yield return Tap(_first.dpad.down);
            yield return Tap(_first.buttonSouth);
            yield return Frames(10);
            menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.IsNotNull(menu);
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current);
            yield return Tap(_first.buttonEast);
            yield return Tap(_first.buttonEast);
            yield return Tap(_second.buttonEast);
            yield return Tap(_first.buttonEast);
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);

            // a second match, left through the pause menu
            yield return Tap(_first.buttonSouth);
            yield return Tap(_first.buttonSouth);
            yield return Tap(_second.buttonSouth);
            yield return Tap(_first.startButton);
            yield return Tap(_first.startButton);
            yield return Frames(10);
            host = Object.FindFirstObjectByType<MatchHost>();
            yield return WaitFor(() => host.Round != null && host.Round.Phase == RoundPhase.Active, 60f, "second match");
            yield return Tap(_first.startButton);
            yield return Tap(_first.dpad.down);
            yield return Tap(_first.dpad.down);
            yield return Tap(_first.buttonSouth);
            yield return Frames(10);
            Assert.AreEqual(MenuSession.BootScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(BootMenu.Page.Title, Object.FindFirstObjectByType<BootMenu>().Current);

            var boot = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(boot);
            MenuSession.Clear();
        }

        static void KillAllButFirst()
        {
            foreach (var agent in Object.FindObjectsByType<PlayerAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var sim = agent.Simulation;
                if (sim == null || sim.Id == 0) continue;
                sim.ReceiveHit(new HitInfo { AttackerId = 0, SubjectId = sim.Id, Damage = 100000f });
            }
        }

        /// <summary>A press that the simulated input may lose at a cold start (known, see coordination/sessions/ui.md): tries again, up to 3 times, until the page is the expected one.</summary>
        IEnumerator TapUntil(ButtonControl button, System.Func<bool> done)
        {
            for (int attempt = 0; attempt < 3 && !done(); attempt++)
            {
                if (attempt > 0) Debug.Log("[MenuFlowTests] press lost, again (known simulated-input defect)");
                Press(button);
                yield return Frames(4); // held for a few frames: seen even when a brief press is lost
                Release(button);
                yield return Frames(4);
            }
        }

        IEnumerator Tap(ButtonControl button)
        {
            // held for 3 frames: a press of one frame is sometimes lost by the simulated input at a cold start (coordination/sessions/ui.md);
            // a brief press is covered on its own by BriefPressTests
            Press(button);
            yield return Frames(3);
            Release(button);
            yield return Frames(3);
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
