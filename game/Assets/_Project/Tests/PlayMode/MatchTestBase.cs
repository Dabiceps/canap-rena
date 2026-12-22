using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Core;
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
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>A real match from the lobby with virtual devices, plus captures and measures on request.</summary>
    public abstract class MatchTestBase : InputTestFixture
    {
        /// <summary>Where <see cref="Shot"/> writes; empty = no capture.</summary>
        protected abstract string CaptureFolder { get; }

        // Lobby: the keyboard and three pads join, the keyboard starts, then the countdown runs out.
        /// <summary>The kit (weapon and spell choice) is off in the old match tests: they drive the hero from the first frame.</summary>
        protected virtual bool UseKit => false;

        protected IEnumerator StartMatch(string scene, Gamepad[] pads)
        {
            MatchSettings.KitEnabled = UseKit;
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

        protected IEnumerator Shot(string name)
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

        /// <summary>
        /// Cost of a whole frame, processor and graphics card one after the other: scripts, simulation, interface and the camera
        /// drawn in 1920 x 1080, then one pixel read back, which waits for the graphics card. Pessimistic: a real game overlaps them.
        /// </summary>
        protected IEnumerator Perf(string scene, string label)
        {
            string file = Environment.GetEnvironmentVariable("RUE_PERF");
            if (string.IsNullOrEmpty(file)) yield break; // measures are only taken on request
            if (Environment.GetEnvironmentVariable("RUE_BLOCKS") == "1") HeroBody.Mask = 0; // same measure with the placeholder blocks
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
            void Flush()
            {
                RenderTexture.active = rt;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
            }
            IEnumerator Sample(string what, Func<bool> more)
            {
                for (int i = 0; i < 60; i++)
                {
                    yield return null;
                    Flush(); // no queue of images left when the first measure starts
                }
                all.Clear(); wait.Clear(); renders = 0;
                sw.Restart();
                while (more())
                {
                    yield return null;
                    double processor = sw.Elapsed.TotalMilliseconds;
                    Flush();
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
            // breaking: one explosion every 0.2 s on the solid cells of the map, from one corner to the other
            var terrain = (CanapRena.Core.GridTerrain)host.Terrain;
            var world = GameplayWorldHost.Instance.World;
            var solid = new Queue<Vector3>();
            for (int i = 0; i < terrain.Width * terrain.Depth; i += 5)
                if (terrain.KindAt(i % terrain.Width, i / terrain.Width) == CanapRena.Core.TerrainCellKind.Block) solid.Enqueue(new Vector3(i % terrain.Width + 0.5f, 0f, i / terrain.Width + 0.5f));
            float next = 0f;
            yield return Sample("casse, une explosion toutes les 0,2 s", () =>
            {
                if (Time.time < next) return true;
                next = Time.time + 0.2f;
                if (solid.Count == 0) return false;
                world.Spawn(new CanapRena.Core.Augmentations.SpawnRequest { OwnerId = world.Players[0].Id, Kind = CanapRena.Core.Augmentations.OffensiveKind.Explosion, Position = solid.Dequeue(), Radius = 1.6f });
                return true;
            });
            Time.timeScale = 8f;
            yield return Until(() => host.Round.RoundTime > 49f, 60f);
            Time.timeScale = 1f;
            float end = Time.time + 12f;
            yield return Sample("mort subite, 12 s, 2 zones tombent", () => Time.time < end);
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
            cam.targetTexture = null;
            rt.Release();
            yield return Unload();
        }

        // Batch mode never draws the overlay canvases: they go through the camera for the shot.
        protected static void CanvasesToCamera(Camera cam)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.5f;
                // the batch game view is small: 1 canvas unit = 1 pixel of the 1920 x 1080 target, so the text is sharp (not an upscaled small view)
                var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (scaler != null) { scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f; }
            }
            foreach (var text in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) text.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }

        protected static IEnumerator Until(Func<bool> done, float seconds)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < limit && !done()) yield return null;
        }

        protected static IEnumerator Unload()
        {
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }
    }
}
