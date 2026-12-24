using System;
using System.Collections;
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
    /// BUILDS.md : la planche. Douze boules de feu avec douze mélanges, lancées au même endroit, photographiées au même instant (1280 x 720, la vue du jeu
    /// resserrée sur le lieu du tir). BUILDS_BOARD = dossier de sortie (le test est ignoré sans lui). BUILDS_AT = instant en secondes après le tir (1,0 par défaut).
    /// BUILDS_ONLY = noms séparés par des virgules (tous par défaut).
    /// </summary>
    public class BuildsBoardTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        sealed class Scripted : PlayerCommandSource
        {
            public Vector2 Aim;
            public int Slot = -1;
            public override PlayerCommand ReadCommand()
            {
                var c = new PlayerCommand { Aim = Aim, Spell = Slot == 0 };
                Slot = -1;
                return c;
            }
        }

        static readonly (string name, string[] cards)[] Builds =
        {
            ("01-division-ricochet", new[] { "AUG_PROJ_SPLIT", "AUG_PROJ_BOUNCE" }),
            ("02-fourche-division", new[] { "AUG_PROJ_MULTI", "AUG_PROJ_SPLIT" }),
            ("03-echo-division-fourche", new[] { "AUG_PRISM_ECHO", "AUG_PROJ_SPLIT", "AUG_PROJ_MULTI" }),
            ("04-charge-division", new[] { "AUG_PROJ_EXPLODE", "AUG_PROJ_SPLIT" }),
            ("05-gros-calibre-fourche", new[] { "AUG_PROJ_BIG", "AUG_PROJ_MULTI" }),
            ("06-chercheuse-fourche-division", new[] { "AUG_PROJ_SEEK", "AUG_PROJ_MULTI", "AUG_PROJ_SPLIT" }),
            ("07-boomerang-fourche-charge", new[] { "AUG_PROJ_BOOMERANG", "AUG_PROJ_MULTI", "AUG_PROJ_EXPLODE" }),
            ("08-gros-division-charge-echo", new[] { "AUG_PROJ_BIG", "AUG_PROJ_SPLIT", "AUG_PROJ_EXPLODE", "AUG_PRISM_ECHO" }),
            ("09-ricochet-fourche-echo-charge-chercheuse", new[] { "AUG_PROJ_BOUNCE", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_EXPLODE", "AUG_PROJ_SEEK" }),
            ("10-division-echo-boomerang", new[] { "AUG_PROJ_SPLIT", "AUG_PRISM_ECHO", "AUG_PROJ_BOOMERANG" }),
            ("11-gros-echo-ricochet", new[] { "AUG_PROJ_BIG", "AUG_PRISM_ECHO", "AUG_PROJ_BOUNCE" }),
            ("12-fourche-chercheuse-charge-division-gros", new[] { "AUG_PROJ_MULTI", "AUG_PROJ_SEEK", "AUG_PROJ_EXPLODE", "AUG_PROJ_SPLIT", "AUG_PROJ_BIG" }),
        };

        protected override string CaptureFolder => null;
        readonly Scripted[] _hands = new Scripted[4];
        GameplayWorld _world;
        Vector3 _spot, _along, _side;

        [TearDown]
        public void Forget() { MatchSettings.Reset(); Time.captureFramerate = 0; Time.timeScale = 1f; }

        Vector3 At(float along, float side) => _spot + _along * along + _side * side;

        [UnityTest, Timeout(900000)]
        public IEnumerator TwelveFireballs_TwelveBuilds()
        {
            string folder = Environment.GetEnvironmentVariable("BUILDS_BOARD");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("BUILDS_BOARD is not set");
            Directory.CreateDirectory(folder);
            float at = 1f;
            float.TryParse(Environment.GetEnvironmentVariable("BUILDS_AT"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out at);
            if (at <= 0f) at = 1f;
            string only = Environment.GetEnvironmentVariable("BUILDS_ONLY");

            AudioListener.volume = 0f;
            yield return StartMatch(ScenePath, new Gamepad[3]);
            _world = GameplayWorldHost.Instance.World;
            var round = Object.FindAnyObjectByType<MatchHost>().Round;
            var field = typeof(RoundController).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance);
            var calm = Object.Instantiate((RoundTuning)field.GetValue(round));
            calm.suddenDeathStart = 100000f; calm.hardCapSeconds = 0f;
            field.SetValue(round, calm);
            FindRoom();
            var agents = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < 4; i++)
            {
                var agent = agents.First(a => a.Simulation == _world.Players[i]);
                _hands[i] = agent.gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(agent, _hands[i]);
                var fireball = KitCatalog.Spells().First(s => s.id == "SPELL_FIREBALL");
                _world.Players[i].Kit.SetSpell(0, fireball);
            }
            CanvasesToCamera(Camera.main);
            Time.captureFramerate = 60;
            Place();
            yield return new WaitForSeconds(1.2f);

            var registry = AugmentationRegistry.Discover();
            foreach (var (name, cards) in Builds)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(name)) continue;
                var host = Object.FindAnyObjectByType<MatchHost>();
                yield return Until(() => host.Round.Phase == RoundPhase.Active, 120f); // a round that ended: the draft runs by itself
                var kit = _world.Players[0].Kit;
                kit.ClearCards(Carrier.Spell1);
                foreach (var id in cards)
                {
                    Assert.IsTrue(registry.TryGet(id, out var def), id);
                    Assert.IsTrue(kit.Place(def, Carrier.Spell1), name + ": " + id + " takes a place");
                }
                _world.ClearProjectiles();
                Place();
                yield return new WaitForSeconds(0.8f); // the cooldown, the camera
                Place();
                _hands[0].Slot = 0;
                int frames = Mathf.RoundToInt(at * 60f);
                int most = 0;
                for (int f = 0; f < frames; f++) { yield return null; most = Mathf.Max(most, _world.Projectiles.Count); }
                var look = At(5.5f, 0f) + Vector3.up * 0.4f;
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), Picture(1280, 720, 1.9f, look).EncodeToPNG());
                int now = _world.Projectiles.Count;
                string line = $"{name}: {now} shots at {at:0.0} s, {most} at most";
                foreach (var p in _world.Projectiles) line += $" | g{p.Generation} s{p.Scale:0.00}";
                File.AppendAllText(Path.Combine(folder, "mesures.txt"), line + "\n");
                Debug.Log("[Builds] " + line);
                for (int f = 0; f < 30; f++) yield return null;
            }
            yield return Unload();
        }

        void FindRoom()
        {
            var cam = Camera.main.transform; var terrain = _world.Terrain; float best = float.MaxValue;
            var middle = new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f);
            foreach (var stick in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0.9f, 0.4f), new Vector2(-0.9f, 0.4f), new Vector2(0.8f, 0.6f), new Vector2(-0.8f, 0.6f) })
            {
                var d = CanapRena.Input.GroundMove.FromCamera(stick, cam.forward, cam.up); var along = new Vector3(d.x, 0f, d.y).normalized; var side = new Vector3(-along.z, 0f, along.x);
                for (float x = 1.5f; x < terrain.Width; x += 0.5f)
                    for (float z = 1.5f; z < terrain.Depth; z += 0.5f)
                    {
                        if (!terrain.TryGetGroundHeight(x, z, out float y)) continue;
                        var from = new Vector3(x, y, z); float far = (from + along * 4f - middle).magnitude;
                        for (float a = -1f; a <= 10f; a += 0.5f)
                            for (float b = -2.5f; b <= 2.5f; b += 0.5f)
                            {
                                var p = from + along * a + side * b;
                                if (!terrain.TryGetGroundHeight(p.x, p.z, out float h) || Mathf.Abs(h - y) > 0.3f || terrain.IsBlockedAt(p.x, p.z, y + 0.1f, y + 2f, out _)) far += 100f;
                            }
                        if (far < best) { best = far; _spot = from; _along = along; _side = side; }
                    }
            }
        }

        // The caster on the left, the three others far enough for the shot to end among them.
        void Place()
        {
            var at = new[] { new Vector2(0f, 0f), new Vector2(7.5f, 0f), new Vector2(8.2f, 2.4f), new Vector2(8.2f, -2.4f) };
            for (int i = 0; i < 4; i++)
            {
                var p = _world.Players[i];
                p.Stats.SetBase(StatIds.MaxHealth, 1000000f); // nobody dies: the round must not end under the shot
                p.Respawn(At(at[i].x, at[i].y)); p.Teleport(At(at[i].x, at[i].y));
                _hands[i].Aim = i == 0 ? new Vector2(_along.x, _along.z) : new Vector2(-_along.x, -_along.z);
            }
        }

        static Texture2D _tex;
        static Texture2D Picture(int w, int h, float zoom, Vector3 look)
        {
            var cam = Camera.main; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var p = cam.projectionMatrix; var at = p * cam.worldToCameraMatrix * new Vector4(look.x, look.y, look.z, 1f);
            cam.projectionMatrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f)) * Matrix4x4.Translate(new Vector3(-at.x / at.w, -at.y / at.w, 0f)) * p;
            cam.Render();
            cam.ResetProjectionMatrix();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            if (_tex == null) _tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            return _tex;
        }
    }
}
