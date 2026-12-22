using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The looks of FEEL §1: a blow received, a parry, the end of a round. FEEL_CAPTURE = folder: a board of frames, one image per game
    /// frame at 60 per second (Time.captureFramerate), cropped around the action.
    /// </summary>
    public class FeelVisualTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => Environment.GetEnvironmentVariable("FEEL_CAPTURE");

        [TearDown]
        public void Forget() { Time.captureFramerate = 0; Time.timeScale = 1f; if (_rt != null) { if (Camera.main != null) Camera.main.targetTexture = null; _rt.Release(); } }

        RenderTexture _rt;
        readonly List<Texture2D> _frames = new List<Texture2D>();
        readonly List<string> _notes = new List<string>();

        void Grab(Camera cam, Vector3 around, bool whole = false)
        {
            const int W = 1920, H = 1080, CW = 240, CH = 180;
            // the camera draws into the texture all along (set in Start), so the bars and the rings are placed for this size
            cam = Camera.main;
            if (cam.targetTexture != _rt) { cam.targetTexture = _rt; cam.Render(); } // the round end may bring another camera state
            var rt = _rt;
            RenderTexture.active = rt;
            var s = cam.WorldToScreenPoint(around);
            int x = whole ? 0 : Mathf.Clamp((int)s.x - CW / 2, 0, W - CW), y = whole ? 0 : Mathf.Clamp((int)s.y - CH / 2 - 40, 0, H - CH);
            if (whole)
            {
                // the whole picture, reduced to a quarter, for the end of a round
                var small = RenderTexture.GetTemporary(W / 4, H / 4, 0);
                Graphics.Blit(rt, small);
                RenderTexture.active = small;
                var thumb = new Texture2D(W / 4, H / 4, TextureFormat.RGB24, false);
                thumb.ReadPixels(new Rect(0, 0, W / 4, H / 4), 0, 0);
                thumb.Apply();
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(small);
                _frames.Add(thumb);
                _notes.Add($"scale {Time.timeScale:0.00}");
                return;
            }
            var tex = new Texture2D(whole ? W : CW, whole ? H : CH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(x, y, tex.width, tex.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            // a close view: the crop is doubled
            var big = RenderTexture.GetTemporary(CW * 2, CH * 2, 0);
            Graphics.Blit(tex, big);
            RenderTexture.active = big;
            var zoom = new Texture2D(CW * 2, CH * 2, TextureFormat.RGB24, false);
            zoom.ReadPixels(new Rect(0, 0, CW * 2, CH * 2), 0, 0);
            zoom.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(big);
            Object.Destroy(tex);
            _frames.Add(zoom);
            _notes.Add($"scale {Time.timeScale:0.00}");
        }

        void Board(string name, int columns)
        {
            string folder = CaptureFolder;
            if (string.IsNullOrEmpty(folder) || _frames.Count == 0) return;
            Directory.CreateDirectory(folder);
            int w = _frames[0].width, h = _frames[0].height, rows = (_frames.Count + columns - 1) / columns;
            var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGB24, false);
            for (int i = 0; i < _frames.Count; i++)
                sheet.SetPixels((i % columns) * w, (rows - 1 - i / columns) * h, w, h, _frames[i].GetPixels());
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG());
            File.WriteAllLines(Path.Combine(folder, name + ".txt"), _notes);
            foreach (var f in _frames) Object.Destroy(f);
            Object.Destroy(sheet);
            _frames.Clear();
            _notes.Clear();
        }

        IEnumerator Start(Gamepad[] pads)
        {
            yield return StartMatch(ScenePath, pads);
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            Camera.main.targetTexture = _rt;
            CanvasesToCamera(Camera.main);
            Time.captureFramerate = 60;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Hit_Parry_AndTheEndOfARound()
        {
            var pads = new Gamepad[3];
            yield return Start(pads);
            var world = GameplayWorldHost.Instance.World;
            var cam = Camera.main;
            var round = Object.FindFirstObjectByType<MatchHost>().Round;
            var victim = world.GetPlayer(0);
            var attacker = world.GetPlayer(1);
            attacker.Teleport(victim.Position + new Vector3(-1.3f, 0f, 0f)); // next to the spawn of the victim, on the ground of the map
            for (int i = 0; i < 40; i++) yield return null;

            Grab(cam, victim.Position, whole: true); Board("0-vue", 1);
            Debug.Log($"[FeelVisual] victim at {victim.Position}, state {victim.State}, attacker {attacker.Position}");
            // 1. A blow received: the body white, the ring bigger, the bar shakes, the camera leans.
            float hp = victim.Health;
            Vector3 camBefore = cam.transform.position;
            Grab(cam, victim.Position + Vector3.up);
            world.DealDirectDamage(attacker.Id, victim.Id, 12f, AugTag.MELEE, 4f);
            float push = 0f;
            for (int i = 0; i < 11; i++)
            {
                yield return null;
                push = Mathf.Max(push, (cam.transform.position - camBefore).magnitude);
                Grab(cam, victim.Position + Vector3.up);
            }
            Assert.Less(victim.Health, hp, "the blow landed");
            Board("1-coup-recu", 6);
            Debug.Log($"[FeelVisual] camera moved up to {push:0.000} m after the blow");

            // 2. A parry: player 1 holds the guard toward player 2, who strikes.
            for (int i = 0; i < 60; i++) yield return null;
            var guard = world.GetPlayer(2); var striker = world.GetPlayer(3);
            striker.Teleport(guard.Position + new Vector3(-1.2f, 0f, 0f));
            for (int i = 0; i < 10; i++) yield return null;
            Vector3 right = cam.transform.right, up = Vector3.Cross(right, Vector3.up);
            Vector2 Toward(Vector3 d) => new Vector2(Vector3.Dot(d, right), Vector3.Dot(d, up)).normalized;
            Set(pads[1].rightStick, Toward(Vector3.left)); Set(pads[2].rightStick, Toward(Vector3.right));
            yield return null; yield return null;
            int parries = 0;
            Press(pads[1].buttonEast); yield return null; Release(pads[1].buttonEast);
            for (int i = 0; i < 3; i++) yield return null;
            Press(pads[2].buttonWest); yield return null; Release(pads[2].buttonWest);
            Grab(cam, guard.Position + Vector3.up);
            for (int i = 0; i < 17; i++)
            {
                yield return null;
                Grab(cam, guard.Position + Vector3.up);
            }
            Set(pads[1].rightStick, Vector2.zero); Set(pads[2].rightStick, Vector2.zero);
            Board("2-parade", 6);
            Debug.Log($"[FeelVisual] parry frames written, {parries}");

            // 3. The end of a round: the others fall, the time slows for 0.6 s, then it is back to 1.
            float lowest = 1f, backAt = -1f, start = -1f;
            for (int id = 1; id < 4; id++)
                for (int k = 0; k < 40 && world.GetPlayer(id).State == PlayerLifeState.Alive; k++) world.DealDirectDamage(0, id, 500f, AugTag.MELEE);
            Time.captureFramerate = 0; // real time from here: the slow motion is measured in seconds
            float t0 = Time.unscaledTime, nextShot = 0f;
            for (int i = 0; i < 400; i++)
            {
                yield return null;
                if (i % 25 == 0) Debug.Log($"[FeelVisual] i={i} scale={Time.timeScale:0.00} unscaled={Time.unscaledTime - t0:0.00} phase={round.Phase}");
                lowest = Mathf.Min(lowest, Time.timeScale);
                if (lowest < 1f && start < 0f) start = Time.unscaledTime;
                if (start >= 0f && backAt < 0f && Mathf.Approximately(Time.timeScale, 1f)) backAt = Time.unscaledTime;
                if (_frames.Count < 12 && Time.realtimeSinceStartup >= nextShot) { nextShot = Time.realtimeSinceStartup + 0.1f; Grab(cam, Vector3.zero, whole: true); }
            }
            Board("3-fin-de-round", 6);
            Debug.Log($"[FeelVisual] slow motion: lowest scale {lowest:0.00}, lasted {backAt - start:0.00} s real");
            Assert.Less(lowest, 1f, "the end of the round slows down");
            Assert.That(backAt - start, Is.InRange(0.4f, 0.8f), "for 0.6 s of real time");
            Assert.AreEqual(1f, Time.timeScale, 1e-4f, "and the time is back");
            yield return Unload();
        }
    }
}
