using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.Match;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// A whole round of four players on the lantern street, from the lobby to the end of the round, with virtual devices.
    /// With the RUE_CAPTURE environment variable set to a folder, writes the captures of docs/level/captures/rue there.
    /// </summary>
    public class RueMatchTests : InputTestFixture
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        static string CaptureFolder => Environment.GetEnvironmentVariable("RUE_CAPTURE");

        [UnityTest, Timeout(400000)]
        public IEnumerator FourPlayers_FromTheLobby_ToTheEndOfTheRound_BySuddenDeath()
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            var pads = new[] { InputSystem.AddDevice<Gamepad>(), InputSystem.AddDevice<Gamepad>(), InputSystem.AddDevice<Gamepad>() };
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            foreach (var p in pads) { Press(p.buttonSouth); yield return null; Release(p.buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);

            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Active, 40f);
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
            var world = GameplayWorldHost.Instance.World;
            Assert.AreEqual(4, world.Players.Count);
            Assert.AreEqual(4, world.Players.Select(p => Vector3Int.FloorToInt(p.Position)).Distinct().Count(), "four different spawns");

            // the first pad walks: the devices do drive the players here
            var before = world.Players[1].Position;
            Set(pads[0].leftStick, new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.5f);
            Set(pads[0].leftStick, Vector2.zero);
            yield return null;
            Assert.Greater(Vector3.Distance(before, world.Players[1].Position), 0.2f, "the pad moves its player");

            // then everybody waits for the sudden death: the streets have to finish the round alone
            float old = Time.timeScale;
            Time.timeScale = 8f;
            yield return Until(() => host.Round.Phase == RoundPhase.SuddenDeath, 60f);
            Assert.AreEqual(RoundPhase.SuddenDeath, host.Round.Phase);
            int alive = world.Players.Count(p => p.State == PlayerLifeState.Alive);
            Assert.AreEqual(4, alive, "nobody falls before the sudden death");
            yield return Until(() => host.Round.Phase != RoundPhase.SuddenDeath, 60f);
            Time.timeScale = old;
            Assert.AreEqual(RoundPhase.RoundEnd, host.Round.Phase, "the round ends");
            Assert.Greater(host.Round.RingsCollapsed, 0);
            yield return Until(() => host.Round.Phase == RoundPhase.Draft, 20f);
            Assert.AreEqual(RoundPhase.Draft, host.Round.Phase);
            yield return Unload();
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < limit && !done()) yield return null;
        }

        static IEnumerator Unload()
        {
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }
    }
}
