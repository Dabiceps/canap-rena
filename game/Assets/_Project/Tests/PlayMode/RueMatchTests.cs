using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.MapArt;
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
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var host = Object.FindFirstObjectByType<MatchHost>();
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

            // the camera keeps everybody in view, and comes closer when they gather
            var camera = Object.FindFirstObjectByType<GroupCamera>();
            Assert.IsNotNull(camera, "the map asks for the group camera");
            yield return new WaitForSeconds(1.5f);
            float far = camera.Distance;
            foreach (var p in world.Players)
            {
                var v = Camera.main.WorldToViewportPoint(p.Position);
                Assert.That(v.x, Is.InRange(0.02f, 0.98f));
                Assert.That(v.y, Is.InRange(0.02f, 0.98f));
            }
            var homes = world.Players.Select(p => p.Position).ToArray();
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(new Vector3(10.5f + i * 1.5f, 1f, 5.5f));
            yield return new WaitForSeconds(1.5f);
            Assert.Less(camera.Distance, far * 0.95f, "closer when the players are close");
            yield return Shot("2-proche");
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(homes[i]);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("1-large");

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

        // Lobby: the keyboard and three pads join, the keyboard starts, then the countdown runs out.
        IEnumerator StartMatch(string scene, Gamepad[] pads)
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            for (int i = 0; i < pads.Length; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            foreach (var p in pads) { Press(p.buttonSouth); yield return null; Release(p.buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Active, 40f);
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
        }

        // ---- captures (RUE_CAPTURE = folder) ----

        static IEnumerator Shot(string name)
        {
            string folder = CaptureFolder;
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var cam = Camera.main;
            CanvasesToCamera(cam);
            float scale = Time.timeScale;
            Time.timeScale = 0f; // the moment asked for, not two frames later
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            for (int i = 0; i < 3; i++) yield return null;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Time.timeScale = scale;
        }

        // ---- measures (RUE_PERF = file to append to) ----

        [UnityTest, Timeout(400000)]
        public IEnumerator Perf_Ilot() { yield return Perf("Assets/_Project/Scenes/Dev/IlotTest.unity", "ILOT"); }

        [UnityTest, Timeout(400000)]
        public IEnumerator Perf_Rue() { yield return Perf(ScenePath, "RUE"); }

        /// <summary>
        /// Cost of a whole frame, processor and graphics card one after the other: scripts, simulation, interface and the camera
        /// drawn in 1920 x 1080, then one pixel read back, which waits for the graphics card. Pessimistic: a real game overlaps them.
        /// </summary>
        IEnumerator Perf(string scene, string label)
        {
            string file = Environment.GetEnvironmentVariable("RUE_PERF");
            if (string.IsNullOrEmpty(file)) yield break; // measures are only taken on request
            yield return StartMatch(scene, new Gamepad[3]);
            var host = Object.FindFirstObjectByType<MatchHost>();
            var cam = Camera.main;
            CanvasesToCamera(cam);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            int renders = 0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext c, Camera k) { if (k == cam) renders++; }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
            var sw = new System.Diagnostics.Stopwatch();
            var all = new List<double>();
            var wait = new List<double>();
            IEnumerator Sample(string what, Func<bool> more)
            {
                for (int i = 0; i < 60; i++) yield return null;
                all.Clear(); wait.Clear(); renders = 0;
                sw.Restart();
                while (more())
                {
                    yield return null;
                    double processor = sw.Elapsed.TotalMilliseconds;
                    RenderTexture.active = rt;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    RenderTexture.active = null;
                    double total = sw.Elapsed.TotalMilliseconds;
                    sw.Restart();
                    all.Add(total);
                    wait.Add(total - processor);
                }
                double mean = all.Average(), worst = all.Max(), p95 = all.OrderBy(v => v).ElementAt((int)(all.Count * 0.95));
                string line = FormattableString.Invariant($"{label} | {what} | {all.Count} images | moyenne {mean:0.00} ms ({1000 / mean:0} i/s) | 95 % sous {p95:0.00} ms | pire {worst:0.0} ms | dont attente de la carte graphique {wait.Average():0.00} ms | rendus par image {(double)renders / all.Count:0.00}");
                File.AppendAllText(file, line + "\n");
                Debug.Log("[Perf] " + line);
            }
            if (!File.Exists(file)) File.AppendAllText(file, $"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceType}\n");
            yield return Sample("4 joueurs au depart", () => all.Count < 600);
            Time.timeScale = 8f;
            yield return Until(() => host.Round.Phase == RoundPhase.SuddenDeath, 60f);
            Time.timeScale = 1f;
            float end = Time.time + 12f;
            yield return Sample("mort subite, 12 s", () => Time.time < end);
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
            cam.targetTexture = null;
            rt.Release();
            yield return Unload();
        }

        // Batch mode never draws the overlay canvases: they go through the camera for the shot.
        static void CanvasesToCamera(Camera cam)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.5f;
            }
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
