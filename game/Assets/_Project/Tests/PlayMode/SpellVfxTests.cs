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
    /// The real effects of the spells and of the passives (MagicView) in a real match with four players: drawn in place of the grey shapes, given back when over.
    /// VFX_FILM = folder: images of each scene, 30 a second, seen by the camera of the game. VFX_SCENES = names, separated by commas (all if empty). VFX_MAP = maps of Resources/Maps, separated by commas ("RUE" = the street).
    /// VFX_ZOOM = also a close image of each one, that many times bigger ("proche-..."). A scene can carry a card: "zigzag+fourche", "pic+division".
    /// VFX_PERF = file: cost of an image, effects on and grey shapes. VFX_STAGE = which of the second set (SecondSet), all if empty.
    /// </summary>
    public partial class SpellVfxTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        sealed class Scripted : PlayerCommandSource
        {
            public Vector2 Aim, Move;
            public int Slot = -1;
            public bool Strike;
            public override PlayerCommand ReadCommand()
            {
                var c = new PlayerCommand { Aim = Aim, Move = Move, Strike = Strike, Spell = Slot == 0, Spell2 = Slot == 1, Spell3 = Slot == 2 };
                Slot = -1; Strike = false;
                return c;
            }
        }

        readonly Scripted[] _hands = new Scripted[4];
        GameplayWorld _world;
        MagicView _magic;
        Vector3 _spot, _along, _side;
        string _film;
        int _image, _frame;
        string _where = "";
        float _zoom;
        Vector3 _look;

        protected override string CaptureFolder => null;

        [TearDown]
        public void Forget()
        {
            MatchSettings.Reset();
            MagicView.Active = true;
            GameOptions.ReducedFlashes = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        static SpellDefinition Spell(string id) => KitCatalog.Spells().First(s => s.id == id);

        static AugmentationDefinition Card(string id)
        {
            Assert.IsTrue(AugmentationRegistry.Discover().TryGet(id, out var def), id);
            return def;
        }

        IEnumerator Begin(string map = null)
        {
            AudioListener.volume = 0f;
            if (!string.IsNullOrEmpty(map)) MatchSettings.MapId = map;
            yield return StartMatch(ScenePath, new Gamepad[3]);
            _world = GameplayWorldHost.Instance.World;
            var round = Object.FindAnyObjectByType<MatchHost>().Round; // longer than a round: the edge of the map must not fall. A copy, the asset is not touched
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
                foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") _world.Players[i].Kit.SetWeapon(w);
            }
            var director = Object.FindAnyObjectByType<PresentationDirector>();
            _magic = ((PlaceholderView)typeof(PresentationDirector).GetField("_placeholders", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(director)).Magie;
            Place();
            yield return new WaitForSeconds(1.2f);
        }

        /// <summary>A flat strip of floor, 9 m along the screen and 4 m wide, the nearest to the middle of the map.</summary>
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
                        for (float a = -1f; a <= 8f; a += 0.5f)
                            for (float b = -1.5f; b <= 1.5f; b += 0.5f)
                            {
                                var at = from + along * a + side * b;
                                if (!terrain.TryGetGroundHeight(at.x, at.z, out float h) || Mathf.Abs(h - y) > 0.3f || terrain.IsBlockedAt(at.x, at.z, y + 0.1f, y + 2f, out _)) far += 100f;
                            }
                        if (far < best) { best = far; _spot = from; _along = along; _side = side; }
                    }
            }
            Debug.Log($"[Vfx] strip {_spot} toward {_along}, score {best}");
        }

        Vector3 At(float along, float side) => _spot + _along * along + _side * side;

        /// <summary>Everyone alive, whole and in their place: the caster on the left, the others along the strip.</summary>
        void Place(params Vector2[] at)
        {
            var usual = new[] { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(6.2f, 1.5f), new Vector2(7f, -1.4f) };
            for (int i = 0; i < 4; i++)
            {
                var v = i < at.Length ? at[i] : usual[i]; var p = _world.Players[i];
                p.Respawn(At(v.x, v.y)); p.Teleport(At(v.x, v.y));
                if (_hands[i] == null) continue;
                _hands[i].Aim = Flat(i == 0 ? _along : -_along); _hands[i].Move = Vector2.zero;
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        void Aim(int player, Vector3 d) => _hands[player].Aim = Flat(d.normalized);
        void Press(int player, int slot = 0) => _hands[player].Slot = slot;

        IEnumerator Film(string scene, float seconds)
        {
            for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--)
            {
                yield return null;
                if (_film == null || _frame++ % 2 != 0) continue;
                string name = _where + scene;
                File.WriteAllBytes(Path.Combine(_film, $"{name}-{_image:000}.jpg"), Picture(1920, 1080).EncodeToJPG(93));
                if (_zoom > 1f) File.WriteAllBytes(Path.Combine(_film, $"proche-{name}-{_image:000}.jpg"), Picture(1920, 1080, _zoom, _look).EncodeToJPG(93));
                _image++;
            }
        }

        static readonly Dictionary<string, string> CardNames = new Dictionary<string, string> { { "fourche", "AUG_PROJ_MULTI" }, { "division", "AUG_PROJ_SPLIT" }, { "charge", "AUG_PROJ_EXPLODE" },
            { "ricochet", "AUG_PROJ_BOUNCE" }, { "echo", "AUG_PRISM_ECHO" }, { "tete", "AUG_PROJ_SEEK" }, { "boomerang", "AUG_PROJ_BOOMERANG" }, { "gros", "AUG_PROJ_BIG" },
            { "avalanche", "AUG_PROJ_AVALANCHE" }, { "semis", "AUG_PROJ_SOW" }, { "satellites", "AUG_PROJ_SATELLITES" }, { "laisse", "AUG_PROJ_LEASH" }, { "pluie", "AUG_PROJ_RAIN" }, { "fusion", "AUG_PROJ_FUSION" } };

        IEnumerator Scene(string name)
        {
            _image = 0; _frame = 0;
            string full = name, card = null; int plus = name.IndexOf('+');
            if (plus > 0) { card = CardNames[name.Substring(plus + 1)]; name = name.Substring(0, plus); }
            _look = At(name == "gel" ? 3f : name.StartsWith("zigzag") ? 2.4f : name == "boule" ? 3.2f : 3.6f, 0f) + Vector3.up * 0.6f;
            float.TryParse(Environment.GetEnvironmentVariable("VFX_ZOOM"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _zoom);
            string spell = name == "boule" || name == "boule-calme" ? "SPELL_FIREBALL" : name == "eclair" ? "SPELL_LIGHTNING" : name.StartsWith("zigzag") ? "SPELL_ZIGZAG" : name == "pic" ? "SPELL_SPLIT_SPIKE" : name == "vague" ? "SPELL_WAVE"
                : name == "muraille" ? "SPELL_WALL" : name == "tornade" ? "SPELL_TORNADO" : name == "visavis" ? "SPELL_SHADOW_OPPOSITE" : name == "glacon" ? "SPELL_ICE_BLOCK" : name == "jet" ? "SPELL_JET" : null;
            if (spell != null) for (int i = 0; i < 4; i++) for (int s = 0; s < 3; s++) _world.Players[i].Kit.SetSpell(s, Spell(spell));
            if (card != null) Assert.IsTrue(_world.Players[0].Kit.Place(Card(card), Carrier.Spell1), full + ": the card is placed");
            Vector2[] at = name == "pic" ? new[] { new Vector2(0f, 0f), new Vector2(3.2f, 0f), new Vector2(6.0f, 1.1f), new Vector2(6.2f, -1.1f) } : name == "muraille" ? new[] { new Vector2(0f, 0f), new Vector2(3.9f, 0.2f), new Vector2(6.4f, 1.5f), new Vector2(7f, -1f) }
                : name == "visavis" ? new[] { new Vector2(0f, 0f), new Vector2(3.6f, 0.9f), new Vector2(6.6f, 1.4f), new Vector2(7.4f, -1.2f) } : name == "glacon" ? new[] { new Vector2(2.6f, 0f), new Vector2(4.4f, 0.5f), new Vector2(6.6f, 1.4f), new Vector2(7.2f, -1.4f) } : name == "jet" ? new[] { new Vector2(5.2f, 0f), new Vector2(7f, 0f), new Vector2(7.4f, 1.5f), new Vector2(7.6f, -1.4f) } : name == "gel" ? new[] { new Vector2(0f, 0f), new Vector2(3f, 0f), new Vector2(5.6f, 1.2f), new Vector2(6f, -1.4f) } : name == "passifs" || name == "passifs2" ? new[] { new Vector2(0.5f, 0f), new Vector2(3f, 0f), new Vector2(5.5f, 0f), new Vector2(8f, 0f) } : new Vector2[0];
            Place(at);
            _film = null;
            yield return Film(full, 1.3f); // the camera settles
            Place(at);
            _film = Environment.GetEnvironmentVariable("VFX_FILM");
            if (string.IsNullOrEmpty(_film)) _film = null; else Directory.CreateDirectory(_film);
            yield return Film(full, 0.1f);
            switch (name)
            {
                case "zigzag-vide": // nobody on its way: its own end
                    Place(new Vector2(0f, 0f), new Vector2(7.5f, 3f), new Vector2(8f, 3f), new Vector2(8f, -3f));
                    Aim(0, _along + _side * 0.6f); Press(0); yield return Film(full, 0.30f);
                    Aim(0, _along - _side * 1.2f); Press(0); yield return Film(full, 0.24f);
                    Aim(0, _along + _side * 0.4f); Press(0); yield return Film(full, 1.7f);
                    break;
                case "zigzag":
                    Aim(0, _along + _side * 0.8f); Press(0); yield return Film(full, 0.34f);
                    Aim(0, _along - _side * 1.1f); Press(0); yield return Film(full, 0.24f);
                    Aim(0, _along + _side * 0.5f); Press(0); yield return Film(full, 0.9f);
                    break;
                case "glacon":
                    Press(0); yield return Film(full, 0.6f);
                    Press(0); yield return Film(full, 1.9f);
                    break;
                case "muraille":
                    Press(0); yield return Film(full, 0.9f);
                    int cells = 0; for (int i = 0; i < _world.TemporarySlotCount; i++) if (_world.TryGetPillar(i, out _, out _, out _)) cells++;
                    Debug.Log($"[Vfx] wall: {cells} cells, distance {(_world.Walls.Count > 0 ? (_world.Walls[0].Center - _world.Players[0].Position).magnitude : 0f)}");
                    Press(0); yield return Film(full, 1.7f);
                    break;
                case "visavis":
                    Press(0); yield return Film(full, 0.7f);
                    _hands[0].Move = Flat(_side) * 0.8f; yield return Film(full, 0.25f);
                    _hands[0].Move = Vector2.zero; _hands[0].Strike = true; yield return Film(full, 0.9f);
                    _hands[1].Aim = Flat(_world.Shadows.Count > 0 ? (_world.Shadows[0].Position - _world.Players[1].Position).normalized : _along); _hands[1].Strike = true;
                    yield return Film(full, 0.8f);
                    break;
                case "passifs": case "passifs2":
                {
                    string[] cards = name == "passifs" ? new[] { "AUG_ELEM_FIRE", "AUG_ELEM_FROST", "AUG_ELEM_SHOCK", "AUG_ELEM_WATER" } : new string[0];
                    for (int i = 0; i < cards.Length; i++) _world.Players[i].Kit.Place(Card(cards[i]), Carrier.Strike);
                    var lay = typeof(GameplayWorld).GetMethod("LayPassive", BindingFlags.NonPublic | BindingFlags.Instance);
                    AugTag[] families = name == "passifs" ? new[] { AugTag.FIRE, AugTag.FROST, AugTag.SHOCK, AugTag.WATER } : new[] { AugTag.FROST, AugTag.STONE, AugTag.WIND, AugTag.SHADOW };
                    void Lay(int target, AugTag family) => lay.Invoke(_world, new object[] { _world.Players[(target + 1) % 4], _world.Players[target], family, false, _side, null });
                    for (int i = 0; i < 4; i++) Lay(i, families[i]);
                    if (name == "passifs2") { Lay(0, AugTag.FROST); yield return Film(full, 0.3f); Lay(0, AugTag.FROST); }
                    else { yield return Film(full, 0.3f); Lay(1, AugTag.FROST); }
                    yield return Film(full, 1.6f);
                    for (int i = 0; i < cards.Length; i++) _world.Players[i].Kit.Loadout(Carrier.Strike).Remove(Card(cards[i]));
                    break;
                }
                case "gel":
                {
                    var lay = typeof(GameplayWorld).GetMethod("LayPassive", BindingFlags.NonPublic | BindingFlags.Instance);
                    for (int n = 0; n < 3; n++) { lay.Invoke(_world, new object[] { _world.Players[0], _world.Players[1], AugTag.FROST, false, _along, null }); yield return Film(full, 0.12f); }
                    yield return Film(full, 2.6f);
                    break;
                }
                case "zones":
                    _world.Spawn(new SpawnRequest { OwnerId = 0, Kind = OffensiveKind.Explosion, Position = At(1.5f, 0f), Radius = 1.1f, Tags = AugTag.FIRE });
                    _world.Spawn(new SpawnRequest { OwnerId = 0, Kind = OffensiveKind.Explosion, Position = At(4.5f, 0f), Radius = 1.6f, Tags = AugTag.FROST });
                    yield return Film(full, 0.7f);
                    _world.Spawn(new SpawnRequest { OwnerId = 0, Kind = OffensiveKind.Explosion, Position = At(1.5f, 0f), Radius = 1.6f, Tags = AugTag.SHOCK });
                    _world.Spawn(new SpawnRequest { OwnerId = 0, Kind = OffensiveKind.Explosion, Position = At(4.5f, 0f), Radius = 2.2f, Tags = AugTag.FIRE });
                    yield return Film(full, 0.9f);
                    break;
                case "poudre": // the hollow charge alone, at its three radii
                    for (int i = 0; i < 3; i++) { _world.Spawn(new SpawnRequest { OwnerId = 0, Kind = OffensiveKind.Explosion, Position = At(1.2f + 2.6f * i, 0f), Radius = 1.5f + 0.3f * i, Tags = AugTag.EXPLO }); yield return Film(full, 0.6f); }
                    yield return Film(full, 1.0f);
                    break;
                case "tornade":
                    Press(0); yield return Film(full, 1.4f);
                    foreach (var w in _world.Tornadoes) w.Remaining = Mathf.Min(w.Remaining, 0.05f); // its end, in view
                    yield return Film(full, 1.6f);
                    break;
                default:
                    GameOptions.ReducedFlashes = name == "boule-calme";
                    Press(0);
                    yield return Film(full, name == "pic" ? 3.2f : name == "vague" ? 2.0f : 1.6f);
                    GameOptions.ReducedFlashes = false;
                    break;
            }
            _film = null;
            if (card != null) _world.Players[0].Kit.Loadout(Carrier.Spell1).Remove(Card(card));
            yield return Film(full, name == "visavis" || name == "muraille" ? 3.5f : 1.6f); // everything ends
        }

        static readonly string[] All = { "boule", "eclair", "zigzag", "pic", "vague", "muraille", "tornade", "visavis", "glacon", "jet", "passifs", "passifs2", "zones" };

        [UnityTest, Timeout(900000)]
        public IEnumerator EverySpell_IsDrawn_AndGivesEverythingBack()
        {
            string only = Environment.GetEnvironmentVariable("VFX_SCENES");
            string[] maps = (Environment.GetEnvironmentVariable("VFX_MAP") ?? "").Split(',');
            foreach (string map in maps)
            {
            _where = maps.Length > 1 ? map.ToLowerInvariant() + "-" : "";
            yield return Begin(map == "RUE" ? null : map);
            CanvasesToCamera(Camera.main);
            Time.captureFramerate = 60;
            Assert.IsTrue(_magic.Ready, "every shader is there");
            int made = _magic.Created;
            foreach (string scene in string.IsNullOrEmpty(only) ? All : only.Split(','))
            {
                int most = 0; var run = Scene(scene);
                while (run.MoveNext())
                {
                    if (run.Current is IEnumerator inner) while (inner.MoveNext()) { yield return inner.Current; most = Mathf.Max(most, _magic.Drawn); }
                    else yield return run.Current;
                }
                Debug.Log($"[Vfx] {scene}: {most} shapes at most");
                Assert.Greater(most, 2, scene + ": drawn");
                foreach (var p in _world.Projectiles) if (p.Speed <= 0f) p.Alive = false; // copies of a spell without speed never leave (rule, not drawing)
                for (int i = 0; i < 400 && (_magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                Assert.AreEqual(0, _magic.Drawn, scene + ": nothing left on screen");
                Assert.AreEqual(0, _magic.Moments, scene + ": no moment left");
                Assert.AreEqual(0, _magic.Motes, scene + ": no dust left");
            }
            Assert.AreEqual(made, _magic.Created, "nothing made while playing");
            yield return Unload();
            Forget();
            }
        }

        static Texture2D _tex;
        static Texture2D Picture(int w, int h, float zoom = 1f, Vector3 look = default)
        {
            var cam = Camera.main; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            if (zoom > 1f)
            {   // the same view, cut around a place: nothing turns, the drawing is the one of the game
                var p = cam.projectionMatrix; var at = p * cam.worldToCameraMatrix * new Vector4(look.x, look.y, look.z, 1f);
                cam.projectionMatrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f)) * Matrix4x4.Translate(new Vector3(-at.x / at.w, -at.y / at.w, 0f)) * p;
            }
            cam.Render();
            if (zoom > 1f) cam.ResetProjectionMatrix();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            if (_tex == null) _tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            return _tex;
        }

        /// <summary>The nude ball, each card alone, then the mixes of the board (docs/art/vfx/builds).</summary>
        static readonly string[] Mixes = { "", "division", "charge", "ricochet", "fourche", "echo", "tete", "boomerang", "gros",
            "division+ricochet+echo", "charge+gros+tete", "fourche+boomerang+charge", "division+gros+ricochet+tete", "fourche+echo+ricochet+charge", "boomerang+division+echo+gros+tete", "mur:ricochet", "mur:ricochet+charge+division", "pres:division", "pres:division+charge+boomerang", "pres:division+ricochet+tete", "pres:division+gros+echo+fourche",
            "avalanche", "semis", "satellites", "laisse", "pluie", "fusion", "division+ricochet+semis", "satellites+fourche+avalanche", "pluie+division+tete", "laisse+fusion+echo", "boomerang+echo+fusion", "pres:avalanche+division+semis", "pres:tete+division+charge" };

        /// <summary>The marks of the cards on the ball of fire: every mix is drawn, then gives everything back. VFX_FILM = images of each; VFX_MIX = these mixes only, separated by commas. "mur:" = thrown at the nearest wall, "pres:" = at someone close, to see what is born from it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Builds_AreSeenOnTheBall()
        {
            string only = Environment.GetEnvironmentVariable("VFX_MIX");
            yield return Begin(null);
            CanvasesToCamera(Camera.main);
            Time.captureFramerate = 60;
            var kit = _world.Players[0].Kit; kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            Vector2[] at = { new Vector2(0f, 0f), new Vector2(6.8f, 1.5f), new Vector2(7.6f, -1.6f), new Vector2(-0.8f, 2.2f) };
            var aimWall = _along;
            {   // the straight way to something solid, 3 to 5 m away
                float best = 99f;
                for (int a = 0; a < 72; a++)
                {
                    var d = Quaternion.Euler(0f, a * 5f, 0f) * Vector3.forward;
                    for (float r = 1f; r < 7f; r += 0.25f)
                    {
                        var q = At(3f, 0f) + d * r; if (!_world.Terrain.IsBlockedAt(q.x, q.z, _spot.y + 0.1f, _spot.y + 0.9f, out bool springs)) continue;
                        if (!springs) break;
                        if (Mathf.Abs(r - 4f) < best) { best = Mathf.Abs(r - 4f); aimWall = d; }
                        break;
                    }
                }
            }
            foreach (string asked in only == null ? Mixes : only.Split(','))
            {
                bool wall = asked.StartsWith("mur:"), near = asked.StartsWith("pres:"); string mix = asked.Substring(asked.IndexOf(':') + 1);
                at[0] = new Vector2(wall ? 3f : 0f, 0f); at[1] = near ? new Vector2(2.6f, 0f) : new Vector2(6.8f, 1.5f); var aim = wall ? aimWall : _along;
                Place(at); Aim(0, aim);
                _film = null; yield return Film("", 0.7f);
                Place(at); Aim(0, aim);
                var cards = mix.Length == 0 ? new AugmentationDefinition[0] : mix.Split('+').Select(n => Card(CardNames[n])).ToArray();
                foreach (var c in cards) kit.Loadout(Carrier.Spell1).Acquire(c); // whatever the number of places
                string film = Environment.GetEnvironmentVariable("VFX_FILM"); _film = string.IsNullOrEmpty(film) ? null : film; if (_film != null) Directory.CreateDirectory(_film);
                _image = _frame = 0; _zoom = 0f; int most = 0;
                Press(0);
                string called = (wall ? "mur-" : near ? "pres-" : "") + (mix.Length == 0 ? "nue" : mix); bool orbits = mix.Contains("satellites"), led = mix.Contains("laisse");
                float whole = wall || near ? 1.2f : orbits || mix.Contains("fusion") || mix.Contains("pluie") ? 1.5f : 0.8f, first = orbits ? 0.8f : led ? 0.2f : whole;
                for (int part = 0; part < 2 && (part == 0 || first < whole); part++)
                {   // satellites are sent by a second press, a leash is felt when the aim turns
                    if (part == 1 && orbits) Press(0);
                    if (part == 1 && led) Aim(0, Quaternion.Euler(0f, 35f, 0f) * aim);
                    var run = Film(called, part == 0 ? first : whole - first);
                    while (run.MoveNext()) { yield return run.Current; most = Mathf.Max(most, _magic.Drawn); }
                }
                _film = null;
                Assert.Greater(most, 2, mix + ": drawn");
                foreach (var c in cards) kit.Loadout(Carrier.Spell1).Remove(c);
                for (int i = 0; i < 400 && (i < 40 || _magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                Assert.AreEqual(0, _magic.Drawn, mix + ": nothing left on screen"); Assert.AreEqual(0, _magic.Moments, mix + ": no moment left");
            }
            yield return Unload();
        }

        /// <summary>VFX_PERF = file: cost of an image with 40 balls in flight, nude (as before the cards were seen) then with the cards, in turn three times.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Builds_FortyBalls()
        {
            yield return Begin(null);
            string file = Environment.GetEnvironmentVariable("VFX_PERF");
            var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false); cam.targetTexture = rt;
            var sw = new System.Diagnostics.Stopwatch();
            double Wait() { RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; double ms = sw.Elapsed.TotalMilliseconds; sw.Restart(); return ms; }
            var make = typeof(GameplayWorld).GetMethod("CreateProjectile", BindingFlags.NonPublic | BindingFlags.Instance); var carrier = typeof(GameplayWorld).GetField("_carrier", BindingFlags.NonPublic | BindingFlags.Instance);
            string[][] builds = { new string[0], new[] { "division", "charge", "ricochet", "tete" }, new[] { "fourche", "echo", "boomerang", "ricochet" }, new[] { "gros", "charge", "echo", "tete" }, new[] { "division", "boomerang", "fourche", "gros" } };
            for (int i = 0; i < 4; i++) _world.Players[i].Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            int missed = 0, most = 0;
            for (int pass = 0; pass < (string.IsNullOrEmpty(file) ? 2 : 6); pass++)
            {
                bool cards = pass % 2 == 1; var all = new List<double>(); int alive = 0, turn = 0;
                for (int i = 0; i < 4; i++) foreach (string n in builds[i + 1]) { var l = _world.Players[i].Kit.Loadout(Carrier.Spell1); if (cards) l.Acquire(Card(CardNames[n])); else l.Remove(Card(CardNames[n])); }
                foreach (var p in _world.Projectiles) p.Alive = false;
                for (int f = 0; f < 390; f++)
                {
                    if (f % 30 == 0) Place(new Vector2(0f, -1.2f), new Vector2(7f, -1.2f), new Vector2(0f, 1.2f), new Vector2(7f, 1.2f));
                    int live = _world.Projectiles.Count(p => p.Alive);
                    for (; live < 40; live++, turn++)
                    {   // one in four leaves a hand, the others are born from it; over the heads: nobody is hurt, the sky is empty
                        int o = turn % 4; bool child = turn % 16 > 3; carrier.SetValue(_world, Carrier.Spell1);
                        var born = (ProjectileState)make.Invoke(_world, new object[] { o, At(3.5f, 0f), Quaternion.Euler(0f, turn * 67f, 0f) * Vector3.forward, AugTag.FIRE | AugTag.PROJ, child ? 1 : 0, 0f, 6f + turn % 5, child ? 0.16f : 0.25f, 0f, 5f }); if (child) born.Scale = born.ScaleToMother = 0.65f;
                        carrier.SetValue(_world, Carrier.None);
                    }
                    yield return null;
                    double ms = Wait(); if (f < 90) continue;
                    all.Add(ms); int n = 0; foreach (var p in _world.Projectiles) if (p.Alive) { n++; if (!_magic.Knows(p.Id)) missed++; }
                    alive += n; most = Mathf.Max(most, _magic.Drawn);
                }
                var sorted = all.OrderBy(v => v).ToList();
                string line = FormattableString.Invariant($"{(cards ? "avec cartes" : "nues")} | {alive / (float)all.Count:0} boules | moyenne {all.Average():0.00} ms | 95 % sous {sorted[(int)(all.Count * 0.95f)]:0.00} | pire {sorted[all.Count - 1]:0.0} | formes au plus {most}");
                Debug.Log("[Vfx] " + line); if (!string.IsNullOrEmpty(file)) File.AppendAllText(file, line + "\n");
                most = 0;
            }
            cam.targetTexture = null; rt.Release();
            yield return Unload();
            Assert.Less(missed, 200, "followed on the image after it is born, at the latest");
        }

        /// <summary>The effects of the second set, played without their rules (VFX_FILM to look at them): each one is drawn, then gives everything back.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator SecondSet_IsDrawn_AndGivesEverythingBack()
        {
            string maps = Environment.GetEnvironmentVariable("VFX_MAP"), stage = Environment.GetEnvironmentVariable("VFX_STAGE");
            foreach (string map in string.IsNullOrEmpty(maps) ? new[] { "RUE", "BARRAGE" } : maps.Split(','))
            {
                _where = map.ToLowerInvariant() + "-";
                yield return Begin(map == "RUE" ? null : map);
                CanvasesToCamera(Camera.main);
                Time.captureFramerate = 60;
                var path = new List<Vector3>(); // a tail, then a loop that closes on it
                for (int i = 0; i < 6; i++) path.Add(At(i * 0.4f, 0.2f * Mathf.Sin(i)));
                for (int i = 0; i <= 18; i++) { float a = Mathf.PI + i * Mathf.PI / 9f; path.Add(At(3.5f + 1.5f * Mathf.Cos(a), 1.3f * Mathf.Sin(a))); }
                foreach (string what in string.IsNullOrEmpty(stage) ? new[] { "miroir", "miroir-face", "reacteur", "retour", "poudre" } : stage.Split(','))
                {
                    Place(what == "reacteur" ? new Vector2(1f, 0f) : new Vector2(0f, -1.4f), new Vector2(3.6f, 0.2f)); _look = At(3f, 0f) + Vector3.up * 0.6f;
                    yield return Film("rien", 0.6f);
                    _image = _frame = 0; float.TryParse(Environment.GetEnvironmentVariable("VFX_ZOOM"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _zoom);
                    _film = Environment.GetEnvironmentVariable("VFX_FILM"); if (string.IsNullOrEmpty(_film)) _film = null; else Directory.CreateDirectory(_film);
                    float start = Time.time; int most = 0; _magic.Staged = () => { _magic.Stage(what, what.StartsWith("miroir") ? At(2f, 0f) : At(what == "reacteur" ? 1f : 0.6f, 0f), what == "miroir-face" ? (_side + _along * 0.25f).normalized : _along, Time.time - start, path); };
                    var film = Film(what, what.StartsWith("miroir") ? 4f : what == "poudre" ? 3f : 2.4f);
                    while (film.MoveNext()) { yield return film.Current; most = Mathf.Max(most, _magic.Drawn); }
                    _film = null; _magic.Staged = null;
                    Assert.Greater(most, 2, what + ": drawn");
                    for (int i = 0; i < 300 && (_magic.Drawn > 0 || _magic.Motes > 0); i++) yield return null;
                    Assert.AreEqual(0, _magic.Drawn, what + ": nothing left"); Assert.AreEqual(0, _magic.Moments, what + ": no moment left");
                }
                yield return Unload();
                Forget();
            }
        }

        /// <summary>The ice that breaks and the line that ends take over at once: between their first and last image, none is empty.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Ends_LeaveNoEmptyImage()
        {
            yield return Begin(null);
            CanvasesToCamera(Camera.main);
            Time.captureFramerate = 60;
            var holes = new List<string>();
            foreach (string scene in new[] { "gel", "zigzag", "zigzag-vide" })
            {
                var seen = new List<int>(); var run = Scene(scene);
                while (run.MoveNext())
                {
                    if (run.Current is IEnumerator inner) while (inner.MoveNext()) { yield return inner.Current; seen.Add(scene == "gel" ? _magic.Drawn : _magic.Lines); }
                    else yield return run.Current;
                }
                int first = seen.FindIndex(n => n > 0), last = seen.FindLastIndex(n => n > 0);
                Assert.Greater(last - first, 20, scene + ": seen");
                for (int i = first; i < last; i++) if (seen[i] == 0) holes.Add($"{scene}, image {i - first} of {last - first}");
            }
            yield return Unload();
            Assert.IsEmpty(holes);
        }

        /// <summary>The copies a card makes of a spell (Salve: two more in a fan; Fourche: three where it lands) carry no family: they are drawn as the spell they come from, never left grey.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Copies_OfEverySpell_AreDrawn()
        {
            string film = Environment.GetEnvironmentVariable("VFX_FILM"); bool shoot = !string.IsNullOrEmpty(film); // close images of every copy, if asked
            if (shoot) Directory.CreateDirectory(film);
            string[] maps = shoot ? (Environment.GetEnvironmentVariable("VFX_MAP") ?? "RUE").Split(',') : new[] { "RUE" };
            string[] spells = { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_ZIGZAG", "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_WALL", "SPELL_TORNADO", "SPELL_SHADOW_OPPOSITE" };
            var bad = new List<string>(); int straight = 0;
            foreach (string map in maps)
            {
            yield return Begin(map == "RUE" ? null : map);
            if (shoot) Time.captureFramerate = 60;
            foreach (string id in new[] { "AUG_PROJ_MULTI", "AUG_PROJ_SPLIT" })
                foreach (string spell in spells)
                {
                    var kit = _world.Players[0].Kit; kit.SetSpell(0, Spell(spell)); kit.Place(Card(id), Carrier.Spell1);
                    Place(new Vector2(0f, 0f), new Vector2(2.6f, 0f)); _world.Players[1].Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
                    yield return new WaitForSeconds(0.15f);
                    Press(0);
                    var seen = new HashSet<int>(); var fresh = new HashSet<int>(); float end = Time.time + 1.9f; bool again = false; int turn = 0;
                    while (Time.time < end)
                    {
                        if (!again && Time.time > end - 1.3f) { again = true; if (spell == "SPELL_WALL") Press(0); if (spell == "SPELL_SHADOW_OPPOSITE") _hands[0].Strike = true; }
                        yield return null;
                        foreach (var p in _world.Projectiles)
                            if (p.Alive && p.Generation > 0 && Carriers.IsSpell(p.Carrier) && seen.Add(p.Id)) fresh.Add(p.Id);
                        yield return null;
                        foreach (var p in _world.Projectiles) if (p.Alive && fresh.Contains(p.Id) && !_magic.Knows(p.Id)) bad.Add(spell + " with " + id);
                        if (shoot && turn++ % 2 == 0) File.WriteAllBytes(Path.Combine(film, $"copie-{map}-{spell}-{id}-{turn / 2:000}.jpg".ToLowerInvariant()), Picture(1280, 720, 2.4f, At(2.6f, 0f)).EncodeToJPG(92));
                    }
                    float still = _world.Projectiles.Count(p => p.Alive && p.Generation > 0 && p.Speed <= 0f);
                    Debug.Log($"[Vfx] copies {spell} + {id}: {seen.Count} seen, {still} standing still at the end"); straight += seen.Count;
                    kit.Loadout(Carrier.Spell1).Remove(Card(id));
                    foreach (var p in _world.Projectiles) p.Alive = false;
                }
            yield return Unload();
            Forget();
            }
            Assert.Greater(straight, 8, "the cards did make copies"); Assert.IsEmpty(bad);
        }

        /// <summary>Four players casting the eight spells in turn: drawing the effects gives no work to the garbage collector.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Drawing_AllocatesNothing()
        {
            yield return Begin(null);
            var at = new[] { new Vector2(0f, -1.2f), new Vector2(7f, -1.2f), new Vector2(0f, 1.2f), new Vector2(7f, 1.2f) };
            string[] spells = { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_ZIGZAG", "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_WALL", "SPELL_TORNADO", "SPELL_SHADOW_OPPOSITE" };
            for (int i = 0; i < 4; i++) for (int s = 0; s < 3; s++) // the marks of the cards too, on every slot
                foreach (string n in i % 2 == 0 ? new[] { "charge", "ricochet", "tete" } : new[] { "boomerang", "echo", "gros" }) { _world.Players[i].Kit.SetSpell(s, Spell(spells[0])); _world.Players[i].Kit.Loadout(Carriers.Spell(s)).Acquire(Card(CardNames[n])); }
            var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc"); recorder.FilterToCurrentThread();
            recorder.enabled = false; recorder.enabled = true; var witness = new byte[64]; recorder.enabled = false;
            Assert.Greater(recorder.sampleBlockCount, 0, "the counter sees nothing"); GC.KeepAlive(witness);
            int bad = 0, blocks = 0, most = 0, turn = 0; float next = 0f;
            for (int i = 0; i < 900; i++)
            {
                if (Time.time >= next)
                {
                    next = Time.time + 0.5f; Place(at);
                    for (int p = 0; p < 4; p++) { _world.Players[p].Kit.SetSpell(turn % 3, Spell(spells[(turn * 4 + p) % 8])); Aim(p, p % 2 == 0 ? _along : -_along); Press(p, turn % 3); }
                    turn++;
                }
                yield return null;
                float dt = Time.deltaTime;
                recorder.enabled = true;
                _magic.Begin(_world, dt);
                for (int n = 0; n < _world.Projectiles.Count; n++) if (_world.Projectiles[n].Alive) _magic.Shot(_world.Projectiles[n]);
                for (int n = 0; n < _world.Zones.Count; n++) if (_world.Zones[n] != null && _world.Zones[n].Active) _magic.Zone(_world.Zones[n]);
                _magic.End();
                recorder.enabled = false;
                most = Mathf.Max(most, _magic.Drawn);
                if (i >= 60 && recorder.sampleBlockCount > 0) { bad++; blocks += recorder.sampleBlockCount; }
            }
            Debug.Log($"[Vfx] allocations: {bad} images of 840, {blocks} blocks, {most} shapes at most");
            yield return Unload();
            Assert.Greater(most, 20); Assert.AreEqual(0, bad);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Perf_FourPlayers()
        {
            string file = Environment.GetEnvironmentVariable("VFX_PERF");
            if (string.IsNullOrEmpty(file)) yield break;
            yield return Begin(Environment.GetEnvironmentVariable("VFX_MAP"));
            var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            var sw = new System.Diagnostics.Stopwatch(); double script = 0;
            double Wait() { script = sw.Elapsed.TotalMilliseconds; RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; double ms = sw.Elapsed.TotalMilliseconds; sw.Restart(); return ms; }
            void Say(string line) { File.AppendAllText(file, line + "\n"); Debug.Log("[Perf] " + line); }
            Say($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceType}");
            var at = new[] { new Vector2(0f, -1.2f), new Vector2(7f, -1.2f), new Vector2(0f, 1.2f), new Vector2(7f, 1.2f) };
            string[] spells = { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_ZIGZAG", "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_WALL", "SPELL_TORNADO", "SPELL_SHADOW_OPPOSITE" };
            for (int i = 0; i < 90; i++) { yield return null; Wait(); }
            for (int pass = 0; pass < 6; pass++)
            {
                MagicView.Active = pass % 2 == 1;
                var all = new List<double>(); double cpu = 0; int turn = 0, most = 0, motes = 0; float next = 0f;
                for (int i = 0; i < 40; i++) { yield return null; Wait(); }
                while (all.Count < 900)
                {
                    if (Time.time >= next)
                    {   // four spells at once, twice a second, all of them in turn
                        next = Time.time + 0.5f;
                        Place(at);
                        for (int p = 0; p < 4; p++) { _world.Players[p].Kit.SetSpell(turn % 3, Spell(spells[(turn * 4 + p) % 8])); Aim(p, p % 2 == 0 ? _along : -_along); Press(p, turn % 3); }
                        turn++;
                    }
                    yield return null;
                    all.Add(Wait()); cpu += script; most = Mathf.Max(most, _magic.Drawn); motes = Mathf.Max(motes, _magic.Motes);
                }
                var sorted = all.OrderBy(v => v).ToList();
                Say(FormattableString.Invariant($"{(MagicView.Active ? "vrais effets" : "formes grises")} | 4 sorts lances ensemble toutes les 0,5 s | {all.Count} images | moyenne {all.Average():0.00} ms (dont {all.Average() - cpu / all.Count:0.00} d'attente de la carte graphique) | mediane {sorted[450]:0.00} | 95 % sous {sorted[855]:0.00} | pire {sorted[899]:0.0} | formes au plus {most}, particules {motes}"));
            }
            MagicView.Active = true;
            cam.targetTexture = null; rt.Release();
            yield return Unload();
        }
    }
}
