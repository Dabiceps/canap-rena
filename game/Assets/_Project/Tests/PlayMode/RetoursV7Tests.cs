using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using CanapRena.Match;
using CanapRena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// What the client saw while playing (coordination/RETOURS_V7.md): the ring under the feet whole on every map, the fourth card on the keyboard, the white body of the parry.
    /// V7_FILM = folder: the images of each check.
    /// </summary>
    public class RetoursV7Tests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        sealed class Scripted : PlayerCommandSource
        {
            public Vector2 Aim = Vector2.up;
            public bool Strike, Parry;
            public override PlayerCommand ReadCommand()
            {
                var c = new PlayerCommand { Aim = Aim, Strike = Strike, Parry = Parry };
                Strike = Parry = false;
                return c;
            }
        }

        static string[] Maps => Resources.LoadAll<TextAsset>("Maps").Select(t => t.name).Where(n => n != "ILOT").OrderBy(n => n).ToArray();
        readonly Scripted[] _hands = new Scripted[4];
        GameplayWorld _world;
        ITerrain _terrain;
        static string Film { get { string f = Environment.GetEnvironmentVariable("V7_FILM"); return string.IsNullOrEmpty(f) ? null : f; } }
        protected override string CaptureFolder => null;

        [TearDown]
        public void Forget() { MatchSettings.Reset(); Time.captureFramerate = 0; Time.timeScale = 1f; }

        IEnumerator Begin(string map)
        {
            AudioListener.volume = 0f;
            MatchSettings.MapId = map;
            yield return StartMatch(ScenePath, new Gamepad[3]);
            _world = GameplayWorldHost.Instance.World;
            _terrain = _world.Terrain;
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            var field = typeof(RoundController).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance);
            var calm = Object.Instantiate((RoundTuning)field.GetValue(round)); // a copy: the asset is not touched
            calm.suddenDeathStart = 100000f; calm.hardCapSeconds = 0f;
            field.SetValue(round, calm);
            foreach (var agent in Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
            {
                int id = agent.Simulation.Id;
                _hands[id] = agent.gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(agent, _hands[id]);
            }
        }

        // ---- 1. the ring ----

        bool Stands(float x, float z, float y, float room)
            => _terrain.TryGetGroundHeight(x, z, out float h) && Mathf.Abs(h - y) < 0.05f && !_terrain.IsBlockedAt(x, z, y + 0.1f, y + 2f, out _)
            && (room <= 0f || Enumerable.Range(0, 12).All(i => Stands(x + Mathf.Cos(i * 0.5236f) * room, z + Mathf.Sin(i * 0.5236f) * room, y, 0f)));

        /// <summary>The place nearest to the middle of the map that fits.</summary>
        bool Find(Func<float, float, float, bool> fits, out Vector3 at)
        {
            at = default; float best = float.MaxValue, mx = _terrain.Width * 0.5f, mz = _terrain.Depth * 0.5f;
            for (float x = 1f; x < _terrain.Width - 1f; x += 0.25f)
                for (float z = 1f; z < _terrain.Depth - 1f; z += 0.25f)
                {
                    if (!_terrain.TryGetGroundHeight(x, z, out float y)) continue;
                    float far = (x - mx) * (x - mx) + (z - mz) * (z - mz);
                    if (far >= best || !fits(x, z, y)) continue;
                    best = far; at = new Vector3(x, y, z);
                }
            return best < float.MaxValue;
        }

        static Color32[] Picture(int w, int h, Vector3 look = default, float zoom = 1f, string save = null)
        {
            var cam = Camera.main; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var p = cam.projectionMatrix;
            if (zoom > 1f)
            {
                var at = p * cam.worldToCameraMatrix * new Vector4(look.x, look.y, look.z, 1f);
                cam.projectionMatrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f)) * Matrix4x4.Translate(new Vector3(-at.x / at.w, -at.y / at.w, 0f)) * p;
            }
            cam.Render();
            if (zoom > 1f) cam.ResetProjectionMatrix();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            var all = tex.GetPixels32();
            if (save != null) File.WriteAllBytes(save, tex.EncodeToJPG(93));
            Object.Destroy(tex);
            return all;
        }

        /// <summary>Share of these places whose pixel changes when the thing is drawn.</summary>
        static float Seen(IEnumerable<Vector3> places, Action<bool> show)
        {
            var all = places.ToArray(); var open = Changed(all, on => { if (on) Pull(all); else if (_front != null) _front.SetActive(false); });
            Object.DestroyImmediate(_front);
            var seen = Changed(all, show); int n = open.Count(v => v);
            return n < 5 ? 1f : (float)Enumerable.Range(0, all.Length).Count(i => open[i] && seen[i]) / n; // what the scenery hides does not count
        }

        static GameObject _front;
        /// <summary>The same places on the screen, 0.7 m nearer to the eye: only real scenery hides them.</summary>
        static void Pull(Vector3[] places)
        {
            if (_front != null) { _front.SetActive(true); return; }
            _front = new GameObject("Front"); var eye = Camera.main.transform; var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", Color.magenta); m.SetFloat("_Cull", 0f);
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var p in places)
            {
                var c = p + (eye.position - p).normalized * 0.7f; int b = v.Count; Vector3 r = eye.right * 0.03f, u = eye.up * 0.03f;
                v.Add(c - r - u); v.Add(c - r + u); v.Add(c + r + u); v.Add(c + r - u); t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            _front.AddComponent<MeshFilter>().sharedMesh = new Mesh { vertices = v.ToArray(), triangles = t.ToArray() }; _front.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        static bool[] Changed(Vector3[] places, Action<bool> show)
        {
            const int w = 1920, h = 1080; var cam = Camera.main;
            show(true); var with = Picture(w, h); show(false); var without = Picture(w, h); show(true);
            var seen = new bool[places.Length];
            var shape = RenderTexture.GetTemporary(w, h, 24); cam.targetTexture = shape; // the places are projected with the shape of the picture, not of the window
            for (int i = 0; i < places.Length; i++)
            {
                var s = cam.WorldToViewportPoint(places[i]); int x = (int)(s.x * w), y = (int)(s.y * h);
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                Color32 a = with[y * w + x], b = without[y * w + x];
                seen[i] = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 12;
            }
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(shape);
            return seen;
        }

        static IEnumerable<Vector3> Line(LineRenderer line) => Enumerable.Range(0, line.positionCount).Select(i => line.transform.TransformPoint(line.GetPosition(i)));

        [UnityTest, Timeout(300000)]
        public IEnumerator Ring_IsWhole_AndTheMarksOnTheGroundToo([ValueSource(nameof(Maps))] string map)
        {
            yield return Begin(map);
            var places = new Vector3[4];
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 1.3f), out places[0]), "open floor");
            bool Beside(float x, float z, float y, Func<float, float, bool> what)
                => Stands(x, z, y, 0.42f) && (what(x + 0.7f, z) || what(x - 0.7f, z) || what(x, z + 0.7f)) && (new Vector3(x, y, z) - places[0]).magnitude > 2.5f;
            string[] names = { "sol", "mur", "bord", "pente" };
            if (!Find((x, z, y) => Beside(x, z, y, (a, b) => _terrain.IsBlockedAt(a, b, y + 0.1f, y + 0.9f, out _) || _terrain.TryGetGroundHeight(a, b, out float h) && h > y + 0.9f), out places[1])) { places[1] = places[0] + Vector3.right * 3f; names[1] = null; }
            if (!Find((x, z, y) => Beside(x, z, y, (a, b) => !_terrain.TryGetGroundHeight(a, b, out float h) || h < y - 0.9f), out places[2])) { places[2] = places[0] + Vector3.left * 3f; names[2] = null; }
            if (!Find((x, z, y) => _terrain.TryGetGroundHeight(x + 0.1f, z, out float a) && _terrain.TryGetGroundHeight(x, z + 0.1f, out float b) && _terrain.TryGetGroundHeight(x - 0.1f, z, out float c)
                && (Mathf.Abs(a - y) > 0.02f && Mathf.Abs(a - y) < 0.2f && Mathf.Abs(c - y) < 0.2f || Mathf.Abs(b - y) > 0.02f && Mathf.Abs(b - y) < 0.2f), out places[3])) names[3] = null;
            if (names[3] == null) places[3] = places[0] + Vector3.right * 0.82f; // no slope: somebody stands on the ring of the first one
            for (int i = 0; i < 4; i++) { _world.Players[i].Respawn(places[i]); _world.Players[i].Teleport(places[i]); }
            yield return new WaitForSeconds(1.5f);
            if (Film != null)
            {
                Directory.CreateDirectory(Film);
                Picture(1280, 720, default, 1f, Path.Combine(Film, $"anneau-{map}-0.jpg"));
                for (int i = 0; i < 4; i++) Picture(640, 480, _world.Players[i].Position + Vector3.up * 0.5f, 5f, Path.Combine(Film, $"anneau-{map}-{i + 1}.jpg"));
            }

            foreach (var agent in Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
                foreach (var r in agent.GetComponentsInChildren<Renderer>()) r.enabled = false; // the ground alone
            var said = new List<string>(); var ring = new float[4];
            for (int i = 0; i < 4; i++)
            {
                var back = GameObject.Find("Ring" + _world.Players[i].Id).transform.Find("Back").GetComponent<LineRenderer>();
                var lines = back.transform.parent.GetComponentsInChildren<LineRenderer>();
                ring[i] = Seen(Line(back), on => { foreach (var l in lines) l.enabled = on; });
                said.Add($"{names[i] ?? "-"} {ring[i]:0.00}");
            }
            // a shadow of the spells: what all their marks lie on. "plain" = the same one with an ordinary depth
            var mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var mesh = new Mesh { vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) }, uv = new Vector2[4], normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            mark.GetComponent<MeshFilter>().sharedMesh = mesh;
            var shown = mark.GetComponent<MeshRenderer>(); shown.enabled = false;
            var shade = new Material(Resources.Load<Shader>("Magie/MagicShade")); var flat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); flat.SetColor("_BaseColor", Color.magenta);
            var block = new MaterialPropertyBlock(); block.SetVector("_A", new Vector4(0f, 0f, 0f, 1f)); block.SetVector("_B", new Vector4(0f, 1f, 0f, 0.05f)); shown.SetPropertyBlock(block);
            mark.transform.localScale = Vector3.one * 1.8f;
            float Zone(Vector3 at, Material with)
            {
                mark.transform.position = at + Vector3.up * 0.026f; shown.sharedMaterial = with;
                float v = Seen(Enumerable.Range(0, 120).Select(i => mark.transform.position + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * 0.8f * Mathf.Sqrt(i / 120f)), on => shown.enabled = on);
                shown.enabled = false; return v;
            }
            var zones = new List<float>(); var plain = new List<float>();
            // anywhere on the map, alone: how often is it cut?
            var dice = new System.Random(7); var got = new List<float>(); float least = 2f;
            for (int k = 0; k < 400 && got.Count < 30; k++)
            {
                float x = 1f + (float)dice.NextDouble() * (_terrain.Width - 2f), z = 1f + (float)dice.NextDouble() * (_terrain.Depth - 2f);
                if (!_terrain.TryGetGroundHeight(x, z, out float y) || !Stands(x, z, y, 0.42f)) continue;
                var p = _world.Players[0]; p.Respawn(new Vector3(x, y, z)); p.Teleport(new Vector3(x, y, z));
                yield return null; yield return null;
                var root = GameObject.Find("Ring" + p.Id).transform; var lines = root.GetComponentsInChildren<LineRenderer>();
                float v = Seen(Line(root.Find("Back").GetComponent<LineRenderer>()), on => { foreach (var l in lines) l.enabled = on; });
                got.Add(v);
                foreach (var l in lines) l.enabled = false;
                zones.Add(Zone(p.Position, shade)); plain.Add(Zone(p.Position, flat));
                foreach (var l in lines) l.enabled = true;
                if (v >= least || Film == null) continue;
                least = v; Picture(640, 480, p.Position, 5f, Path.Combine(Film, $"pire-{map}.jpg"));
            }
            got.Sort(); zones.Sort(); plain.Sort(); Object.Destroy(mark);
            said.Add($"30 endroits : pire {got[0]:0.00}, un sur quatre sous {got[got.Count / 4]:0.00}, entiers {got.Count(v => v > 0.97f)}/{got.Count}");
            Debug.Log($"[V7] {map} | anneau : {string.Join(", ", said)} | marques : pire {zones[0]:0.00}, moyenne {zones.Average():0.00} (profondeur ordinaire : {plain[0]:0.00}, {plain.Average():0.00})");
            Assert.Greater(ring[0], 0.94f, "the ring on open floor"); // the ring of a neighbour may lie over a bit of it
            Assert.Greater(got[3], 0.9f, "the ring anywhere");
            Assert.Greater(zones[3], 0.9f, "a mark of a spell anywhere");
            if (names[3] != null) Assert.Greater(ring[3], 0.9f, "the ring on a slope");
        }

        // ---- 2. the fourth card ----

        [UnityTest, Timeout(300000)]
        public IEnumerator FourthCard_AnswersToKey4([Values(Key.Digit4, Key.Numpad4)] Key key)
        {
            yield return Begin("RUE");
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            typeof(RoundController).GetMethod("RewardChicken", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(round, new object[] { 0 }); // the golden chicken: one card more
            for (int id = 1; id < 4; id++)
                for (int k = 0; k < 40 && _world.GetPlayer(id).State == PlayerLifeState.Alive; k++) _world.DealDirectDamage(0, id, 500f, CanapRena.Core.Augmentations.AugTag.MELEE);
            yield return Until(() => round.Phase == RoundPhase.Draft, 30f);
            var draft = round.GetDraft(0);
            Assert.AreEqual(4, draft.Cards.Count, "four cards");
            yield return null; yield return null;
            var k4 = Keyboard.current[key];
            Press(k4); yield return null; Release(k4); yield return null;
            Assert.AreEqual(3, draft.ChosenIndex, "the fourth one is taken");
        }

        // ---- 3. the parry ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Parry_WhitensTheWholeBody_AsLongAsItProtects()
        {
            yield return Begin("DRAGON");
            Assert.IsTrue(Find((x, z, y) => Stands(x, z, y, 2f), out var at));
            var hero = _world.Players[0]; var foe = _world.Players[1];
            Vector3[] places = { at, at + Vector3.right * 1.3f, at + Vector3.left * 1.6f, at + Vector3.back * 1.8f };
            for (int i = 0; i < 4; i++) { _world.Players[i].Respawn(places[i]); _world.Players[i].Teleport(places[i]); }
            _hands[0].Aim = Vector2.right; _hands[1].Aim = Vector2.left;
            yield return new WaitForSeconds(1.5f);
            Time.captureFramerate = 60;
            var motion = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == hero).GetComponentInChildren<HeroMotion>();
            var renderers = motion.GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            var block = new MaterialPropertyBlock(); int flash = Shader.PropertyToID("_HitFlash"), tint = Shader.PropertyToID("_HitColor");
            float Least() { float v = 1f; foreach (var r in renderers) { r.GetPropertyBlock(block); v = Mathf.Min(v, block.GetFloat(flash)); } return v; }
            Color Tint() { renderers[0].GetPropertyBlock(block); return block.GetColor(tint); }
            IEnumerator Shoot(string scene, int frames, Action<int> each)
            {
                for (int f = 0; f < frames; f++)
                {
                    yield return null;
                    each(f);
                    if (Film == null || f % 2 != 0) continue;
                    Directory.CreateDirectory(Film);
                    Picture(1280, 720, default, 1f, Path.Combine(Film, $"parade-{scene}-{f:00}.jpg"));
                    Picture(480, 360, at + Vector3.up * 0.8f, 4f, Path.Combine(Film, $"parade-{scene}-proche-{f:00}.jpg"));
                }
            }

            // in the void: white exactly while it protects, then sharp again
            int white = 0, wrong = 0; bool gold = false;
            _hands[0].Parry = true;
            yield return Shoot("vide", 40, f =>
            {
                float v = Least(); if (v > 0.5f) white++;
                if (v > 0.5f != hero.IsParrying) wrong++;
                if (v > 0.5f && Tint().b < 0.8f) gold = true;
            });
            Assert.GreaterOrEqual(white, 10, "white long enough to be seen");
            Assert.LessOrEqual(wrong, 2, "white when it protects, and only then");
            Assert.IsFalse(gold, "nothing was caught");
            Assert.AreEqual(0f, Least(), "sharp again");

            // a blow is caught: gold
            yield return new WaitForSeconds(1.8f);
            bool caught = false; void Hear(GameplayEvent e) { if (e.Kind == GameplayEventKind.Parried && e.PlayerId == hero.Id) caught = true; }
            GameplayWorldHost.Instance.GameplayEventRaised += Hear;
            float health = hero.Health; bool asked = false;
            _hands[1].Strike = true;
            yield return Shoot("reussie", 60, f =>
            {
                if (!asked && foe.IsStriking) { asked = true; _hands[0].Parry = true; }
                if (caught && Least() > 0.5f && Tint().b < 0.8f) gold = true;
            });
            GameplayWorldHost.Instance.GameplayEventRaised -= Hear;
            Assert.IsTrue(caught, "the blow is parried");
            Assert.AreEqual(health, hero.Health, "no damage");
            Assert.IsTrue(gold, "the success is not the white of the attempt");
            Assert.AreEqual(0f, Least(), "sharp again");

            // a wound: the body only, three images
            int hurt = 0;
            _world.DealDirectDamage(foe.Id, hero.Id, 5f, CanapRena.Core.Augmentations.AugTag.MELEE);
            yield return Shoot("blessure", 20, f => { if (Least() > 0.5f) hurt++; });
            Assert.AreEqual(0, hurt, "the weapon stays itself: not a parry");
        }
    }
}
