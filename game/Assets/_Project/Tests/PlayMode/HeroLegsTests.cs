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
    /// The legs go with the rest of the body, whatever the weapon: a blow struck standing, running straight, stepping back and to the side, a run
    /// that looks elsewhere, the dagger that repeats, the bow that turns while it is drawn. Measured on what is shown, image by image: the twist
    /// between the hips and the shoulders, between the feet and the hips, the slide of a foot that stands, the jumps of the pose.
    /// HERO_LEGS = folder: one picture every other image (p- profile, j- game) and the numbers of every image.
    /// </summary>
    public sealed class HeroLegsTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;
        static string Folder => Environment.GetEnvironmentVariable("HERO_LEGS");
        const float Ground = 0.035f; // a toe under this stands (m)
        static readonly Vector3 From = new Vector3(13.5f, 1f, 7.4f); // then toward -X: the street is free

        [DefaultExecutionOrder(1000)]
        sealed class Eye : MonoBehaviour
        {
            public Action Look;
            void LateUpdate() => Look?.Invoke();
        }

        /// <summary>One image: angles in degrees from the way the player looks (+ = to his right), distances in metres.</summary>
        struct Shot
        {
            public float Hips, Shoulders, FootL, FootR, SlideL, SlideR, Jump, Bend, Over, Blade, Speed, Blow, Ahead;
            public bool DownL, DownR;
        }

        Gamepad[] _pads;
        PlayerSimulation _hero;
        HeroMotion _motion;
        Transform _agent;
        Dictionary<string, Transform> _b;
        Eye _eye;
        Camera _lens;
        Vector3 _side;
        Texture2D _texture;
        readonly List<Shot> _shots = new List<Shot>();
        Vector3 _toeL, _toeR, _was;
        Quaternion[] _last, _turned;
        static readonly string[] Watched = { "Hips", "Chest", "UpperLeg.L", "LowerLeg.L", "UpperLeg.R", "LowerLeg.R" };

        static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static float Across(Vector3 left, Vector3 right) => Yaw(Vector3.Cross(right - left, Vector3.up)); // looks along +Z, its right is +X

        void Read()
        {
            float look = _agent.eulerAngles.y;
            Vector3 toeL = _b["Toes.L"].position, toeR = _b["Toes.R"].position, hips = _b["Hips"].position, feet = (_b["Foot.L"].position + _b["Foot.R"].position) * 0.5f;
            float floor = _agent.position.y;
            var s = new Shot
            {
                Hips = Mathf.DeltaAngle(look, Across(_b["UpperLeg.L"].position, _b["UpperLeg.R"].position)),
                Shoulders = Mathf.DeltaAngle(look, Across(_b["Shoulder.L"].position, _b["Shoulder.R"].position)),
                FootL = Mathf.DeltaAngle(look, Yaw(toeL - _b["Foot.L"].position)), FootR = Mathf.DeltaAngle(look, Yaw(toeR - _b["Foot.R"].position)),
                Over = new Vector2(hips.x - feet.x, hips.z - feet.z).magnitude, Speed = new Vector2(_agent.position.x - _was.x, _agent.position.z - _was.z).magnitude / Time.deltaTime,
                Blow = _motion.StrikeWeight, Ahead = Vector3.Dot(toeL - toeR, _agent.forward),
            };
            var up = Quaternion.Inverse(_agent.rotation) * (_b["Neck"].position - hips);
            s.Bend = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
            var weapon = _motion.GetComponent<HeroWeapon>();
            var model = _b[HeroBody.WeaponBone].Find(weapon.Model);
            if (model != null) s.Blade = Mathf.DeltaAngle(look, Yaw(model.up));
            var turns = Watched.Select(n => _b[n].rotation).ToArray();
            if (_last != null)
            {
                s.DownL = Mathf.Max(toeL.y, _toeL.y) - floor < Ground; s.DownR = Mathf.Max(toeR.y, _toeR.y) - floor < Ground;
                if (s.DownL) s.SlideL = new Vector2(toeL.x - _toeL.x, toeL.z - _toeL.z).magnitude / Time.deltaTime;
                if (s.DownR) s.SlideR = new Vector2(toeR.x - _toeR.x, toeR.z - _toeR.z).magnitude / Time.deltaTime;
                var now = turns.Select((t, i) => t * Quaternion.Inverse(_last[i])).ToArray();
                // how much the turn of a bone changes from an image to the next: a movement, even fast, keeps going; a jump does not
                if (_turned != null) s.Jump = now.Select((t, i) => Quaternion.Angle(t, _turned[i])).Max();
                _turned = now;
            }
            _last = turns; _toeL = toeL; _toeR = toeR; _was = _agent.position;
            _shots.Add(s);
        }

        static IEnumerator Wait(int images) { for (int i = 0; i < images; i++) yield return null; }

        Vector2 Stick(Vector3 way)
        {
            Vector3 right = Camera.main.transform.right, up = Vector3.Cross(right, Vector3.up);
            return new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, up)).normalized;
        }

        IEnumerator Begin()
        {
            _pads = new Gamepad[3];
            yield return StartMatch(ScenePath, _pads);
            var world = GameplayWorldHost.Instance.World;
            _hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            _hero.Teleport(From);
            yield return new WaitForSeconds(2f);
            _agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == _hero).transform;
            _motion = _agent.GetComponentInChildren<HeroMotion>();
            _b = _agent.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            _eye = _motion.gameObject.AddComponent<Eye>();
        }

        /// <summary>The ways to go while looking along +X: 0 stands, else the angle from the look to the movement.</summary>
        static readonly (string name, float angle, bool moves)[] Ways = { ("arret", 0f, false), ("avant", 0f, true), ("recul", 180f, true), ("cote", 90f, true), ("biais", 135f, true) };

        /// <summary>Films a blow (or none) of this weapon. The images of the run before it are measured apart.</summary>
        IEnumerator Film(string model, string way, float angle, bool moves, string name, int images, Action<int> each, List<Shot> run, List<Shot> blow)
        {
            _eye.Look = null;
            _hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model));
            _hero.Respawn(From);
            Vector3 go = Vector3.left, look = Quaternion.AngleAxis(-angle, Vector3.up) * go;
            _side = Vector3.Cross(Vector3.up, look); // his right
            Set(_pads[0].rightStick, Stick(look)); yield return Wait(30);
            _hero.Teleport(From); yield return null;
            _last = _turned = null; _shots.Clear(); _eye.Look = Read; yield return null; // the first image has nothing before it
            if (moves) { Set(_pads[0].leftStick, Stick(go)); yield return Wait(40); }
            run?.AddRange(_shots.Skip(16)); // the start is over
            _shots.Clear();
            for (int i = 0; i < images; i++)
            {
                each?.Invoke(i);
                yield return null;
                if (!string.IsNullOrEmpty(Folder) && i % 2 == 0) Shoot($"{name}-{i / 2:00}");
            }
            blow.AddRange(_shots);
            if (!string.IsNullOrEmpty(Folder)) File.WriteAllLines(Path.Combine(Folder, name + ".csv"), new[] { "image;hips;shoulders;footL;footR;downL;downR;slideL;slideR;jump;bend;over;blade;speed;blow" }.Concat(_shots.Select((s, i) =>
                FormattableString.Invariant($"{i};{s.Hips:0};{s.Shoulders:0};{s.FootL:0};{s.FootR:0};{(s.DownL ? 1 : 0)};{(s.DownR ? 1 : 0)};{s.SlideL:0.0};{s.SlideR:0.0};{s.Jump:0};{s.Bend:0};{s.Over * 100f:0};{s.Blade:0};{s.Speed:0.0};{s.Blow:0.00}"))));
            _eye.Look = null;
            Set(_pads[0].leftStick, Vector2.zero); yield return null;
            Set(_pads[0].rightStick, Vector2.zero); yield return null;
            Release(_pads[0].buttonWest); yield return null;
        }

        static string Say(List<Shot> v)
        {
            var slides = v.SelectMany(s => new[] { (s.DownL, s.SlideL), (s.DownR, s.SlideR) }).Where(x => x.Item1).Select(x => x.Item2).ToList();
            return $"twist hips-shoulders {Twist(v):0}, feet-hips {FeetTwist(v):0} | standing foot {slides.Count * 100f / (2 * v.Count):0}% slides {(slides.Count > 0 ? slides.Average() : 0f):0.00} m/s, worst {(slides.Count > 0 ? slides.Max() : 0f):0.0} | jump {v.Max(s => s.Jump):0} | bend {v.Min(s => s.Bend):0} to {v.Max(s => s.Bend):0} | hips off the feet {v.Max(s => s.Over) * 100f:0} cm | {Steps(v):0.0} steps/s";
        }

        /// <summary>How many times a second a foot goes past the other, forward: the long stride of the run under a blow does it once or twice.</summary>
        static float Steps(List<Shot> v)
        {
            int passes = 0, side = 0;
            foreach (var s in v) { int now = s.Ahead > 0.1f ? 1 : s.Ahead < -0.1f ? -1 : side; if (side != 0 && now != side) passes++; side = now; }
            return passes * 60f / v.Count;
        }

        static float Twist(List<Shot> v) => v.Max(s => Mathf.Abs(Mathf.DeltaAngle(s.Hips, s.Shoulders)));
        static float FeetTwist(List<Shot> v) => v.Max(s => Mathf.Max(s.DownL ? Mathf.Abs(Mathf.DeltaAngle(s.Hips, s.FootL)) : 0f, s.DownR ? Mathf.Abs(Mathf.DeltaAngle(s.Hips, s.FootR)) : 0f));
        static float Slide(List<Shot> v) => v.SelectMany(s => new[] { (s.DownL, s.SlideL), (s.DownR, s.SlideR) }).Where(x => x.Item1).Select(x => x.Item2).DefaultIfEmpty(0f).Average();

        [UnityTest, Timeout(600000)]
        public IEnumerator Legs_GoWithTheBlow_Blades() => Blows(HeroStance.Models.Take(4));

        [UnityTest, Timeout(600000)]
        public IEnumerator Legs_GoWithTheBlow_Shots() => Blows(HeroStance.Models.Skip(4)); // apart: a round does not last long enough for the seven

        IEnumerator Blows(IEnumerable<string> models)
        {
            if (!string.IsNullOrEmpty(Folder)) Directory.CreateDirectory(Folder);
            yield return Begin();
            var problems = new List<string>();
            Time.captureFramerate = 60;
            try
            {
                foreach (string model in models)
                {
                    var weapon = KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model);
                    bool bow = model == WeaponModels.Bow;
                    List<Shot> own = null;
                    int length = Mathf.CeilToInt((weapon.startup + weapon.active + weapon.recovery + (bow ? weapon.chargeSeconds : 0f)) * 60f) + 18, release = bow ? 48 : 3;
                    foreach (var (way, angle, moves) in Ways)
                    {
                        var run = new List<Shot>(); var blow = new List<Shot>();
                        string name = $"{HeroStance.FileOf(model)}-{way}";
                        yield return Film(model, way, angle, moves, name, length, i => { if (i == 0) Press(_pads[0].buttonWest); if (i == release) Release(_pads[0].buttonWest); }, run, blow);
                        if (moves) Debug.Log($"[HeroLegs] {name} RUN: {Say(run)} | blade {run.Min(s => s.Blade):0} to {run.Max(s => s.Blade):0}");
                        Debug.Log($"[HeroLegs] {name} BLOW: {Say(blow)}");
                        if (moves) Check(problems, name + " run", run);
                        if (!moves) own = blow;
                        Check(problems, name + " blow", blow, own);
                        if (way == "avant" && model == WeaponModels.Disc && Steps(blow) <= 0f) // one long planted stride, then the run: the feet must pass at least once
                            problems.Add($"{name}: {Steps(blow):0.0} steps a second under the throw");
                        if (model == WeaponModels.Disc) { yield return Wait(60); Press(_pads[0].buttonWest); yield return Wait(2); Release(_pads[0].buttonWest); yield return Wait(100); }
                    }
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        /// <summary>No back can do more than about 55 degrees between the hips and the shoulders on the run; a foot that stands may turn a little on its toes.</summary>
        static void Check(List<string> problems, string what, List<Shot> v, List<Shot> clip = null)
        {
            // the clip alone, struck standing, may do more (the disc spins): the movement adds little to it
            float back = 62f, feet = 80f, slide = 0.6f;
            if (clip != null) { back = Mathf.Max(back, Twist(clip) + 10f); feet = Mathf.Max(feet, FeetTwist(clip) + 20f); slide = Mathf.Max(slide, Slide(clip) + 0.3f); }
            if (Twist(v) > back) problems.Add($"{what}: {Twist(v):0} deg between the hips and the shoulders");
            if (FeetTwist(v) > feet) problems.Add($"{what}: {FeetTwist(v):0} deg between a foot and the hips");
            if (Slide(v) > slide) problems.Add($"{what}: a standing foot slides at {Slide(v):0.00} m/s");
        }

        /// <summary>The dagger held down: the first blow is a big gesture, the next ones go from one to the other without going back to the guard.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Dagger_Repeats_WithoutShaking()
        {
            if (!string.IsNullOrEmpty(Folder)) Directory.CreateDirectory(Folder);
            yield return Begin();
            var problems = new List<string>();
            Time.captureFramerate = 60;
            try
            {
                foreach (var (way, angle, moves) in Ways.Take(4))
                {
                    var burst = new List<Shot>();
                    yield return Film(WeaponModels.Dagger, way, angle, moves, "rafale-" + way, 78, i => { if (i == 0) Press(_pads[0].buttonWest); if (i == 54) Release(_pads[0].buttonWest); }, null, burst);
                    var middle = burst.Skip(18).Take(36).ToList();
                    float Travel(Func<Shot, float> of) { float sum = 0f; for (int i = 1; i < middle.Count; i++) sum += Mathf.Abs(Mathf.DeltaAngle(of(middle[i - 1]), of(middle[i]))); return sum / (middle.Count / 60f); }
                    float hips = Travel(s => s.Hips), bend = Travel(s => s.Bend), shoulders = Travel(s => s.Shoulders);
                    Debug.Log($"[HeroLegs] rafale-{way}: in the middle, hips turn {hips:0} deg/s, shoulders {shoulders:0}, back bends {bend:0} deg/s ({middle.Min(s => s.Bend):0} to {middle.Max(s => s.Bend):0}) | {Say(burst)}");
                    if (hips > 300f) problems.Add($"{way}: the hips turn {hips:0} deg/s");
                    if (bend > 160f) problems.Add($"{way}: the back bends {bend:0} deg/s");
                    Check(problems, "rafale-" + way, burst);
                    if (way == "avant" && Steps(middle) < 3f) problems.Add($"rafale-{way}: {Steps(middle):0.0} steps a second");
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        /// <summary>The look turns while the bow is drawn (standing, stepping back): the body and the feet go with it.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Bow_TurnsWhileDrawn()
        {
            if (!string.IsNullOrEmpty(Folder)) Directory.CreateDirectory(Folder);
            yield return Begin();
            var problems = new List<string>();
            Time.captureFramerate = 60;
            try
            {
                foreach (var (name, moves) in new[] { ("arret", false), ("recul", true) })
                {
                    var v = new List<Shot>();
                    // 200 degrees in 0.7 s, one way: the aim is free while the bow is drawn
                    yield return Film(WeaponModels.Bow, name, 180f, moves, "arc-vise-" + name, 80, i =>
                    {
                        if (i == 0) Press(_pads[0].buttonWest);
                        else if (i == 60) Release(_pads[0].buttonWest);
                        else if (i > 8 && i <= 50)
                        {
                            var look = Quaternion.AngleAxis(-200f * (i - 8) / 42f, Vector3.up) * Vector3.right;
                            Set(_pads[0].rightStick, Stick(look));
                        }
                    }, null, v);
                    Debug.Log($"[HeroLegs] arc-vise-{name}: {Say(v)}");
                    Check(problems, "arc-vise-" + name, v);
                }
            }
            finally { Time.captureFramerate = 0; }
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        /// <summary>The profile (p-) and the angle of the game (j-), 260 pixels.</summary>
        void Shoot(string name)
        {
            const int Size = 260;
            var main = Camera.main;
            if (_lens == null)
            {
                _lens = new GameObject("Lens").AddComponent<Camera>();
                _lens.enabled = false;
                _lens.clearFlags = main.clearFlags; _lens.backgroundColor = main.backgroundColor; _lens.cullingMask = main.cullingMask;
                _texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            }
            var centre = _agent.position + Vector3.up * 0.9f;
            foreach (bool game in new[] { true, false })
            {
                var back = game ? -main.transform.forward : (_side + Vector3.up * 0.3f).normalized; // from the right of the look at the start
                _lens.fieldOfView = 8.5f;
                _lens.transform.position = centre + back * (game ? 20f : 18f);
                _lens.transform.LookAt(centre);
                _lens.nearClipPlane = game ? 0.5f : 16.3f;
                var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
                _lens.targetTexture = rt; _lens.Render(); _lens.targetTexture = null;
                RenderTexture.active = rt;
                _texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(Folder, (game ? "j-" : "p-") + name + ".png"), _texture.EncodeToPNG());
            }
        }
    }
}
