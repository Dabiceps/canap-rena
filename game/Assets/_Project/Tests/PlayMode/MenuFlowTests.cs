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
            for (int i = 0; i < 5; i++) yield return Tap(_first.dpad.down);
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
            yield return Tap(_first.buttonSouth);
            yield return Tap(_second.buttonSouth);
            yield return UiPlaceholderCaptureTests.Shot("menu-lobby");
            yield return Tap(_first.startButton);
            Assert.AreEqual(BootMenu.Page.Setup, menu.Current);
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

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
            yield return null;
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
