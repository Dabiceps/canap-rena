using System.Collections;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.Match;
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
    /// Loads the dev scene with the lobby active and plays the join/start flow with virtual devices.
    /// Any logged error or exception fails the test (Unity test runner default).
    /// </summary>
    public class LobbySceneSmokeTests : InputTestFixture
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";

        IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator Scene_LoadsWithLobby_NoExceptions()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return Load();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<MatchHost>(), "MatchHost missing from the scene");
            Assert.AreEqual(0, CountRegisteredPlayers(), "no player may be registered while the lobby is open");
            yield return Unload();
        }

        [UnityTest]
        public IEnumerator Lobby_KeyboardAndPadJoin_EnterStartsMatchWithTwoPlayers()
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return Load();
            for (int i = 0; i < 5; i++) yield return null;

            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            Press(pad.buttonSouth); yield return null; Release(pad.buttonSouth); yield return null;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(0, CountRegisteredPlayers(), "joining must not start the match");

            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            for (int i = 0; i < 120; i++) yield return null;
            // The launch depends on real time, not on frames (a fast batch run renders hundreds of frames a second): wait for the players, then go on.
            for (float limit = Time.realtimeSinceStartup + 15f; CountRegisteredPlayers() < 2 && Time.realtimeSinceStartup < limit;) yield return null;
            Assert.AreEqual(2, CountRegisteredPlayers(), "two joined players must be in the match");

            // Let the countdown and a few ticks run: no exception.
            float t = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < t) yield return null;
            yield return Unload();
        }

        [UnityTest]
        public IEnumerator Islot_ExplosionOnACover_DeactivatesIt_AndAPillarIsActive()
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return Load();
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            Press(pad.buttonSouth); yield return null; Release(pad.buttonSouth); yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            for (int i = 0; i < 120; i++) yield return null;
            // The launch depends on real time, not on frames (a fast batch run renders hundreds of frames a second): wait for the players, then go on.
            for (float limit = Time.realtimeSinceStartup + 15f; CountRegisteredPlayers() < 2 && Time.realtimeSinceStartup < limit;) yield return null;
            var host = Object.FindFirstObjectByType<MatchHost>();
            Object.FindFirstObjectByType<CanapRena.UI.MatchHud>()?.DismissLaw(); // nothing is simulated during the announcement
            yield return null;
            var world = GameplayWorldHost.Instance.World;
            var owner = System.Array.Find(Object.FindObjectsByType<PlayerAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None), a => a.Simulation != null).Simulation;
            var cover = System.Array.Find(Object.FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                b => !b.Temporary && b.Kind == CellKind.Cover && b.Destructible);
            Assert.IsNotNull(cover, "Ilot has destructible covers");
            Assert.IsTrue(cover.gameObject.activeSelf);
            world.Spawn(new SpawnRequest { OwnerId = owner.Id, Kind = OffensiveKind.Explosion, Position = new Vector3(cover.X + 0.5f, 0f, cover.Z + 0.5f), Radius = 1f });
            for (float limit = Time.realtimeSinceStartup + 5f; cover.gameObject.activeSelf && Time.realtimeSinceStartup < limit;) yield return null;
            Assert.AreEqual(TerrainCellKind.Floor, ((GridTerrain)host.Terrain).KindAt(cover.X, cover.Z), "cell no longer blocked");
            Assert.IsFalse(cover.gameObject.activeSelf, "destroyed block is inactive in the scene");

            Assert.IsTrue(world.PlaceTerrain(owner.Id, new Vector3(6.5f, 0f, 3.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(System.Array.Exists(Object.FindObjectsByType<ArenaBlock>(FindObjectsInactive.Exclude, FindObjectsSortMode.None),
                b => b.Temporary && b.X == 6 && b.Z == 3), "a pillar is active at its cell");
            yield return Unload();
        }

        // Unload the game scene before the fixture removes the virtual devices, so no script reads a removed device.
        static IEnumerator Unload()
        {
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }

        static int CountRegisteredPlayers()
        {
            int n = 0;
            var agents = Object.FindObjectsByType<PlayerAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < agents.Length; i++)
                if (agents[i].Simulation != null) n++;
            return n;
        }
    }
}
