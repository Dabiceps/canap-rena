using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>Each weapon has its own guard and run, and the weapons held with both hands stay in both hands: at rest, running, striking, after a spell.</summary>
    public sealed class HeroStanceTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;

        [UnityTest, Timeout(300000)]
        public IEnumerator Hero_OwnStance_AndBothHands()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            var hero = world.GetPlayer(1);
            var start = new Vector3(9.2f, 1f, 7.4f);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            hero.Teleport(start);
            yield return new WaitForSeconds(2f);
            var motion = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == hero).GetComponentInChildren<HeroMotion>();
            var carried = motion.GetComponent<HeroWeapon>();
            var animator = motion.GetComponent<Animator>();
            var own = new HashSet<string>(animator.runtimeAnimatorController.animationClips.Select(c => c.name));
            var palm = motion.GetComponentsInChildren<Transform>().First(t => t.name == "Hand.L");
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
            Vector3[] steel = null;
            Transform shown = null;
            void Look()
            {
                shown = motion.GetComponentsInChildren<Transform>().First(t => t.name == carried.Model);
                steel = shown.GetComponentsInChildren<MeshFilter>().Where(f => !f.name.EndsWith(WeaponModels.OutlineSuffix)).SelectMany(f => Dense(f.sharedMesh).Select(v => shown.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
            }
            float Away() { var p = shown.InverseTransformPoint(palm.TransformPoint(HeroWeapon.LeftGrip)); return steel.Min(v => (v - p).magnitude); }
            var problems = new List<string>();
            Time.captureFramerate = 60;
            try
            {
                foreach (string model in HeroStance.Models)
                {
                    hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model));
                    hero.Teleport(start);
                    for (int i = 0; i < 40; i++) yield return null;
                    string guard = HeroStance.GuardOf(model), file = HeroStance.FileOf(model);
                    Assert.AreEqual(guard, motion.GuardShown);
                    Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(guard), file + ": the state of its guard is played");
                    Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(1).IsName(HeroStance.RunOf(model)), file + ": the state of its run is played");
                    if (!own.Contains(guard)) { Debug.Log($"[HeroStance] {file}: common guard (no clip of its own yet)"); continue; }
                    if (!HeroStance.BothHands(model)) continue;
                    Look();
                    if (model == WeaponModels.Spear)
                    {
                        // held behind its middle: the numbers of melee-temps.md
                        Vector3 fist = shown.InverseTransformPoint(shown.parent.position), shaft = steel.OrderByDescending(v => v.y).First() - fist;
                        float point = shaft.magnitude, butt = steel.Where(v => Vector3.Dot(v - fist, shaft) < 0f).Max(v => (v - fist).magnitude);
                        Debug.Log($"[HeroStance] lance: point {point:0.000} m before the fist, butt {butt:0.000} m behind");
                        if (Mathf.Abs(point - 1.295f) > 0.03f || Mathf.Abs(butt - 0.885f) > 0.03f) problems.Add($"lance: point {point:0.000} m, butt {butt:0.000} m from the fist");
                    }
                    float rest = 0f, run = 0f, blow = 0f, back = 0f, free = 1f;
                    for (int i = 0; i < 60; i++) { yield return null; rest = Mathf.Max(rest, Away()); }
                    Set(pads[0].leftStick, along);
                    for (int i = 0; i < 50; i++) { yield return null; if (i > 8) run = Mathf.Max(run, Away()); }
                    hero.Teleport(start);
                    bool bow = model == WeaponModels.Bow; // the left hand draws the string: Kit_WeaponGestures looks at it
                    for (int pass = 0; pass < 2 && !bow; pass++)
                    {
                        Press(pads[0].buttonWest); yield return null; yield return null; Release(pads[0].buttonWest);
                        for (int i = 0; i < 70; i++) { if (hero.Action == PlayerAction.StrikeActive) blow = Mathf.Max(blow, Away()); yield return null; }
                        Set(pads[0].leftStick, Vector2.zero);
                        for (int i = 0; i < 40; i++) yield return null;
                    }
                    Set(pads[0].leftStick, Vector2.zero);
                    for (int i = 0; i < 60; i++) yield return null;
                    int cast = hero.SpellsCast;
                    Press(pads[0].leftShoulder); yield return null; yield return null; Release(pads[0].leftShoulder);
                    for (int i = 0; i < 60; i++) { yield return null; if (hero.SpellsCast != cast) free = Mathf.Min(free, carried.Held); }
                    for (int i = 0; i < 20; i++) { yield return null; back = Mathf.Max(back, Away()); }
                    Debug.Log($"[HeroStance] {file}: left palm to the weapon at most (cm) rest {rest * 100f:0.0}, run {run * 100f:0.0}, blow {blow * 100f:0.0}, after a spell {back * 100f:0.0}; held at least {free:0.00} during the spell");
                    foreach (var (what, d) in new[] { ("rest", rest), ("run", run), ("blow", blow), ("after a spell", back) }) if (d > 0.08f) problems.Add($"{file} {what} {d * 100f:0.0} cm");
                    if (free > 0.1f) problems.Add($"{file}: the hand does not leave for the spell ({free:0.00})");
                }
            }
            finally { Time.captureFramerate = 0; }
            Assert.IsEmpty(problems, "both hands on the weapon: " + string.Join("; ", problems));
            yield return Unload();
        }

        /// <summary>Four heroes run, strike, are hit and cast: their code allocates nothing, and its time is written down.</summary>
        [UnityTest, Timeout(200000)]
        public IEnumerator Hero_FourPlayers_AllocateNothing()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            yield return new WaitForSeconds(1f);
            string[] models = { WeaponModels.Heavy, WeaponModels.Spear, WeaponModels.Bow, WeaponModels.Crossbow };
            for (int i = 0; i < 4; i++) world.GetPlayer(i).Kit.SetWeapon(KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == models[i]));
            var motions = Object.FindObjectsByType<HeroMotion>(FindObjectsSortMode.None);
            Assert.AreEqual(4, motions.Length);
            // a foot that lands asks for its floor (sound and dust): only some of the measured images have one, so it is checked apart
            var street = Object.FindAnyObjectByType<StreetView>().Map;
            var feet = world.GetPlayer(0).Position;
            CanapRena.Presentation.StepGround.At(street, feet);
            bool floorAllocates = Is.AllocatingGCMemory().ApplyTo((TestDelegate)(() => CanapRena.Presentation.StepGround.At(street, feet))).IsSuccess;
            System.Action all = null;
            foreach (var m in motions)
            {
                all += Call(m, "Update"); all += Call(m, "LateUpdate"); all += Call(m.GetComponent<HeroWeapon>(), "LateUpdate");
            }
            foreach (var p in pads) Set(p.leftStick, Vector2.up * 0.6f);
            yield return null;
            foreach (var p in pads) Press(p.buttonWest);
            var watch = new System.Diagnostics.Stopwatch();
            double total = 0, worst = 0;
            const int Images = 90;
            var allocated = new List<string>();
            int steps = 0;
            void Step(int id) => steps++;
            HeroMotion.FootPlanted += Step;
            for (int i = 0; i < Images; i++)
            {
                if (i == 20) foreach (var p in pads) Release(p.buttonWest);
                if (i == 22) foreach (var p in pads) Press(p.leftShoulder);
                if (i == 40) for (int id = 0; id < 4; id++) GameplayWorldHost.Instance.OnGameplayEvent(new GameplayEvent(GameplayEventKind.Hit, (id + 1) % 4, id, 0, Core.Augmentations.AugTag.MELEE, Vector3.zero, Vector3.right, 26f));
                yield return null;
                watch.Restart(); all(); double ms = watch.Elapsed.TotalMilliseconds;
                if (i < 10) continue;
                total += ms; worst = System.Math.Max(worst, ms);
                if (i % 5 != 0) continue;
                foreach (System.Action one in all.GetInvocationList())
                {
                    int before = steps;
                    if (Is.AllocatingGCMemory().ApplyTo((TestDelegate)(() => one())).IsSuccess) allocated.Add($"image {i} {one.Target.GetType().Name}.{one.Method.Name} of {((Component)one.Target).GetComponentInParent<PlayerAgent>().Simulation.Id}, {steps - before} step(s)");
                }
            }
            Debug.Log($"[HeroStance] animation code of 4 heroes: {total / (Images - 10):0.000} ms per image, worst {worst:0.000} ms");
            foreach (var p in pads) Release(p.leftShoulder);
            yield return null;
            foreach (var p in pads) Set(p.leftStick, Vector2.zero);
            yield return null;
            yield return Unload();
            HeroMotion.FootPlanted -= Step;
            Assert.IsFalse(floorAllocates, "the floor under a foot asks for memory at each step");
            Assert.IsEmpty(allocated, "the animation code asked for memory: " + string.Join("; ", allocated));
        }

        static System.Action Call(object target, string method) => (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), target, target.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));

        /// <summary>The corners and points along the edges: a shaft has few corners.</summary>
        static IEnumerable<Vector3> Dense(Mesh mesh)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = v[t[i + e]], b = v[t[i + (e + 1) % 3]];
                    int parts = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.03f), 1, 40);
                    for (int k = 0; k < parts; k++) yield return Vector3.Lerp(a, b, (float)k / parts);
                }
        }
    }
}
