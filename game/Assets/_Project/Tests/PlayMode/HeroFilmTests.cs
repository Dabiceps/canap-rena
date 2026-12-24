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
    /// Films the hero who runs and strikes with each weapon, for the eye: the camera of the game (g-), close at its angle (j-), from the side (p-),
    /// 30 images per second, and writes down every image (feet, speed, weights) in a csv. HERO_FILM = folder; without it, the test is skipped.
    /// HERO_FILM_ONLY = light,bow... keeps some weapons.
    /// </summary>
    public sealed class HeroFilmTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;
        static string Folder => Environment.GetEnvironmentVariable("HERO_FILM");
        static readonly Vector3 From = new Vector3(13.5f, 1f, 7.4f);
        const float Ground = 0.035f;

        [DefaultExecutionOrder(1000)]
        sealed class Eye : MonoBehaviour { public Action Look; void LateUpdate() => Look?.Invoke(); }

        Gamepad[] _pads;
        PlayerSimulation _hero;
        HeroMotion _motion;
        Transform _agent;
        Dictionary<string, Transform> _b;
        Camera _lens;
        Texture2D _wide, _near;
        string _name;
        int _image;
        StreamWriter _csv;
        readonly Vector3[] _toe = new Vector3[2];
        readonly List<float> _run = new List<float>(), _blow = new List<float>();

        void Read()
        {
            float floor = _agent.position.y;
            var at = new[] { _b["Toes.L"].position, _b["Toes.R"].position };
            var slide = new float[2];
            for (int i = 0; i < 2; i++)
            {
                bool down = Mathf.Max(at[i].y, _toe[i].y) - floor < Ground;
                slide[i] = down ? new Vector2(at[i].x - _toe[i].x, at[i].z - _toe[i].z).magnitude / Time.deltaTime : -1f;
                if (down && _image > 0 && slide[i] < 12f) (_motion.StrikeWeight > 0.5f ? _blow : _run).Add(slide[i]);
                _toe[i] = at[i];
            }
            var v = (_hero.Position - _hero.PreviousPosition) / Time.fixedDeltaTime; v.y = 0f;
            _csv.WriteLine(FormattableString.Invariant($"{_image};{_hero.Action};{_hero.ActionTime:0.00};{v.magnitude:0.0};{_motion.RunWeight:0.00};{_motion.StrikeWeight:0.00};{_motion.StepWeight:0.00};{_motion.DashWeight:0.00};{at[0].y - floor:0.00};{at[1].y - floor:0.00};{slide[0]:0.0};{slide[1]:0.0};{_b["Hips"].position.y - floor:0.00}"));
        }

        IEnumerator Go(int images)
        {
            for (int i = 0; i < images; i++) { yield return null; if (_image++ % 2 == 0) Shoot(); }
        }

        Vector2 Stick(Vector3 way)
        {
            Vector3 right = Camera.main.transform.right, up = Vector3.Cross(right, Vector3.up);
            return new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, up)).normalized;
        }

        [UnityTest, Timeout(600000)] public IEnumerator Film_Blades() => Film(HeroStance.Models.Take(4));
        [UnityTest, Timeout(600000)] public IEnumerator Film_Shots() => Film(HeroStance.Models.Skip(4));

        IEnumerator Film(IEnumerable<string> models)
        {
            if (string.IsNullOrEmpty(Folder)) Assert.Ignore("HERO_FILM is not set");
            string only = Environment.GetEnvironmentVariable("HERO_FILM_ONLY");
            models = models.Where(m => string.IsNullOrEmpty(only) || only.Split(',').Contains(HeroStance.FileOf(m))).ToArray();
            if (!models.Any()) Assert.Ignore("no weapon asked for here");
            Directory.CreateDirectory(Folder);
            _pads = new Gamepad[3];
            yield return StartMatch(ScenePath, _pads);
            var world = GameplayWorldHost.Instance.World;
            _hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(8f + i * 3f, 1f, 11.5f));
            _hero.Teleport(From);
            yield return new WaitForSeconds(2f);
            CanvasesToCamera(Camera.main);
            _agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == _hero).transform;
            _motion = _agent.GetComponentInChildren<HeroMotion>();
            _b = _agent.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var eye = _motion.gameObject.AddComponent<Eye>();
            var pad = _pads[0];
            Vector2 left = Stick(Vector3.left), right = Stick(Vector3.right), far = Stick(Vector3.forward);
            Time.captureFramerate = 60;
            try
            {
                foreach (string model in models)
                {
                    var weapon = KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model);
                    bool bow = weapon.kind == WeaponKind.Bow, disc = weapon.kind == WeaponKind.Disc, shot = weapon.kind != WeaponKind.Melee;
                    int cycle = Mathf.CeilToInt((weapon.startup + weapon.active + weapon.recovery) * 60f) + 2;
                    _hero.Kit.SetWeapon(weapon); _hero.Respawn(From);
                    _name = HeroStance.FileOf(model); _image = 0; _run.Clear(); _blow.Clear();
                    Set(pad.leftStick, left); yield return null; yield return null; Set(pad.leftStick, Vector2.zero);
                    for (int i = 0; i < 40; i++) yield return null;
                    _hero.Teleport(From); yield return null;
                    _csv = new StreamWriter(Path.Combine(Folder, _name + ".csv"));
                    _csv.WriteLine("image;action;time;speed;run;strike;step;dash;toeL;toeR;slideL;slideR;hips");
                    eye.Look = Read;
                    IEnumerator Blow(int after)
                    {
                        Press(pad.buttonWest); yield return Go(bow ? 46 : 3); Release(pad.buttonWest); yield return Go(after);
                    }
                    IEnumerator Fetch() // the disc comes back
                    {
                        if (!disc) yield break;
                        for (int i = 0; i < 90 && world.DiscOf(_hero.Id) != null && world.DiscOf(_hero.Id).Phase != DiscPhase.Planted; i++) yield return Go(1);
                        Press(pad.buttonWest); yield return Go(2); Release(pad.buttonWest);
                        for (int i = 0; i < 90 && world.DiscOf(_hero.Id) != null; i++) yield return Go(1);
                        yield return Go(14);
                    }
                    // starts, runs, strikes three times without letting go of the stick, runs on, stops
                    yield return Go(12);
                    Set(pad.leftStick, left); yield return Go(30);
                    if (model == WeaponModels.Dagger) { Press(pad.buttonWest); yield return Go(5 * cycle - 14); Release(pad.buttonWest); yield return Go(8); } // held: the whole chain
                    else for (int i = 0; i < (shot ? 1 : 3); i++) yield return Blow(cycle - 3);
                    yield return Go(14); Set(pad.leftStick, Vector2.zero); yield return Go(24); yield return Fetch();
                    // back the other way: one blow in the run, a half turn, one blow standing
                    _hero.Teleport(new Vector3(8.5f, 1f, 7.4f)); yield return null; yield return null;
                    Set(pad.leftStick, right); yield return Go(24); yield return Blow(cycle + 10); Set(pad.leftStick, left); yield return Go(18);
                    Set(pad.leftStick, Vector2.zero); yield return Go(20); yield return Fetch(); yield return Blow(cycle + 16); yield return Fetch();
                    // a blow asked for during a dash
                    _hero.Teleport(new Vector3(8.5f, 1f, 7.4f)); yield return null; yield return null;
                    Set(pad.leftStick, right); yield return Go(14); Press(pad.buttonSouth); yield return Go(3); Release(pad.buttonSouth); yield return Go(3);
                    yield return Blow(cycle + 8); Set(pad.leftStick, Vector2.zero); yield return Go(20); yield return Fetch();
                    if (shot)
                    {
                        // aims along the street while it goes back, then to the side
                        _hero.Teleport(new Vector3(8.5f, 1f, 7.4f)); yield return null;
                        Set(pad.rightStick, left); yield return null; Set(pad.leftStick, right); yield return Go(20); yield return Blow(cycle); yield return Fetch();
                        _hero.Teleport(new Vector3(12f, 1f, 6f)); yield return null;
                        Set(pad.rightStick, left); yield return null; Set(pad.leftStick, far); yield return Go(8); yield return Blow(6);
                        Set(pad.leftStick, Vector2.zero); yield return null; Set(pad.rightStick, Vector2.zero); yield return Go(12);
                        for (int i = 0; i < 200 && world.DiscOf(_hero.Id) != null; i++) { if (i == 60) Press(pad.buttonWest); if (i == 62) Release(pad.buttonWest); yield return null; }
                    }
                    eye.Look = null; _csv.Dispose();
                    string Say(List<float> v) => v.Count == 0 ? "-" : $"{v.Average():0.00} m/s, 95 % under {v.OrderBy(x => x).ElementAt((int)(v.Count * 0.95f)):0.0} ({v.Count})";
                    Debug.Log($"[HeroFilm] {_name}: {_image / 2} images; standing foot slides: run and guard {Say(_run)}, blow {Say(_blow)}");
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
        }

        void Shoot()
        {
            var main = Camera.main;
            if (_lens == null)
            {
                _lens = new GameObject("Lens").AddComponent<Camera>();
                _lens.enabled = false;
                _lens.clearFlags = main.clearFlags; _lens.backgroundColor = main.backgroundColor; _lens.cullingMask = main.cullingMask;
                _wide = new Texture2D(1280, 720, TextureFormat.RGB24, false); _near = new Texture2D(480, 480, TextureFormat.RGB24, false);
            }
            Take(main, _wide, "g");
            var centre = _agent.position + Vector3.up * 0.9f;
            foreach (bool game in new[] { true, false })
            {
                var back = game ? -main.transform.forward : (Vector3.back + Vector3.up * 0.3f).normalized;
                _lens.fieldOfView = 10.5f;
                _lens.transform.position = centre + back * (game ? 20f : 18f);
                _lens.transform.LookAt(centre);
                _lens.nearClipPlane = game ? 0.5f : 16f;
                Take(_lens, _near, game ? "j" : "p");
            }
        }

        void Take(Camera cam, Texture2D to, string view)
        {
            var rt = RenderTexture.GetTemporary(to.width, to.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var was = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = was;
            RenderTexture.active = rt;
            to.ReadPixels(new Rect(0, 0, to.width, to.height), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Folder, $"{view}-{_name}-{_image / 2:0000}.jpg"), to.EncodeToJPG(90));
        }
    }
}
