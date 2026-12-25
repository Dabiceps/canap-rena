using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// Each spell has its own gesture: shown at once, its phases follow those of the spell, the hand and the weapon come back, no gesture looks like
    /// another. The spells whose simulation is not here yet are played on a stand-in with their id.
    /// HERO_SPELLS = folder: one picture every other image, close at the angle of the game (j-) and cut out of the real picture 1920 x 1080 (r-).
    /// HERO_SPELLS_ONLY = ZIGZAG,WALL... keeps some.
    /// </summary>
    public sealed class HeroSpellTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;
        static string Folder => Environment.GetEnvironmentVariable("HERO_SPELLS");
        static readonly Vector3 From = new Vector3(13.5f, 1f, 7.4f); // then toward -X: 8 m are free

        [DefaultExecutionOrder(1000)]
        sealed class Eye : MonoBehaviour { public Action Look; void LateUpdate() => Look?.Invoke(); }

        /// <summary>What the player does: held until this image, pressed again at these, aiming there (degrees from the start) from each press on.</summary>
        sealed class Play
        {
            public string Id, Like, Note = "";
            public bool Back; // runs back as soon as it is cast: the ground in front of him goes
            public int Hold = 2, Images = 50;
            public (int at, float aim)[] Again = new (int, float)[0];
            public string[] Phases = { "Cast" };
        }

        static readonly Play[] Known =
        {
            new Play { Id = "FIREBALL" },
            new Play { Id = "POWDER_TRAIL", Hold = 40, Images = 74, Phases = new[] { "Cast", "Hold", "End" } },
            new Play { Id = "JET", Hold = 36, Images = 74, Phases = new[] { "Cast", "Hold", "End" } },
            new Play { Id = "SPLIT_SPIKE" },
            new Play { Id = "ICE_MIRROR" },
            new Play { Id = "ICE_BLOCK", Images = 74, Again = new[] { (30, 0f) }, Phases = new[] { "Cast", "Hold", "End" } },
            new Play { Id = "LIGHTNING" },
            new Play { Id = "RECALL", Images = 80, Again = new[] { (40, 0f) }, Phases = new[] { "Cast", "Act" } },
            new Play { Id = "ZIGZAG", Images = 100, Again = new[] { (16, 60f), (32, -50f), (48, 40f) }, Phases = new[] { "Cast", "Act", "Act", "Act" } },
            new Play { Id = "WAVE" },
            new Play { Id = "TORNADO" },
            new Play { Id = "WALL", Images = 96, Again = new[] { (46, 0f) }, Phases = new[] { "Cast", "Act" } },
            new Play { Id = "SHADOW_OPPOSITE" },
        };

        static readonly Play[] Third =
        {
            new Play { Id = "ICE_SNARE" },
            new Play { Id = "SLIDER" },
            new Play { Id = "WIND_SHIFT" },
            new Play { Id = "SHADOW_DOUBLE" },
            new Play { Id = "MOVE_OUT", Back = true, Images = 110, Again = new[] { (66, 0f) }, Phases = new[] { "Cast", "Hold", "Act" } },
            new Play { Id = "SURF", Hold = 44, Images = 80, Phases = new[] { "Cast", "Hold", "End" } },
            new Play { Id = "SURF", Note = "-seule", Hold = 90, Images = 110, Phases = new[] { "Cast", "Hold", "End" } }, // never let go: it stops by itself
            new Play { Id = "SHADOW_LATE" },
            new Play { Id = "ROLL", Hold = 66, Images = 96, Phases = new[] { "Cast", "Hold", "End" } },
        };

        Gamepad _pad;
        PlayerSimulation _hero;
        HeroMotion _motion;
        HeroWeapon _weapon;
        Transform _agent;
        Dictionary<string, Transform> _b;
        Eye _eye;
        Camera _lens;
        Texture2D _near;

        static IEnumerator Wait(int images) { for (int i = 0; i < images; i++) yield return null; }

        Vector2 Stick(Vector3 way)
        {
            Vector3 right = Camera.main.transform.right, up = Vector3.Cross(right, Vector3.up);
            return new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, up)).normalized;
        }

        IEnumerator Begin()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            _pad = pads[0];
            var world = GameplayWorldHost.Instance.World;
            _hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            _hero.Teleport(From);
            yield return new WaitForSeconds(2f);
            _agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == _hero).transform;
            _motion = _agent.GetComponentInChildren<HeroMotion>();
            _weapon = _motion.GetComponent<HeroWeapon>();
            _b = _agent.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            _eye = _motion.gameObject.AddComponent<Eye>();
            if (!string.IsNullOrEmpty(Folder)) { Directory.CreateDirectory(Folder); CanvasesToCamera(Camera.main); }
        }

        static bool HoleNear(GameplayWorld world)
        {
            for (int z = (int)From.z - 12; z <= (int)From.z + 12; z++) for (int x = (int)From.x - 14; x <= (int)From.x + 10; x++) if (world.Terrain.TemporaryAt(x, z) != CanapRena.Core.TemporaryKind.None) return true;
            return false;
        }

        static SpellDefinition Definition(Play play)
        {
            var own = KitCatalog.Spells().FirstOrDefault(s => s.id == "SPELL_" + play.Id);
            if (own != null) return own;
            var copy = Object.Instantiate(KitCatalog.Spells().First(s => s.id == (play.Like ?? "SPELL_FIREBALL")));
            copy.id = "SPELL_" + play.Id;
            return copy;
        }

        IEnumerator Each(IEnumerable<Play> plays, string model, bool runs)
        {
            string only = Environment.GetEnvironmentVariable("HERO_SPELLS_ONLY");
            if (!string.IsNullOrEmpty(only)) plays = plays.Where(p => only.Split(',').Contains(p.Id));
            yield return Begin();
            var problems = new List<string>();
            var ways = new Dictionary<string, Vector3[]>();
            Time.captureFramerate = 60;
            try
            {
                _hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model));
                bool both = HeroStance.BothHands(model);
                var world = GameplayWorldHost.Instance.World;
                foreach (var play in plays)
                {
                    string name = $"{play.Id}{play.Note}-{HeroStance.FileOf(model)}{(runs ? "-course" : "")}";
                    _hero.Kit.SetSpell(0, Definition(play));
                    for (int i = 0; i < 400 && HoleNear(world); i++) yield return null; // the hole of the spell before is not for this one
                    _hero.Respawn(From);
                    Set(_pad.rightStick, Stick(Vector3.left)); yield return Wait(40);
                    if (runs) { Set(_pad.leftStick, Stick(Vector3.left)); yield return Wait(12); }
                    int before = _hero.SpellsCast, cast = -1, shown = -1, image = 0, jumps = 0;
                    float low = 9f, worst = 0f; string what = "";
                    int carried = 0, up = 0; string fell = null;
                    var phases = new List<string>(); int phase = _motion.SpellPhases;
                    var hand = new List<Vector3>();
                    var last = new Quaternion[4]; var bones = new[] { _b["Hips"], _b["Chest"], _b["UpperLeg.L"], _b["UpperLeg.R"] };
                    _eye.Look = () =>
                    {
                        if (_hero.SpellsCast != before && cast < 0) cast = image;
                        if (cast >= 0 && shown < 0 && _motion.SpellWeight >= 0.95f) shown = image - cast;
                        if (_motion.SpellPhases != phase) { phase = _motion.SpellPhases; string now = _motion.SpellShown; if (now != null) phases.Add(now.Substring(now.IndexOf('/') + 1)); }
                        if (cast >= 0) hand.Add(Quaternion.Inverse(_agent.rotation) * (_b["Hand.L"].position - _agent.position));
                        low = Mathf.Min(low, Mathf.Min(_b["Toes.L"].position.y, _b["Toes.R"].position.y) - _agent.position.y);
                        for (int i = 0; i < 4; i++) { var turn = Quaternion.Inverse(_agent.rotation) * bones[i].rotation; float a = Quaternion.Angle(last[i], turn); if (image > 1 && a > worst) { worst = a; what = $"{bones[i].name} at {image}"; } last[i] = turn; } // his own movement, not the turn of the aim
                        if (_hero.State != PlayerLifeState.Alive) fell ??= $"{_hero.State} at {image}, {_hero.Position}";
                        if (world.Chunks.Any(c => c.OwnerId == _hero.Id && c.Phase == ChunkPhase.Carried)) { carried++; if (Mathf.Min(_b["Hand.L"].position.y, _b["Hand.R"].position.y) > _b["Head"].position.y) up++; }
                        if (_motion.SpellShown != null && _agent.position.y - _hero.Position.y > 1f) jumps++;
                    };
                    Press(_pad.leftShoulder);
                    var again = new Queue<(int at, float aim)>(play.Again);
                    int release = play.Hold;
                    for (; image < play.Images;)
                    {
                        yield return null;
                        image++;
                        if (!string.IsNullOrEmpty(Folder) && image % 2 == 1) Shoot($"{name}-{image:000}");
                        if (runs && play.Back && image == 6) Set(_pad.leftStick, Stick(Vector3.right));
                        if (image == 50) Set(_pad.leftStick, Vector2.zero); // the end of the street is near
                        if (image == release) Release(_pad.leftShoulder);
                        if (again.Count == 0) continue;
                        if (image == again.Peek().at - 2) Set(_pad.rightStick, Stick(Quaternion.AngleAxis(again.Peek().aim, Vector3.up) * Vector3.left));
                        if (image != again.Peek().at) continue;
                        again.Dequeue(); Press(_pad.leftShoulder); release = image + 2;
                    }
                    _eye.Look = null;
                    Set(_pad.leftStick, Vector2.zero);
                    yield return Wait(14);
                    float held = _weapon.Held, left = _motion.SpellWeight;
                    Debug.Log($"[HeroSpell] {name}: cast at {cast}, hand there {shown} image(s) later, phases {string.Join(" ", phases)}, toes at least {low * 100f:0.0} cm up, fastest turn {worst:0} deg an image ({what}){(carried > 0 ? $", carried {carried} image(s), both hands over the head {up}" : "")}, at the end: spell {left:0.00}, left hand on the weapon {held:0.00}");
                    if (fell != null) problems.Add($"{name}: he does not stay on the ground ({fell})");
                    if (play.Id == "MOVE_OUT" && (carried < 30 || up < carried - 14)) problems.Add($"{name}: the ground is carried {carried} images, with both hands over the head {up}"); // 0.15 s to lift it, 9 images
                    if (cast < 0) { problems.Add(name + ": not cast"); continue; }
                    if (shown < 0 || shown > 2) problems.Add($"{name}: the hand is there {shown} images after the cast");
                    int from = 0;
                    foreach (string p in play.Phases) { int at = phases.IndexOf(p, from); if (at < 0) { problems.Add($"{name}: no {p} in {string.Join(" ", phases)}"); break; } from = at + 1; }
                    if (left > 0f) problems.Add($"{name}: the hand is still out at the end ({_motion.SpellShown})");
                    if (both && model != WeaponModels.Bow && held < 0.8f) problems.Add($"{name}: the left hand is not back on the weapon ({held:0.00})");
                    if (low < -0.06f) problems.Add($"{name}: the toes go {-low * 100f:0} cm under the ground");
                    if (worst > 60f) // the thigh of a run that stops or lands does up to 54, as under the blows (HeroLegsTests)
                        problems.Add($"{name}: {what} turns {worst:0} deg in one image");
                    if (hand.Count >= 24) ways[play.Id] = hand.Take(24).ToArray();
                }
                if (!runs)
                    foreach (var a in ways)
                        foreach (var b in ways)
                            if (string.CompareOrdinal(a.Key, b.Key) < 0)
                            {
                                float apart = a.Value.Zip(b.Value, (x, y) => (x - y).magnitude).Average();
                                if (apart < 0.15f) problems.Add($"{a.Key} and {b.Key} look alike: the hands are {apart * 100f:0} cm apart");
                            }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [UnityTest, Timeout(600000)] public IEnumerator Known_Standing() => Each(Known, WeaponModels.Light, false);
        [UnityTest, Timeout(600000)] public IEnumerator Known_Running_BothHands() => Each(Known, WeaponModels.Heavy, true);
        [UnityTest, Timeout(600000)] public IEnumerator Third_Standing() => Each(Third, WeaponModels.Light, false);
        [UnityTest, Timeout(600000)] public IEnumerator Third_Running_BothHands() => Each(Third, WeaponModels.Spear, true);
        [UnityTest, Timeout(600000)] public IEnumerator Some_WithEachWeapon([ValueSource(nameof(Others))] string model)
            => Each(Known.Where(p => p.Id == "ZIGZAG" || p.Id == "WALL" || p.Id == "WAVE"), model, false);
        static readonly string[] Others = { WeaponModels.Dagger, WeaponModels.Spear, WeaponModels.Bow, WeaponModels.Crossbow, WeaponModels.Disc, WeaponModels.Heavy };

        void Shoot(string name)
        {
            const int Size = 240;
            var main = Camera.main;
            if (_lens == null)
            {
                _lens = new GameObject("Lens").AddComponent<Camera>();
                _lens.enabled = false;
                _lens.clearFlags = main.clearFlags; _lens.backgroundColor = main.backgroundColor; _lens.cullingMask = main.cullingMask;
                _near = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            }
            var centre = _agent.position + Vector3.up * 0.85f;
            _lens.fieldOfView = 8f;
            _lens.transform.position = centre - main.transform.forward * 20f;
            _lens.transform.LookAt(centre);
            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            _lens.targetTexture = rt; _lens.Render(); _lens.targetTexture = null;
            Save(rt, 0, 0, "j-" + name);
            RenderTexture.ReleaseTemporary(rt);
            // the true size on the screen of a player
            rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var was = main.targetTexture;
            main.targetTexture = rt; main.Render();
            var at = main.WorldToScreenPoint(centre);
            main.targetTexture = was;
            Save(rt, Mathf.Clamp((int)at.x - Size / 2, 0, 1920 - Size), Mathf.Clamp((int)at.y - Size / 2, 0, 1080 - Size), "r-" + name);
            RenderTexture.ReleaseTemporary(rt);
        }

        void Save(RenderTexture rt, int x, int y, string name)
        {
            RenderTexture.active = rt;
            _near.ReadPixels(new Rect(x, y, _near.width, _near.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), _near.EncodeToPNG());
        }
    }
}
