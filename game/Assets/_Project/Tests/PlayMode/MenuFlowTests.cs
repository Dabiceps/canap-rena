using System.Collections;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Match.Lobby;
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
            MenuSession.Clear();
            base.TearDown();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Title_Match_Podium_Title_WithGamepads()
        {
            _first = InputSystem.AddDevice<Gamepad>();
            _second = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(BootPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return Frames(5);
            var menu = Object.FindFirstObjectByType<BootMenu>();
            Assert.IsNotNull(menu, "the Boot scene must open the menu");
            Assert.AreEqual(BootMenu.Page.Title, menu.Current);
            yield return UiPlaceholderCaptureTests.Shot("menu-titre");

            // options and back
            yield return Tap(_first.dpad.down);
            yield return Tap(_first.buttonSouth);
            Assert.AreEqual(BootMenu.Page.Options, menu.Current);
            yield return UiPlaceholderCaptureTests.Shot("menu-options");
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
