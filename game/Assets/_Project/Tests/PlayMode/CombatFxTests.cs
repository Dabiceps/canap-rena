using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The effects of the fight in a real match of four (CombatFx): when they start, what the options cut, that everything is given back.
    /// FX_VIDEO = folder: every image of a choreography, 60 a second, one folder per map (docs/art/vfx/combat/planches.sh makes the boards and the film).
    /// FX_MAPS = maps of the choreography (default RUE,DRAGON). FX_SCENES = only the scenes whose name contains one of these words.
    /// FX_PERF = file: cost of an image, effects drawn or not, and the work of CombatFx alone (counted in both); then blows and spells together.
    /// ENSEMBLE = folder: the seven weapons standing then running, the bow that turns, the disc thrown from above, three spells, then four players with blows, spells and a death (60 a second).
    /// </summary>
    public class CombatFxTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;

        sealed class Scripted : PlayerCommandSource
        {
            public PlayerCommand Next;
            public Vector2 Aim, Move;
            public override PlayerCommand ReadCommand()
            {
                var c = Next;
                c.Aim = Aim; c.Move = Move;
                Next = default;
                return c;
            }
        }

        readonly Scripted[] _hands = new Scripted[4];
        readonly List<GameplayEvent> _events = new List<GameplayEvent>();
        GameplayWorld _world;
        PlayerSimulation _hero, _foe;
        CombatFx _fx;
        Vector3 _spot, _along, _side;
        string _folder;
        int _image;
        RenderTexture _rt;
        Texture2D _tex;

        [TearDown]
        public void Forget()
        {
            MatchSettings.Reset();
            CombatFx.Shown = true;
            MagicView.Active = true;
            GameOptions.ReducedFlashes = false;
            GameOptions.Blood = true;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            if (_rt != null) { if (Camera.main != null) Camera.main.targetTexture = null; _rt.Release(); _rt = null; }
            _folder = null;
        }

        static SpellDefinition Spell(string id) => KitCatalog.Spells().First(s => s.id == id);
        static WeaponDefinition Weapon(string id) => KitCatalog.Weapons().First(w => w.id == id);

        IEnumerator Begin(string map)
        {
            MatchSettings.MapId = map;
            AudioListener.volume = 0f;
            GameOptions.Blood = true;
            GameOptions.ReducedFlashes = false;
            yield return StartMatch(ScenePath, new Gamepad[3]);
            var host = Object.FindAnyObjectByType<MatchHost>();
            _world = GameplayWorldHost.Instance.World;
            // longer than a round: the edge of the map must not fall. A copy: the asset is not touched.
            var field = typeof(RoundController).GetField("_tuning", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var calm = Object.Instantiate((RoundTuning)field.GetValue(host.Round));
            calm.suddenDeathStart = 100000f; calm.hardCapSeconds = 0f;
            field.SetValue(host.Round, calm);
            foreach (var agent in Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
            {
                int id = agent.Simulation.Id;
                _hands[id] = agent.gameObject.AddComponent<Scripted>();
                typeof(PlayerAgent).GetField("commandSource", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(agent, _hands[id]);
            }
            _fx = Object.FindAnyObjectByType<CombatFx>();
            Assert.IsNotNull(_fx);
            _events.Clear();
            GameplayWorldHost.Instance.GameplayEventRaised += e => _events.Add(e);
            _hero = _world.GetPlayer(1);
            _foe = _world.GetPlayer(0);
            FindRoom();
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A flat strip along the screen, the nearest to the middle of the map.</summary>
        void FindRoom()
        {
            var cam = Camera.main.transform;
            _along = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            _side = new Vector3(-_along.z, 0f, _along.x);
            var terrain = _world.Terrain;
            var middle = new Vector3(terrain.Width * 0.5f, 0f, terrain.Depth * 0.5f);
            float best = float.MaxValue;
            for (float x = 1.5f; x < terrain.Width; x += 0.5f)
                for (float z = 1.5f; z < terrain.Depth; z += 0.5f)
                {
                    if (!terrain.TryGetGroundHeight(x, z, out float y)) continue;
                    var from = new Vector3(x, y, z);
                    float far = new Vector2(from.x - middle.x, from.z - middle.z).magnitude;
                    for (float a = -3.5f; a <= 3.5f; a += 0.5f)
                        for (float b = -2f; b <= 2f; b += 0.5f)
                        {
                            var at = from + _along * a + _side * b;
                            if (!terrain.TryGetGroundHeight(at.x, at.z, out float h) || Mathf.Abs(h - y) > 0.05f || terrain.IsBlockedAt(at.x, at.z, y + 0.1f, y + 2f, out _)) far += 100f;
                        }
                    if (far < best) { best = far; _spot = from; }
                }
            if (MatchSettings.MapId == "RUE") _spot = new Vector3(12.5f, 1f, 7.6f); // the clear square of the street
            Debug.Log($"[Fx] room {_spot}, score {best}");
        }

        Vector3 At(float a, float b) => _spot + _along * a + _side * b;
        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z).normalized;

        /// <summary>Everybody alive in place: the hero, its target at <paramref name="gap"/>, the two others a little behind.</summary>
        IEnumerator Stage(string weapon, float gap, Vector3? way = null)
        {
            var dir = (way ?? _along).normalized;
            for (int i = 0; i < 4; i++) { _hands[i].Aim = _hands[i].Move = Vector2.zero; _hands[i].Next = default; }
            var hero = _spot - dir * (gap * 0.5f);
            _hero.Respawn(hero);
            _foe.Respawn(hero + dir * gap);
            _world.GetPlayer(2).Respawn(At(-2.7f, 1.2f));
            _world.GetPlayer(_foe.Id == 3 ? 0 : 3).Respawn(At(2.9f, 1.2f));
            _hero.Kit.SetWeapon(Weapon(weapon));
            _hands[1].Aim = Flat(dir);
            _hands[_foe.Id].Aim = Flat(-dir);
            int rate = Time.captureFramerate;
            if (rate > 0) Time.captureFramerate = 20; // nobody looks: fewer images
            yield return Wait(1.5f);
            Time.captureFramerate = rate;
            _hero.Teleport(hero);
            _foe.Teleport(hero + dir * gap);
            yield return Wait(0.12f);
            _events.Clear();
        }

        static IEnumerator Wait(float seconds) { for (float end = Time.time + seconds; Time.time < end;) yield return null; }

        // ---- pictures ----

        IEnumerator Film(string scene, int images)
        {
            string folder = Path.Combine(_folder, scene);
            Directory.CreateDirectory(folder);
            // FX_CROP: only 960 x 600 around the hero, quicker to write
            bool crop = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FX_CROP"));
            if (crop && _tex.width != 960) _tex = new Texture2D(960, 600, TextureFormat.RGB24, false);
            var middle = Camera.main.WorldToScreenPoint((_hero.Position + (scene.StartsWith("12") || scene.StartsWith("13") || scene.StartsWith("14") ? _hero.Position + _along * 1.6f : _foe.Position)) * 0.5f + Vector3.up * 0.7f);
            var area = crop ? new Rect(Mathf.Clamp(middle.x - 480, 0, 960), Mathf.Clamp(middle.y - 300, 0, 480), 960, 600) : new Rect(0, 0, 1920, 1080);
            for (int i = 0; i < images; i++)
            {
                yield return null; // the camera draws into the texture all along: here is the whole image that just ended
                RenderTexture.active = _rt;
                _tex.ReadPixels(area, 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, i.ToString("000") + ".jpg"), _tex.EncodeToJPG(93));
                _image++;
            }
        }

        bool Wanted(string scene)
        {
            string only = Environment.GetEnvironmentVariable("FX_SCENES");
            return string.IsNullOrEmpty(only) || only.Split(',').Any(scene.Contains);
        }

        void Weaken(PlayerSimulation p, float left)
            => typeof(PlayerSimulation).GetProperty("Health").SetValue(p, left);

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film_EveryEffect_FourPlayers()
        {
            string root = Environment.GetEnvironmentVariable("FX_VIDEO");
            if (string.IsNullOrEmpty(root)) yield break;
            string maps = Environment.GetEnvironmentVariable("FX_MAPS");
            foreach (string map in (string.IsNullOrEmpty(maps) ? "RUE,DRAGON" : maps).Split(','))
            {
                yield return Begin(map);
                _folder = Path.Combine(root, map.ToLowerInvariant());
                _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                _tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                CanvasesToCamera(Camera.main);
                Camera.main.targetTexture = _rt;
                Time.captureFramerate = 60;

                foreach (var (scene, weapon, gap, images) in new[] {
                    ("01-epee-legere", "WEAPON_LIGHT", 1.3f, 36), ("02-epee-lourde", "WEAPON_HEAVY", 1.5f, 60), ("03-dague", "WEAPON_DAGGER", 1.1f, 30), ("04-lance", "WEAPON_SPEAR", 2.0f, 42),
                    ("05-arc", "WEAPON_BOW", 4.6f, 84), ("06-arbalete", "WEAPON_CROSSBOW", 4.2f, 42), ("07-disque", "WEAPON_DISC", 3.6f, 60) })
                {
                    if (!Wanted(scene)) continue;
                    yield return Stage(weapon, gap);
                    _hands[1].Next.Strike = true;
                    if (weapon == "WEAPON_BOW") { for (int i = 0; i < 44; i++) { _hands[1].Next.Strike = i == 0; _hands[1].Next.StrikeHeld = true; yield return null; } }
                    yield return Film(scene, images);
                }
                if (Wanted("08-coup-profondeur"))
                {
                    yield return Stage("WEAPON_LIGHT", 1.3f, _side);
                    _hands[1].Next.Strike = true;
                    yield return Film("08-coup-profondeur", 36);
                }
                foreach (var (scene, weapon, gap) in new[] { ("09-mort", "WEAPON_LIGHT", 1.3f), ("10-mort-lourde", "WEAPON_HEAVY", 1.5f) })
                {
                    if (!Wanted(scene)) continue;
                    if (weapon == "WEAPON_HEAVY") _foe = _world.GetPlayer(3); // green: its colour is far from the blood
                    yield return Stage(weapon, gap);
                    Weaken(_foe, 1f);
                    _hands[1].Next.Strike = true;
                    yield return Film(scene, 96);
                    _foe = _world.GetPlayer(0);
                }
                if (Wanted("11-parade"))
                {
                    yield return Stage("WEAPON_LIGHT", 1.3f);
                    _hands[0].Next.Parry = true;
                    yield return null; yield return null;
                    _hands[1].Next.Strike = true;
                    yield return Film("11-parade", 40);
                }
                if (Wanted("12-dash"))
                {
                    yield return Stage("WEAPON_LIGHT", 2.6f, _side);
                    _hero.Teleport(At(-2.4f, -0.4f));
                    _hands[1].Aim = _hands[1].Move = Flat(_along);
                    _hands[1].Next.Dash = true;
                    yield return Film("12-dash", 40);
                }
                if (Wanted("13-pas"))
                {
                    yield return Stage("WEAPON_LIGHT", 2.6f, _side);
                    _hero.Teleport(At(-2.6f, -0.4f));
                    _hands[1].Aim = _hands[1].Move = Flat(_along);
                    yield return Film("13-pas", 48);
                }
                if (Wanted("14-chute") && TryLedge(out var ledge, out var out_))
                {
                    yield return Stage("WEAPON_LIGHT", 2.6f, _side);
                    _hero.Teleport(ledge - out_ * 0.5f);
                    _hands[1].Aim = _hands[1].Move = Flat(out_);
                    yield return Wait(0.02f);
                    yield return Film("14-chute", 60);
                }
                if (Wanted("15-melee-a-quatre"))
                {
                    yield return Stage("WEAPON_HEAVY", 1.4f);
                    _world.GetPlayer(2).Teleport(At(-0.3f, 1.5f)); _world.GetPlayer(3).Teleport(At(1.0f, 1.5f));
                    _world.GetPlayer(2).Kit.SetWeapon(Weapon("WEAPON_LIGHT")); _world.GetPlayer(3).Kit.SetWeapon(Weapon("WEAPON_DAGGER"));
                    _hands[2].Aim = Flat(_along); _hands[3].Aim = Flat(-_along);
                    yield return Wait(0.1f);
                    for (int k = 0; k < 4; k++)
                    {
                        for (int i = 0; i < 4; i++) _hands[i].Next.Strike = true;
                        yield return Film("15-melee-a-quatre/" + k, 26);
                    }
                }
                if (Wanted("16-flashs-reduits"))
                {
                    GameOptions.ReducedFlashes = true;
                    yield return Stage("WEAPON_HEAVY", 1.5f);
                    Weaken(_foe, 1f);
                    _hands[1].Next.Strike = true;
                    yield return Film("16-flashs-reduits", 50);
                    GameOptions.ReducedFlashes = false;
                }
                Camera.main.targetTexture = null;
                Time.captureFramerate = 0;
                yield return Unload();
                TearDownDevices();
            }
        }

        // ---- everything together ----

        Vector3 _lens;

        /// <summary>The picture of the game camera in 5120 x 2880, cut around a place that it follows softly: closer, same angle.</summary>
        IEnumerator Near(string scene, int images, Func<Vector3> centre, Action<int> play, Func<int, bool> over = null)
        {
            string folder = Path.Combine(_folder, scene);
            Directory.CreateDirectory(folder);
            for (int i = 0; i < images && (over == null || !over(i)); i++)
            {
                play?.Invoke(i);
                yield return null;
                _lens = i == 0 ? centre() : Vector3.Lerp(_lens, centre(), 0.12f * 60f / Time.captureFramerate);
                var at = Camera.main.WorldToScreenPoint(_lens + Vector3.up * 0.8f);
                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(Mathf.Clamp(at.x - _tex.width / 2, 0, _rt.width - _tex.width), Mathf.Clamp(at.y - _tex.height / 2, 0, _rt.height - _tex.height), _tex.width, _tex.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, i.ToString("000") + ".jpg"), _tex.EncodeToJPG(93));
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film_Ensemble()
        {
            _folder = Environment.GetEnvironmentVariable("ENSEMBLE");
            string folder = _folder;
            if (string.IsNullOrEmpty(folder)) yield break;
            yield return Begin("RUE");
            _folder = folder;
            _rt = new RenderTexture(5120, 2880, 24, RenderTextureFormat.ARGB32);
            _tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            Camera.main.targetTexture = _rt;
            Time.captureFramerate = 60;
            // each weapon: a blow standing, then it runs and strikes without stopping (the dagger is held down both times); then the blow on the run
            // filmed faster, so slower when shown at 60 a second
            foreach (var (scene, weapon, gap, slow, seconds) in new[] {
                ("1-epee-legere", "WEAPON_LIGHT", 1.3f, 3, 0.45f), ("2-epee-lourde", "WEAPON_HEAVY", 1.5f, 2, 1.0f), ("3-dague", "WEAPON_DAGGER", 2.8f, 3, 0.55f), ("4-lance", "WEAPON_SPEAR", 2.0f, 3, 0.55f),
                ("5-arc", "WEAPON_BOW", 3.4f, 3, 0.55f), ("6-arbalete", "WEAPON_CROSSBOW", 3.4f, 3, 0.42f), ("7-disque", "WEAPON_DISC", 3.2f, 3, 0.55f) })
            {
                if (!Wanted(scene)) continue;
                var w = Weapon(weapon);
                bool bow = w.kind == WeaponKind.Bow, disc = w.kind == WeaponKind.Disc, dagger = weapon == "WEAPON_DAGGER", shot = bow || disc || w.kind == WeaponKind.Crossbow;
                int hold = bow || dagger ? 46 : 0, blow = hold + Mathf.CeilToInt((w.startup + w.active + w.recovery) * 60f), touch = hold + Mathf.CeilToInt((w.startup + w.active) * 60f);
                foreach (bool slowed in new[] { false, true })
                {
                    Time.captureFramerate = 60;
                    yield return Stage(weapon, 2.6f);
                    _hero.Teleport(At(-3f, 0.7f)); _foe.Teleport(At(0.1f + gap, 0.7f)); // clear of the lamp
                    _world.GetPlayer(2).Teleport(At(1.2f, 2.4f)); _world.GetPlayer(3).Teleport(At(-1f, 2.4f));
                    _hands[1].Aim = Flat(_along);
                    yield return Wait(slowed ? 0.3f : 1.2f); // the camera settles
                    int run = -1, struck = -1, caught = 0;
                    bool called = false;
                    void Play(int i)
                    {
                        if (!slowed && run < 0)
                        {
                            if (i == 4) _hands[1].Next.Strike = true;
                            if (i >= 4 && i < 4 + hold) _hands[1].Next.StrikeHeld = true;
                            bool done = i > 4 + blow + 10;
                            if (disc)
                            {
                                var thrown = _world.DiscOf(1);
                                if (thrown != null && thrown.Phase == DiscPhase.Planted && !called) { called = true; _hands[1].Next.Strike = true; }
                                done = called && thrown == null && ++caught > 16;
                            }
                            if (!done) return;
                        }
                        if (run < 0) { run = i; _hands[1].Move = Flat(_along); }
                        bool there = shot || dagger ? i >= run + (bow ? 10 : 18) : Vector3.Dot(_hero.Position - _spot, _along) > -0.05f - 6f * w.moveSpeedFactor * w.startup;
                        if (struck < 0 && there) { struck = i; _hands[1].Next.Strike = true; }
                        if (struck < 0) return;
                        if (i < struck + hold) _hands[1].Next.StrikeHeld = true;
                        if (i >= struck + touch + 6) _hands[1].Move = Vector2.zero;
                    }
                    if (!slowed)
                    {
                        yield return Near(scene, 400, () => _hero.Position + _along * 0.7f, Play, i => struck >= 0 && i > struck + blow + 16);
                        Debug.Log($"[Fx] ensemble {scene}: runs at image {run}, strikes at {struck}, hits {_events.Count(e => e.Kind == GameplayEventKind.Hit)}");
                        continue;
                    }
                    int start = 0, before = bow ? 30 : 0;
                    for (; start < 200 && (struck < 0 || start < struck + before); start++) { Play(start); if (struck < 0 || start < struck + before) yield return null; }
                    Time.captureFramerate = 60 * slow;
                    int first = start;
                    yield return Near(scene + "-ralenti", Mathf.RoundToInt(seconds * 60f * slow), () => _hero.Position + _along * 0.7f, i => Play(first + i / slow));
                    Time.captureFramerate = 60;
                }
            }
            if (Wanted("a-arc-tourne"))
            {
                yield return Stage("WEAPON_BOW", 2.6f);
                _hero.Teleport(At(-0.5f, 0.3f)); _foe.Teleport(At(3.1f, 0.3f));
                _world.GetPlayer(2).Teleport(At(1.2f, 2.4f)); _world.GetPlayer(3).Teleport(At(-1f, 2.4f));
                _hands[1].Aim = Flat(-_along);
                yield return Wait(0.4f);
                yield return Near("a-arc-tourne", 104, () => _hero.Position + _along * 0.5f, i =>
                {
                    if (i == 6) _hands[1].Next.Strike = true;
                    if (i >= 6 && i < 72) _hands[1].Next.StrikeHeld = true;
                    _hands[1].Aim = Flat(Quaternion.AngleAxis(-180f * Mathf.Clamp01((i - 14) / 48f), Vector3.up) * -_along); // by the side of the camera
                });
            }
            _tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); // wider: the way of a disc and of a spell
            // thrown from a higher floor of the street, over the lower one
            if (Wanted("b-disque-haut"))
            {
                yield return Stage("WEAPON_DISC", 2.6f);
                Vector3 On(float a, float b) { _world.Terrain.TryGetGroundHeight(a, b, out float y); return new Vector3(a, y, b); }
                var top = On(18.6f, 6.6f);
                _hero.Respawn(top); _foe.Respawn(On(20.2f, 7.4f)); _world.GetPlayer(2).Respawn(On(20.2f, 5.8f)); _world.GetPlayer(3).Respawn(On(21.2f, 6.6f));
                foreach (var hand in _hands) hand.Aim = Flat(-_along);
                yield return Wait(1.6f);
                yield return Near("b-disque-haut", 90, () => top - _along * 3f + Vector3.down * 0.6f, i => { if (i == 6) _hands[1].Next.Strike = true; });
                var fallen = _world.DiscOf(1);
                Debug.Log($"[Fx] ensemble b-disque-haut: from {top}, disc {(fallen != null ? fallen.Phase + " at " + fallen.Position : "gone")}");
            }
            foreach (var (scene, spell, images) in new[] { ("d-gel", null, 140), ("e-zigzag", "SPELL_ZIGZAG", 90), ("f-pic", "SPELL_SPLIT_SPIKE", 140) })
            {
                if (!Wanted(scene)) continue;
                yield return Stage("WEAPON_LIGHT", 2.6f);
                if (spell != null) _hero.Kit.SetSpell(0, Spell(spell));
                _hero.Teleport(At(-2.6f, 0f)); _foe.Teleport(At(spell == null ? 0.4f : 0.9f, 0f));
                _world.GetPlayer(2).Teleport(At(3.2f, 1.1f)); _world.GetPlayer(3).Teleport(At(3.3f, -1.1f));
                yield return Wait(1.2f);
                var lay = typeof(GameplayWorld).GetMethod("LayPassive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                yield return Near(scene, images, () => At(spell == null ? 0f : 0.4f, 0f), i =>
                {
                    if (spell == null) { if (i == 4 || i == 11 || i == 18) lay.Invoke(_world, new object[] { _hero, _foe, AugTag.FROST, false, _along, null }); return; }
                    if (spell == "SPELL_ZIGZAG") // out, then two turns
                    {
                        _hands[1].Aim = Flat(i < 22 ? _along + _side * 0.8f : i < 37 ? _along - _side * 1.1f : _along + _side * 0.5f);
                        if (i == 24 || i == 38) _hands[1].Next.Spell = true;
                    }
                    if (i == 4) _hands[1].Next.Spell = true;
                });
            }
            if (Wanted("8-melee"))
            {
                string[] weapons = { "WEAPON_HEAVY", "WEAPON_SPEAR", "WEAPON_LIGHT", "WEAPON_BOW" };
                string[] spells = { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_WAVE", "SPELL_ZIGZAG" };
                float[] reach = { 1.5f, 2.2f, 1.3f, 3.6f };
                yield return Stage("WEAPON_SPEAR", 2.4f);
                Vector3[] from = { At(1.8f, -0.3f), At(-1.4f, -0.3f), At(-1.6f, 1.9f), At(2.6f, 1.9f) };
                for (int i = 0; i < 4; i++)
                {
                    var p = _world.GetPlayer(i);
                    p.Kit.SetWeapon(Weapon(weapons[i])); p.Kit.SetSpell(0, Spell(spells[i])); p.Teleport(from[i]);
                }
                yield return Wait(0.3f);
                int drawn = 0, blows = 0;
                _events.Clear();
                yield return Near("8-melee", 480, () => _spot + _side * 0.7f + (_hero.Position - _spot) * 0.25f, i =>
                {
                    for (int id = 0; id < 4; id++)
                    {
                        var me = _world.GetPlayer(id);
                        var other = _world.GetPlayer(id ^ 1);
                        if (other.State != PlayerLifeState.Alive) other = _world.GetPlayer(id == 1 ? 3 : 1);
                        if (me.State != PlayerLifeState.Alive) { _hands[id].Move = Vector2.zero; continue; }
                        if (!(id == 0 && i > 330)) Weaken(me, me.MaxHealth); // nobody dies before the end
                        else Weaken(me, 1f);
                        Vector3 to = other.Position - me.Position, home = from[id] - me.Position;
                        to.y = home.y = 0f;
                        _hands[id].Aim = Flat(to);
                        float d = to.magnitude;
                        _hands[id].Move = home.magnitude > 1.6f ? Flat(home) : d > reach[id] ? Flat(to) : d < reach[id] * 0.6f ? -Flat(to) : Vector2.zero;
                        int beat = (i + id * 17) % 100;
                        if (id != 3 && beat % 50 == 10 && d < reach[id] + 0.7f) { _hands[id].Next.Strike = true; blows++; }
                        if (id == 3 && beat == 10) { _hands[3].Next.Strike = true; drawn = i; blows++; }
                        if (id == 3 && drawn > 0 && i < drawn + 46) _hands[3].Next.StrikeHeld = true;
                        if (beat == (id == 3 ? 85 : 38)) _hands[id].Next.Spell = true;
                    }
                });
                Debug.Log($"[Fx] ensemble 8-melee: {blows} blows asked, {_events.Count(e => e.Kind == GameplayEventKind.Hit)} hits, spells {string.Join(" ", _world.Players.Select(p => p.SpellsCast))}, dead {_world.Players.Count(p => p.State == PlayerLifeState.Dead)}");
            }
            Camera.main.targetTexture = null;
            Time.captureFramerate = 0;
            yield return Unload();
        }

        void TearDownDevices() { foreach (var d in InputSystem.devices.ToArray()) InputSystem.RemoveDevice(d); }

        /// <summary>A border of the floor over the void, on the side the camera sees.</summary>
        bool TryLedge(out Vector3 ledge, out Vector3 way)
        {
            var t = _world.Terrain;
            float best = float.MaxValue;
            ledge = way = default;
            var toCamera = -Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                for (int x = 1; x < t.Width - 1; x++)
                    for (int z = 1; z < t.Depth - 1; z++)
                    {
                        var p = new Vector3(x + 0.5f, 0f, z + 0.5f);
                        if (!t.TryGetGroundHeight(p.x, p.z, out float y) || t.IsBlocked(x, z, y + 0.1f, y + 2f, out _)) continue;
                        var q = p + d;
                        var r = p + d * 2f;
                        if (t.TryGetGroundHeight(q.x, q.z, out _) || t.TryGetGroundHeight(r.x, r.z, out _)) continue;
                        p.y = y;
                        float score = (p - _spot).magnitude - 6f * Vector3.Dot(d, toCamera);
                        if (score < best) { best = score; ledge = p + d * 0.5f; way = d; }
                    }
            return best < float.MaxValue;
        }

        /// <summary>Every spell of the catalogue in a real match: cast, pressed again, with a foe in front and the effects on. It starts, and nothing is thrown.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator EverySpell_IsCast_WithoutError()
        {
            yield return Begin("RUE");
            Time.captureFramerate = 60;
            var problems = new List<string>();
            string now = "start";
            void Listen(string text, string trace, LogType type) { if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) problems.Add($"{now}: {text}"); }
            Application.logMessageReceived += Listen;
            LogAssert.ignoreFailingMessages = true; // told together at the end, with the name of the spell
            try
            {
                string shots = Environment.GetEnvironmentVariable("SPELL_SHOTS"); // folder: one image in four of the new spells
                foreach (var spell in KitCatalog.Spells())
                {
                    now = spell.id;
                    bool block = now == "SPELL_ICE_BLOCK", recall = now == "SPELL_RECALL", powder = now == "SPELL_POWDER_TRAIL", jet = now == "SPELL_JET", mirror = now == "SPELL_ICE_MIRROR";
                    yield return Stage("WEAPON_LIGHT", 2.4f);
                    _hero.Kit.SetSpell(0, spell);
                    if (mirror) _foe.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
                    if (recall) _hero.Teleport(At(-2.2f, 0f));
                    if (powder) _hero.Teleport(At(-1.8f, -0.9f));
                    int before = _hero.SpellsCast;
                    yield return Wait(0.1f);
                    bool film = !string.IsNullOrEmpty(shots) && (block || recall || powder || jet || mirror);
                    if (film)
                    {
                        if (_rt == null) { _rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32); _tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); }
                        Camera.main.targetTexture = _rt;
                        Directory.CreateDirectory(shots);
                    }
                    bool wasIce = false, wasOut = false;
                    for (int i = 0; i < 150; i++)
                    {
                        var hand = _hands[1];
                        if (i == 0) hand.Next.Spell = true;
                        if (jet && i < 24) hand.Next.SpellsHeld = 1;
                        if (powder && i < 80) { hand.Next.SpellsHeld = 1; hand.Move = Flat(Quaternion.AngleAxis(-360f * i / 80f, Vector3.up) * _along); }
                        if (powder && i == 80) hand.Move = Vector2.zero;
                        if (block && i == 27) { wasIce = _hero.IceBlock; hand.Next.Spell = true; } // 0.45 s
                        if (block && i == 33 && _hero.IceBlock) problems.Add(now + ": the second press at 0.45 s does not burst it");
                        if (recall && i >= 6 && i < 40) hand.Move = Flat(_along * 1f + _side * 0.5f);
                        if (recall && i == 40) { hand.Move = Vector2.zero; hand.Next.Spell = true; wasOut = (_hero.Position - At(-2.2f, 0f)).magnitude > 1.5f; }
                        if (recall && i == 50 && (_hero.Position - At(-2.2f, 0f)).magnitude > 0.6f) problems.Add(now + ": not back on the spark");
                        if (mirror && i == 20) _hands[0].Next.Spell = true;
                        if (!block && !recall && !powder && !jet && !mirror && i == 30) hand.Next.Spell = true; // a turn, a second time
                        yield return null;
                        if (i == 20 && _hero.SpellsCast == before) problems.Add(now + ": not cast");
                        if (film && i % 4 == 0)
                        {
                            var at = Camera.main.WorldToScreenPoint(_spot + Vector3.up * 0.5f);
                            RenderTexture.active = _rt;
                            _tex.ReadPixels(new Rect(Mathf.Clamp(at.x - 640, 0, 1280), Mathf.Clamp(at.y - 360, 0, 720), 1280, 720), 0, 0);
                            RenderTexture.active = null;
                            File.WriteAllBytes(Path.Combine(shots, $"{now}-{i / 4:00}.jpg"), _tex.EncodeToJPG(93));
                        }
                    }
                    if (film) Camera.main.targetTexture = null;
                    if (block && !wasIce) problems.Add(now + ": no ice at 0.45 s");
                    if (recall && !wasOut) problems.Add(now + ": it had not left the spark");
                    // then the caster is free: it walks and strikes
                    string state = $"{_hero.State}, {_hero.Action}, health {_hero.Health:0}";
                    if (_hero.State == PlayerLifeState.Alive)
                    {
                        // Demenagement has left a hole of 5 s in front of him, and nobody walks on a hole: he goes the other way
                        bool hole = now == "SPELL_MOVE_OUT";
                        _hero.Teleport(At(hole ? -1.6f : -1f, -0.5f)); _foe.Teleport(At(3f, 1.5f));
                        yield return Wait(0.3f);
                        var from = _hero.Position; int strike = _hero.CurrentStrikeId;
                        _hands[1].Move = Flat(hole ? -_along : _along);
                        yield return Wait(0.3f);
                        _hands[1].Move = Vector2.zero; _hands[1].Next.Strike = true;
                        yield return Wait(0.1f);
                        if ((_hero.Position - from).magnitude < 0.5f || _hero.CurrentStrikeId == strike) problems.Add($"{now}: the caster is stuck ({state}, then {_hero.State}, moved {(_hero.Position - from).magnitude:0.0} m)");
                    }
                    else problems.Add($"{now}: the caster is {state}");
                    Debug.Log($"[Spells] {now}{(spell.draftable ? "" : " (not drawn)")}: cast {_hero.SpellsCast - before}, hits {_events.Count(e => e.Kind == GameplayEventKind.Hit)}, {state}");
                }
                // the return never kills: a spark over the void, the ground gone under it, a wall on the way
                if (TryLedge(out var edge, out var over))
                    foreach (var (name, spark) in new[] { ("over the void", edge + over * 1.5f), ("far over the void", edge + over * 6f), ("behind the house", _spot + new Vector3(0f, 0f, 9f)) })
                    {
                        now = "SPELL_RECALL " + name;
                        yield return Stage("WEAPON_LIGHT", 2.4f);
                        _hero.Kit.SetSpell(0, Spell("SPELL_RECALL"));
                        _hero.Teleport(name[0] == 'b' ? _spot : edge - over * 1.2f);
                        yield return Wait(0.1f);
                        _hands[1].Next.Spell = true;
                        yield return Wait(0.2f);
                        if (_world.Recalls.Count == 0) { problems.Add(now + ": no spark"); continue; }
                        _world.Recalls[0].Spark = spark;
                        _hands[1].Next.Spell = true;
                        yield return Wait(1f);
                        Debug.Log($"[Spells] {now}: {_hero.State} at {_hero.Position}, spark {spark}");
                        if (_hero.State != PlayerLifeState.Alive) problems.Add($"{now}: {_hero.State}");
                    }
                else problems.Add("no ledge found");
            }
            finally { Application.logMessageReceived -= Listen; LogAssert.ignoreFailingMessages = false; Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems.Distinct().Take(12)));
        }

        // ---- rules ----

        [UnityTest, Timeout(300000)]
        public IEnumerator Blow_TrailBloodAndLights_FollowTheRules()
        {
            yield return Begin("RUE");
            Time.captureFramerate = 60;
            Assert.IsTrue(Resources.Load<Shader>("CombatFx").isSupported);

            // the trail: nothing from the press, something with the damage, nothing left after
            yield return Stage("WEAPON_HEAVY", 1.5f);
            _hands[1].Next.Strike = true;
            int during = 0;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                if (_hero.Action == PlayerAction.StrikeStartup) Assert.AreEqual(0, _fx.Trails.Length(1), "no trail during the preparation");
                during = Mathf.Max(during, _fx.Trails.Length(1));
            }
            Assert.Greater(during, 2, "the blade leaves its trail");
            Assert.AreEqual(0, _fx.Trails.Length(1), "and it is gone");
            Assert.IsTrue(_events.Any(e => e.Kind == GameplayEventKind.Hit), "it touched");
            Assert.Greater(_fx.Pool.Stains, 0, "blood on the ground");
            Assert.LessOrEqual(_fx.Pool.Stains, FxPool.StainMax);

            // everything dries and goes
            Time.captureFramerate = 0; Time.timeScale = 8f;
            yield return Until(() => _fx.Pool.Alive == 0, 10f);
            Time.timeScale = 1f; Time.captureFramerate = 60;
            Assert.AreEqual(0, _fx.Pool.Alive, "nothing stays for ever");

            // without blood and with reduced flashes: the blow is still drawn, no stain, no light
            GameOptions.Blood = false; GameOptions.ReducedFlashes = true;
            yield return Stage("WEAPON_HEAVY", 1.5f);
            _hands[1].Next.Strike = true;
            int most = 0, lit = 0;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                most = Mathf.Max(most, _fx.Pool.Alive);
                Assert.AreEqual(0, _fx.Pool.Stains, "no blood");
                lit += Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.name.StartsWith("FxLight") && l.enabled);
            }
            Assert.Greater(most, 5);
            Assert.AreEqual(0, lit, "reduced flashes: a blow lights nothing");
            GameOptions.Blood = true; GameOptions.ReducedFlashes = false;

            // a shot has its wake
            yield return Stage("WEAPON_CROSSBOW", 4.2f);
            _hands[1].Next.Strike = true;
            int shots = 0;
            for (int i = 0; i < 60; i++) { yield return null; shots = Mathf.Max(shots, _fx.Trails.ShotsFollowed); }
            Assert.AreEqual(1, shots);
            Assert.AreEqual(0, _fx.Trails.ShotsFollowed);
            yield return Unload();
        }

        [UnityTest]
        public IEnumerator FullPool_NeverAllocates_AndDropsTheRest()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            var root = new GameObject("pool").transform;
            var pool = new FxPool(root);
            for (int i = 0; i < 40; i++) pool.Burst(Vector3.zero, Color.red, 40, 3f, 0.1f, 5f);
            pool.Ring(Vector3.zero, Color.red, 2f, 5f);
            Assert.AreEqual(FxPool.AirCount + 1, pool.Alive, "a full pool drops the rest");
            pool.Tick(0.016f); pool.BeginDraw(cam); pool.EndDraw();
            Assert.That(() => { pool.Tick(0.016f); pool.BeginDraw(cam); pool.EndDraw(); pool.Burst(Vector3.zero, Color.red, 4, 3f, 0.1f, 1f); }, Is.Not.AllocatingGCMemory());
            for (int i = 0; i < 120; i++) pool.Tick(0.1f);
            Assert.AreEqual(0, pool.Alive);
            pool.Dispose();
            Object.Destroy(root.gameObject);
            Object.Destroy(cam.gameObject);
            yield return null;
        }

        // ---- cost ----

        [UnityTest, Timeout(600000)]
        public IEnumerator Perf_FourPlayersFighting()
        {
            string file = Environment.GetEnvironmentVariable("FX_PERF");
            if (string.IsNullOrEmpty(file)) yield break;
            yield return Begin("RUE");
            var cam = Camera.main;
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = _rt;
            var clock = new System.Diagnostics.Stopwatch();
            double Wait2() { RenderTexture.active = _rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; double ms = clock.Elapsed.TotalMilliseconds; clock.Restart(); return ms; }
            File.AppendAllText(file, $"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType}\n");
            yield return Stage("WEAPON_HEAVY", 1.4f);
            var weapons = new[] { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_DAGGER", "WEAPON_LIGHT" };
            var places = new[] { At(0.7f, 0f), At(-0.7f, 0f), At(-0.7f, 1.4f), At(0.7f, 1.4f) };
            string[] spells = { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_ZIGZAG", "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_WALL", "SPELL_TORNADO", "SPELL_SHADOW_OPPOSITE" };
            for (int pass = 0; pass < 8; pass++)
            {
                bool magic = pass >= 4; // the last four: each player also casts, eight spells in turn
                int turn = 0, cast = 0; float spellAt = float.MaxValue;
                CombatFx.Shown = pass % 2 == 1;
                MagicView.Active = !magic || CombatFx.Shown;
                var all = new List<double>();
                var work = new List<double>();
                using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "CombatFx.Work");
                using var programs = Unity.Profiling.ProfilerRecorder.StartNew(new Unity.Profiling.ProfilerCategory("Render"), "Shader.CreateGPUProgram");
                var slow = new List<string>(); string now = ""; int since = 0;
                int most = 0; float next = 0f, death = Time.time + 1f;
                for (int i = 0; i < 40; i++) { yield return null; Wait2(); }
                while (all.Count < 600)
                {
                    if (Time.time >= spellAt)
                    {
                        spellAt = float.MaxValue;
                        foreach (var hand in _hands) hand.Next.Spell = true; // on top of the blow
                    }
                    if (Time.time >= next)
                    {
                        next = Time.time + (magic ? 0.6f : 0.4f);
                        for (int i = 0; i < 4; i++) cast += _world.GetPlayer(i).SpellsCast;
                        for (int i = 0; i < 4; i++)
                        {
                            var p = _world.GetPlayer(i);
                            if (p.State != PlayerLifeState.Alive || p.Health < 40f) p.Respawn(places[i]); else p.Teleport(places[i]);
                            p.Kit.SetWeapon(Weapon(weapons[i]));
                            _hands[i].Aim = Flat(places[i ^ 1] - places[i]);
                            _hands[i].Next.Strike = true;
                            if (!magic) continue;
                            if (p.SpellCooldown(0) > 0f) p.Respawn(places[i]);
                            p.Kit.SetSpell(0, Spell(spells[(turn * 4 + i) % 8]));
                        }
                        now = magic ? string.Join(" ", Enumerable.Range(0, 4).Select(i => spells[(turn * 4 + i) % 8])) : "blows"; since = 0;
                        turn++;
                        if (magic) spellAt = Time.time + 0.15f;
                        if (Time.time >= death) { death = Time.time + 1.6f; Weaken(_foe, 1f); }
                    }
                    int collected = GC.CollectionCount(0);
                    yield return null;
                    all.Add(Wait2());
                    since++;
                    if (all[all.Count - 1] > 12.0) slow.Add(FormattableString.Invariant($"image {all.Count}: {all[all.Count - 1]:0.0} ms, {since} images after [{now}], shaders made {programs.LastValue / 1e6:0.0} ms, collections {GC.CollectionCount(0) - collected}")); // what a long image was doing
                    work.Add(recorder.LastValue / 1e6);
                    most = Mathf.Max(most, _fx.Pool.Alive);
                }
                string line = FormattableString.Invariant($"{(magic ? "coups et sorts" : "coups seuls")} | effets {(CombatFx.Shown ? "dessines" : "caches")} | {all.Count} images | moyenne {all.Average():0.00} ms | mediane {all.OrderBy(v => v).ElementAt(all.Count / 2):0.00} | 95 % sous {all.OrderBy(v => v).ElementAt((int)(all.Count * 0.95)):0.00} | pire {all.Max():0.0} | elements au plus {most} | calcul moyen {work.Average():0.000} ms, pire {work.Max():0.000}");
                File.AppendAllText(file, line + "\n");
                Debug.Log("[Perf] " + line);
                foreach (string l in slow) { File.AppendAllText(file, "    " + l + "\n"); Debug.Log("[Perf] " + l); }
                if (magic) Assert.Greater(cast, 0, "spells were cast");
            }
            MagicView.Active = true;
            cam.targetTexture = null;
            yield return Unload();
        }
    }
}
