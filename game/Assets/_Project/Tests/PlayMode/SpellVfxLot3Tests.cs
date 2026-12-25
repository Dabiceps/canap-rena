using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The eight spells of the third set, seen by the camera of the game: played without their rules (staged), then for real.
    /// LOT3_FILM = folder: images. LOT3_SCENES = names separated by commas ("collet", "glisse+division+gros", "petit:collet"); LOT3_ALL = every other image, else only the chosen instants.
    /// </summary>
    public class SpellVfxLot3Tests : MatchTestBase
    {
        sealed class Scripted : PlayerCommandSource
        {
            public Vector2 Aim, Move; public int Slot = -1; public bool Strike, Hold;
            public override PlayerCommand ReadCommand()
            {
                var c = new PlayerCommand { Aim = Aim, Move = Move, Strike = Strike, Spell = Slot == 0, Spell2 = Slot == 1, Spell3 = Slot == 2 };
                if (Hold) c.SpellsHeld = 1;
                Slot = -1; Strike = false; return c;
            }
        }

        protected override string CaptureFolder => null;
        readonly Scripted[] _hands = new Scripted[4];
        GameplayWorld _world; MagicView _magic; Vector3 _spot, _along, _side; string _film; static Texture2D _tex;

        [TearDown] public void Forget() { MatchSettings.Reset(); Time.captureFramerate = 0; Time.timeScale = 1f; }

        IEnumerator Begin()
        {
            AudioListener.volume = 0f;
            yield return StartMatch("Assets/_Project/Scenes/Dev/RueTest.unity", new Gamepad[3]);
            _world = GameplayWorldHost.Instance.World;
            var round = Object.FindAnyObjectByType<MatchHost>().Round; var field = typeof(RoundController).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance);
            var calm = Object.Instantiate((RoundTuning)field.GetValue(round)); calm.suddenDeathStart = 100000f; calm.hardCapSeconds = 0f; field.SetValue(round, calm);
            FindRoom();
            var agents = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < 4; i++)
            {
                var agent = agents.First(a => a.Simulation == _world.Players[i]); _hands[i] = agent.gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(agent, _hands[i]);
                foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") _world.Players[i].Kit.SetWeapon(w);
            }
            var director = Object.FindAnyObjectByType<PresentationDirector>();
            _magic = ((PlaceholderView)typeof(PresentationDirector).GetField("_placeholders", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(director)).Magie;
            Place(); CanvasesToCamera(Camera.main); Time.captureFramerate = 60;
            for (int i = 0; i < 70; i++) yield return null;
        }

        void FindRoom()
        {
            var cam = Camera.main.transform; var terrain = _world.Terrain; float best = float.MaxValue; var middle = new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f);
            foreach (var stick in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0.9f, 0.4f), new Vector2(-0.9f, 0.4f) })
            {
                var d = CanapRena.Input.GroundMove.FromCamera(stick, cam.forward, cam.up); var along = new Vector3(d.x, 0f, d.y).normalized; var side = new Vector3(-along.z, 0f, along.x);
                for (float x = 1.5f; x < terrain.Width; x += 0.5f) for (float z = 1.5f; z < terrain.Depth; z += 0.5f)
                {
                    if (!terrain.TryGetGroundHeight(x, z, out float y)) continue;
                    var from = new Vector3(x, y, z); float far = (from + along * 4f - middle).magnitude;
                    for (float a = -1f; a <= 8f; a += 0.5f) for (float b = -1.5f; b <= 1.5f; b += 0.5f) { var at = from + along * a + side * b; if (!terrain.TryGetGroundHeight(at.x, at.z, out float h) || Mathf.Abs(h - y) > 0.3f || terrain.IsBlockedAt(at.x, at.z, y + 0.1f, y + 2f, out _)) far += 100f; }
                    if (far < best) { best = far; _spot = from; _along = along; _side = side; }
                }
            }
        }

        Vector3 At(float along, float side) => _spot + _along * along + _side * side;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        void Place(params Vector2[] at)
        {
            var usual = new[] { new Vector2(0f, 0f), new Vector2(4.6f, 1.7f), new Vector2(6.8f, 1.5f), new Vector2(7f, -1.8f) };
            for (int i = 0; i < 4; i++) { var v = i < at.Length ? at[i] : usual[i]; var p = _world.Players[i]; p.Respawn(At(v.x, v.y)); p.Teleport(At(v.x, v.y)); if (_hands[i] == null) continue; _hands[i].Aim = Flat(i == 0 ? _along : -_along); _hands[i].Move = Vector2.zero; _hands[i].Hold = false; }
        }

        void Shoot(string name)
        {
            var cam = Camera.main; var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt; if (_tex == null) _tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var mid = cam.WorldToViewportPoint(At(3.4f, 0f) + Vector3.up * 0.6f); int x = Mathf.Clamp((int)(mid.x * 1920f) - 480, 0, 960), y = Mathf.Clamp((int)(mid.y * 1080f) - 270, 0, 540);
            _tex.ReadPixels(new Rect(x, SystemInfo.graphicsUVStartsAtTop ? 1080 - 540 - y : y, 960, 540), 0, 0); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(_film, name + ".jpg"), _tex.EncodeToJPG(94));
        }

        static readonly Dictionary<string, float[]> Instants = new Dictionary<string, float[]>
        {
            { "collet", new[] { 0.3f, 1.2f, 1.45f, 1.75f } }, { "caillou", new[] { 0.12f, 0.6f, 0.88f, 1.0f } }, { "vent", new[] { 0.12f, 0.22f, 0.36f, 0.55f } }, { "sosie", new[] { 0.15f, 0.8f, 1.06f, 1.42f } },
            { "demenagement", new[] { 0.2f, 0.7f, 1.35f, 1.58f } }, { "glisse", new[] { 0.12f, 0.35f, 0.55f, 0.72f } }, { "retardataire", new[] { 0.3f, 0.62f, 0.86f, 1.68f } }, { "roulis", new[] { 0.25f, 0.6f, 1.0f, 1.5f } },
        };

        [UnityTest, Timeout(600000)]
        public IEnumerator Staged_IsDrawn_AndGivesEverythingBack()
        {
            yield return Begin(); Assert.IsTrue(_magic.Ready, "every shader is there");
            string only = Environment.GetEnvironmentVariable("LOT3_SCENES"); _film = Environment.GetEnvironmentVariable("LOT3_FILM"); if (!string.IsNullOrEmpty(_film)) Directory.CreateDirectory(_film);
            bool every = Environment.GetEnvironmentVariable("LOT3_ALL") == "1"; int made = _magic.Created;
            foreach (string asked in string.IsNullOrEmpty(only) ? Instants.Keys.ToArray() : only.Split(','))
            {
                bool small = asked.StartsWith("petit:"); var parts = asked.Substring(asked.IndexOf(':') + 1).Split('+'); string what = parts[0]; _magic.StageScale = small ? 0.65f : 1f; _magic.StageCards(parts.Skip(1).Select(CardId));
                Place(new Vector2(0f, 0f), what == "collet" ? new Vector2(3f, 0f) : what == "caillou" ? new Vector2(6.3f, 0f) : new Vector2(4.6f, 1.9f)); for (int i = 0; i < 30; i++) yield return null;
                float start = Time.time; int most = 0, taken = 0; _magic.Staged = () => _magic.Stage(what, At(0f, 0f), _along, Time.time - start, null); var when = Instants[what];
                for (int n = 0; n < 135; n++)
                {
                    float t = Time.time - start;
                    if (what == "glisse" && t < 0.62f) { float x = t * 10f; _world.Players[0].Teleport(At(x, 0.9f * Mathf.Sin(x * 0.75f) * (Vector3.Dot(new Vector3(_along.z, 0f, -_along.x), _side) > 0f ? 1f : -1f))); }
                    if (what == "sosie" && t > 0.1f && t < 0.2f) _world.Players[0].Teleport(At(0.6f, -1.2f));
                    if (what == "retardataire" && n == 0) _world.Players[0].Teleport(At(6.4f, -0.4f));
                    yield return null; most = Mathf.Max(most, _magic.Drawn); float now = Time.time - start;
                    if (string.IsNullOrEmpty(_film)) continue; string file = asked.Replace(':', '-');
                    if (every) { if (n % 3 == 0) Shoot($"{file}-{n / 3:00}"); } else for (int i = 0; i < when.Length; i++) if (taken == i && now >= when[i] - 0.001f) { taken++; Shoot($"{file}-{i}"); break; }
                }
                _magic.Staged = null; Assert.Greater(most, 2, asked + ": drawn"); Debug.Log($"[Lot3] {asked}: {most} shapes at most");
                for (int i = 0; i < 400 && (_magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                Assert.AreEqual(0, _magic.Drawn, asked + ": nothing left"); Assert.AreEqual(0, _magic.Moments, asked + ": no moment left");
            }
            _magic.StageScale = 1f; Assert.AreEqual(made, _magic.Created, "nothing made while playing");
            yield return Unload();
        }

        static readonly string[] Spells = { "SPELL_ICE_SNARE", "SPELL_SLIDER", "SPELL_WIND_SHIFT", "SPELL_SHADOW_DOUBLE", "SPELL_MOVE_OUT", "SPELL_SURF", "SPELL_SHADOW_LATE", "SPELL_ROLL" };

        /// <summary>The same eight, cast with their real rules: each is drawn, then gone. LOT3_FILM: an image every 0.15 s ("vrai-&lt;spell>-nn").</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Real_IsDrawn_AndGivesEverythingBack()
        {
            yield return Begin(); _film = Environment.GetEnvironmentVariable("LOT3_FILM"); if (!string.IsNullOrEmpty(_film)) Directory.CreateDirectory(_film);
            string only = Environment.GetEnvironmentVariable("LOT3_SCENES"); int made = _magic.Created; var bad = new List<string>();
            foreach (string id in Spells)
            {
                if (!string.IsNullOrEmpty(only) && only.Contains("SPELL_") && !only.Contains(id)) continue;
                var spell = KitCatalog.Spells().FirstOrDefault(x => x.id == id); Assert.IsNotNull(spell, id);
                Place(new Vector2(0f, 0f), new Vector2(id == "SPELL_ICE_SNARE" ? 3f : 4.6f, id == "SPELL_ICE_SNARE" ? 0f : 0.6f)); _world.Players[0].Kit.SetSpell(0, spell); for (int i = 0; i < 40; i++) yield return null;
                if (id == "SPELL_SHADOW_LATE") { _hands[0].Move = Flat(_along + _side * 0.5f); for (int i = 0; i < 40; i++) yield return null; }
                _hands[0].Aim = Flat(_along); _hands[0].Slot = 0; _hands[0].Hold = true; int most = 0;
                for (int n = 0; n < 210; n++)
                {
                    if (n == 40) _hands[0].Hold = false;
                    if (id == "SPELL_SLIDER" && n == 45) { _hands[0].Move = Vector2.zero; _hands[0].Strike = true; }
                    if (id == "SPELL_MOVE_OUT" && n == 75) _hands[0].Slot = 0; // thrown
                    if (id == "SPELL_SHADOW_DOUBLE" || id == "SPELL_SHADOW_LATE") { _hands[0].Move = n > 20 && n < 60 ? Flat(_along + _side * 0.5f) : Vector2.zero; if (n == 75) _hands[0].Strike = true; }
                    if (id == "SPELL_ICE_SNARE" && n == 50) _hands[1].Move = Flat(_along); else if (n == 110) _hands[1].Move = Vector2.zero;
                    yield return null; most = Mathf.Max(most, _magic.Drawn); if (!string.IsNullOrEmpty(_film) && n % 9 == 0) Shoot($"vrai-{id}-{n / 9:00}");
                }
                Debug.Log($"[Lot3] vrai {id}: {most} shapes at most"); if (most < 3) bad.Add(id + " not drawn");
                for (int i = 0; i < 900 && (_magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                if (_magic.Drawn > 0) bad.Add($"{id} leaves {_magic.Drawn} shapes");
            }
            if (_magic.Created != made) bad.Add("made while playing"); yield return Unload(); Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        /// <summary>Four players, the eight spells in turn with cards: drawing gives no work to the garbage collector.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator Drawing_AllocatesNothing()
        {
            yield return Begin(); var all = Spells.Select(id => KitCatalog.Spells().First(x => x.id == id)).ToArray(); var book = AugmentationRegistry.Discover();
            for (int i = 0; i < 4; i++) for (int s = 0; s < 3; s++) foreach (string n in i % 2 == 0 ? new[] { "charge", "division", "tete" } : new[] { "boomerang", "echo", "gros" }) { _world.Players[i].Kit.SetSpell(s, all[0]); _world.Players[i].Kit.Loadout(Carriers.Spell(s)).Acquire(Of(book, CardId(n))); }
            var at = new[] { new Vector2(0f, -1.2f), new Vector2(7f, -1.2f), new Vector2(0f, 1.2f), new Vector2(7f, 1.2f) };
            var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc"); recorder.FilterToCurrentThread(); recorder.enabled = true; var witness = new byte[64]; recorder.enabled = false; Assert.Greater(recorder.sampleBlockCount, 0, "the counter sees nothing"); GC.KeepAlive(witness);
            int bad = 0, blocks = 0, most = 0, turn = 0; float next = 0f;
            for (int i = 0; i < 1100; i++)
            {
                if (Time.time >= next) { next = Time.time + 0.7f; Place(at); for (int p = 0; p < 4; p++) { _world.Players[p].Kit.SetSpell(turn % 3, all[(turn * 4 + p + turn / 2) % 8]); _hands[p].Aim = Flat(p % 2 == 0 ? _along : -_along); _hands[p].Slot = turn % 3; } turn++; }
                yield return null; float dt = Time.deltaTime; recorder.enabled = true; _magic.Begin(_world, dt);
                for (int n = 0; n < _world.Projectiles.Count; n++) if (_world.Projectiles[n].Alive) _magic.Shot(_world.Projectiles[n]);
                for (int n = 0; n < _world.Zones.Count; n++) if (_world.Zones[n] != null && _world.Zones[n].Active) _magic.Zone(_world.Zones[n]);
                _magic.End(); recorder.enabled = false; most = Mathf.Max(most, _magic.Drawn); if (i >= 60 && recorder.sampleBlockCount > 0) { bad++; blocks += recorder.sampleBlockCount; }
            }
            Debug.Log($"[Lot3] allocations: {bad} images of 1040, {blocks} blocks, {most} shapes at most"); yield return Unload(); Assert.Greater(most, 20); Assert.AreEqual(0, bad);
        }

        static AugmentationDefinition Of(AugmentationRegistry book, string id) { Assert.IsTrue(book.TryGet(id, out var def), id); return def; }

        static string CardId(string n) => n == "fourche" ? "AUG_PROJ_MULTI" : n == "division" ? "AUG_PROJ_SPLIT" : n == "charge" ? "AUG_PROJ_EXPLODE" : n == "ricochet" ? "AUG_PROJ_BOUNCE" : n == "echo" ? "AUG_PRISM_ECHO" : n == "tete" ? "AUG_PROJ_SEEK" : n == "boomerang" ? "AUG_PROJ_BOOMERANG"
            : n == "gros" ? "AUG_PROJ_BIG" : n == "avalanche" ? "AUG_PROJ_AVALANCHE" : n == "semis" ? "AUG_PROJ_SOW" : n == "satellites" ? "AUG_PROJ_SATELLITES" : n == "laisse" ? "AUG_PROJ_LEASH" : n == "pluie" ? "AUG_PROJ_RAIN" : n == "fusion" ? "AUG_PROJ_FUSION" : throw new ArgumentException(n);
    }
}
