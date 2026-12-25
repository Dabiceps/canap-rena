using System;
using System.Collections;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The spells of the first lot of SORTS_V3 cast with a real pad, in the real scene with 4 players and the game camera: they start, they
    /// are drawn without error, the try mode changes a spell, L2 parries. SPELL_CAPTURE = folder: one picture per spell.
    /// </summary>
    public partial class SpellLotCaptureTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        protected override string CaptureFolder => Environment.GetEnvironmentVariable("SPELL_CAPTURE");

        [TearDown]
        public void Forget()
        {
            MatchSettings.Reset();
            Time.timeScale = 1f;
        }

        GameplayWorld _world;
        PlayerSimulation _hero;
        Gamepad _pad;
        Vector3 _spot, _along, _side;

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail(id);
            return null;
        }

        static IEnumerator Pause(float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;) yield return null;
        }

        /// <summary>A flat strip of floor, 10 m along the screen and 4 m wide, the nearest to the middle of the map.</summary>
        void FindRoom()
        {
            var cam = Camera.main.transform;
            float best = float.MaxValue;
            foreach (var stick in new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0.8f, 0.6f), new Vector2(-0.8f, 0.6f), new Vector2(0.8f, -0.6f), new Vector2(-0.8f, -0.6f) })
            {
                var d = CanapRena.Input.GroundMove.FromCamera(stick, cam.forward, cam.up);
                var along = new Vector3(d.x, 0f, d.y).normalized;
                var side = new Vector3(-along.z, 0f, along.x);
                var terrain = _world.Terrain;
                var middle = new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f);
                for (float x = 1.5f; x < terrain.Width; x += 0.5f)
                    for (float z = 1.5f; z < terrain.Depth; z += 0.5f)
                    {
                        if (!terrain.TryGetGroundHeight(x, z, out float y)) continue;
                        var from = new Vector3(x, y, z);
                        float far = (from + along * 4f - middle).magnitude;
                        int bad = 0;
                        for (float a = -1f; a <= 8f; a += 0.5f)
                            for (float b = -1.5f; b <= 1.5f; b += 0.5f)
                            {
                                var at = from + along * a + side * b;
                                bool free = terrain.TryGetGroundHeight(at.x, at.z, out float h) && Mathf.Abs(h - y) < 0.3f && !terrain.IsBlockedAt(at.x, at.z, y + 0.1f, y + 2f, out _);
                                if (!free) bad++;
                            }
                        far += bad * 100f;
                        if (far >= best) continue;
                        best = far; _spot = from; _along = along; _side = side; _stick = stick;
                    }
            }
            Debug.Log($"[SpellLot] strip {_spot} toward {_along}, score {best}");
            Assert.Less(best, 1000f, "no open strip on this map");
        }

        Vector2 _stick;

        IEnumerator Stage(string spell, params Vector2[] others)
        {
            Time.timeScale = 4f;
            yield return Until(() => _hero.SpellCooldown(0) <= 0f && _world.Projectiles.Count == 0 && _world.Walls.Count == 0 && _world.Tornadoes.Count == 0 && _world.Shadows.Count == 0, 20f);
            Time.timeScale = 1f;
            _hero.Kit.SetSpell(0, Spell(spell));
            int n = 0;
            foreach (var p in _world.Players)
            {
                if (p == _hero) continue;
                var at = n < others.Length ? others[n] : new Vector2(1f + n, 3f);
                p.Teleport(_spot + _along * at.x + _side * at.y);
                n++;
            }
            _hero.Teleport(_spot);
            Set(_pad.rightStick, _stick);
            yield return Pause(1.2f); // the camera settles on the four of them
            _hero.Teleport(_spot);
            Time.timeScale = 0.25f;
        }

        IEnumerator Tap(ButtonControl button) { Press(button); yield return null; yield return null; Release(button); yield return null; }

        /// <summary>The scene, four players, the hero with a light weapon and the pad, and a free strip of street.</summary>
        IEnumerator Open()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            _world = GameplayWorldHost.Instance.World;
            _hero = _world.GetPlayer(1);
            _pad = pads[0];
            Assert.AreEqual(4, _world.Players.Count);
            foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") _hero.Kit.SetWeapon(w);
            FindRoom();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EachSpellOfTheLot_InTheRealScene_FourPlayers()
        {
            yield return Open();
            var host = Object.FindFirstObjectByType<MatchHost>();

            yield return Stage("SPELL_SPLIT_SPIKE", new Vector2(3.5f, 0f), new Vector2(6.4f, -1f), new Vector2(6.6f, 1.2f));
            yield return Tap(_pad.leftShoulder);
            bool Shards() { foreach (var p in _world.Projectiles) if (p.Shard) return true; return false; }
            yield return Until(Shards, 10f);
            Assert.IsTrue(Shards(), "the spike breaks behind its target");
            yield return Pause(0.13f);
            yield return Shot("1-pic-fendu");

            yield return Stage("SPELL_WAVE", new Vector2(3.2f, 0.6f), new Vector2(5.5f, -0.8f), new Vector2(7f, 1f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Waves.Count > 0, 10f);
            Assert.Greater(_world.Waves.Count, 0);
            yield return Pause(0.28f);
            yield return Shot("2-vague");

            yield return Stage("SPELL_TORNADO", new Vector2(4.6f, 1.6f), new Vector2(6f, -1.4f), new Vector2(8f, 0.5f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Tornadoes.Count > 0, 10f);
            Assert.Greater(_world.Tornadoes.Count, 0);
            yield return Pause(0.6f);
            yield return Shot("3-tornade");

            yield return Stage("SPELL_ZIGZAG", new Vector2(4f, 0f), new Vector2(6.5f, 1.6f), new Vector2(8f, -1.5f));
            Vector2 up = new Vector2(_stick.x * 0.3f, 1f).normalized, down = new Vector2(_stick.x * 0.3f, -1f).normalized;
            Set(_pad.rightStick, new Vector2(_stick.x, 0.45f).normalized);
            yield return null; yield return null;
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Projectiles.Count > 0, 10f);
            Assert.IsTrue(_world.CanRecast(_hero, 0), "the button turns the bolt");
            yield return Pause(0.18f);
            Set(_pad.rightStick, down); yield return null; yield return null;
            yield return Tap(_pad.leftShoulder);
            yield return Pause(0.15f);
            Set(_pad.rightStick, _stick); yield return null; yield return null;
            yield return Tap(_pad.leftShoulder);
            yield return Pause(0.12f);
            yield return Shot("4-zigzag");

            yield return Stage("SPELL_WALL", new Vector2(3.6f, 0.3f), new Vector2(6f, -1f), new Vector2(7.5f, 1f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Walls.Count > 0, 10f);
            Assert.AreEqual(1, _world.Walls.Count);
            yield return Pause(0.5f);
            yield return Shot("5a-muraille-debout");
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Walls.Count > 0 && _world.Walls[0].Falling && _world.Walls[0].FallLeft < 0.22f, 10f);
            yield return Shot("5b-muraille-tombe");

            yield return Stage("SPELL_SHADOW_OPPOSITE", new Vector2(3.4f, 0f), new Vector2(7f, -1.5f), new Vector2(8f, 1.2f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Shadows.Count > 0, 10f);
            Assert.AreEqual(1, _world.Shadows.Count);
            yield return Pause(0.3f);
            yield return Shot("6a-vis-a-vis");
            float before = _world.Players[0].Health + _world.Players[2].Health + _world.Players[3].Health;
            yield return Tap(_pad.buttonWest);
            yield return Until(() => _world.Players[0].Health + _world.Players[2].Health + _world.Players[3].Health < before, 5f);
            yield return Shot("6b-vis-a-vis-frappe");

            yield return Stage("SPELL_LIGHTNING", new Vector2(4f, 0.8f), new Vector2(6.5f, 0f), new Vector2(8f, -1.5f));
            yield return Tap(_pad.leftShoulder);
            yield return Until(() => _world.Lines.Count > 0, 10f);
            Assert.AreEqual(1, _world.Lines.Count);
            yield return Shot("7-eclair-fil");

            // L2 is a parry button too
            Time.timeScale = 1f;
            yield return Pause(1f);
            Press(_pad.leftTrigger);
            yield return Until(() => _hero.IsParrying, 1f);
            Assert.IsTrue(_hero.IsParrying, "L2 parries");
            Release(_pad.leftTrigger);

#if UNITY_EDITOR
            // Try mode: off by default, F6 turns it on, F8 changes the spell of R1
            var kb = Keyboard.current;
            Assert.IsFalse(host.SpellTryMode, "a normal game has no try mode");
            var held = _hero.Kit.Spell(1);
            Press(kb.f8Key); yield return null; Release(kb.f8Key); yield return null;
            Assert.AreEqual(held, _hero.Kit.Spell(1), "off: the key does nothing");
            Press(kb.f6Key); yield return null; Release(kb.f6Key); yield return null;
            Press(kb.f8Key); yield return null; Release(kb.f8Key); yield return null;
            Assert.IsTrue(host.SpellTryMode);
            Assert.AreNotEqual(held, _hero.Kit.Spell(1));
            Press(kb.f11Key); yield return null; Release(kb.f11Key); yield return null;
            Assert.IsTrue(_hero.Kit.Loadout(Carrier.Strike).Instances.Count > 0, "Givre on the weapon");
#endif
            yield return Unload();
        }
    }
}
