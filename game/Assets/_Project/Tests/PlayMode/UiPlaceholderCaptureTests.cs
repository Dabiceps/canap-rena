using System.Collections;
using System.IO;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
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
    /// Plays the real scene with 4 then 2 players and checks that every placeholder screen (lobby, HUD, draft, vote)
    /// builds and shows without errors. With the UI_CAPTURE environment variable set to a folder it also writes a PNG of
    /// each screen there (used for docs/ux/captures/placeholder).
    /// </summary>
    public class UiPlaceholderCaptureTests : InputTestFixture
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";

        static string CaptureFolder => System.Environment.GetEnvironmentVariable("UI_CAPTURE");

        [UnityTest, Timeout(300000)]
        public IEnumerator FourPlayers_LobbyHudDraftVote()
        {
            yield return Play(4, true);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TwoPlayers_Draft()
        {
            yield return Play(2, false);
        }

        IEnumerator Play(int players, bool all)
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            var pads = new Gamepad[players - 1];
            for (int i = 0; i < pads.Length; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;

            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            for (int i = 0; i < pads.Length; i++) { Press(pads[i].buttonSouth); yield return null; Release(pads[i].buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            if (all) yield return Shot("lobby-" + players + "j");

            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            var host = Object.FindFirstObjectByType<MatchHost>();
            float limit = Time.realtimeSinceStartup + 40f;
            // The real choice lasts 30 s (client test): this test only looks at the screens, so the draft is cut short for it, in memory only.
            while (host.Round == null && Time.realtimeSinceStartup < limit) yield return null;
            if (host.Round != null)
            {
                var field = typeof(MatchHost).GetField("roundTuning", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var tuning = field?.GetValue(host) as RoundTuning;
                if (tuning != null) { tuning.draftTimeout = 3f; tuning.carrierTimeout = 2f; }
            }
            while (Time.realtimeSinceStartup < limit && (host.Round == null || host.Round.Phase != RoundPhase.Active)) yield return null;
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
            var hud = Object.FindFirstObjectByType<MatchHud>();
            Assert.IsNotNull(hud, "MatchHud missing");

            var sims = new System.Collections.Generic.List<PlayerSimulation>();
            foreach (var a in Object.FindObjectsByType<PlayerAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (a.Simulation != null) sims.Add(a.Simulation);
            sims.Sort((x, y) => x.Id.CompareTo(y.Id));
            Assert.AreEqual(players, sims.Count);

            // different health levels so the ring and the bar read
            float[] hp = { 1f, 0.6f, 0.3f, 0.85f };
            for (int i = 0; i < sims.Count; i++)
                sims[i].ReceiveHit(new HitInfo { AttackerId = 99, SubjectId = sims[i].Id, Damage = sims[i].MaxHealth * (1f - hp[i]) });
            for (int i = 0; i < 20; i++) yield return null;
            if (all) yield return Shot("hud-" + players + "j");

            if (all)
            {
                var registry = AugmentationRegistry.Discover();
                var ids = new string[4];
                for (int i = 0; i < 4; i++) ids[i] = registry.All[i * 2 % registry.All.Count].id;
                hud.SetCrown(sims[0].Id);
                hud.SetVoteCards(sims[0].Id, ids, new[] { false, false, true, false });
                hud.SetVoteCursor(sims[0].Id, 0);
                hud.SetVoteCursor(sims[1].Id, 0);
                hud.SetVoteCursor(sims[2].Id, 2);
                hud.SetVoteCursor(sims[3].Id, 3);
                yield return null; yield return null;
                yield return Shot("vote-" + players + "j");
                hud.HideVote();
                hud.SetCrown(-1);
            }

            // kill all but the first player -> round end -> draft
            for (int i = 1; i < sims.Count; i++)
                sims[i].ReceiveHit(new HitInfo { AttackerId = sims[0].Id, SubjectId = sims[i].Id, Damage = 100000f });
            limit = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < limit && host.Round.Phase != RoundPhase.Draft) yield return null;
            Assert.AreEqual(RoundPhase.Draft, host.Round.Phase, "the draft must open");
            for (int i = 0; i < 10; i++) yield return null;
            yield return Shot("choix-" + players + "j");

            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }

        // WaitForEndOfFrame never fires in -batchmode: the camera is rendered by hand into a texture, and the overlay canvases
        // are switched to the camera for the shot.
        internal static IEnumerator Shot(string name)
        {
            string folder = CaptureFolder;
            yield return null;
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var cam = Camera.main;
            Assert.IsNotNull(cam, "no main camera");
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.5f;
                // the batch game view is small: draw at exactly 1 canvas unit = 1 pixel of the 1920 x 1080 target (sharp text)
                var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (scaler != null) { scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f; }
            }
            // glyphs made at the old scale are made again at 1:1
            foreach (var text in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) text.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture;
            cam.targetTexture = rt; // the markers project through the camera: let them see the 1920 x 1080 target
            yield return null;
            yield return null;
            cam.Render();
            cam.targetTexture = old;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
