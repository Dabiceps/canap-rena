using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// The back of the hero: what a clip gives (bend forward, to the side, travel of the head) must reach the screen, standing and on the run;
    /// the body goes with a start, a stop, a turn, a dash and a spell; the feet stay where the clip puts them.
    /// </summary>
    public sealed class HeroBodyTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => null;
        static readonly Vector3 Start = new Vector3(9.2f, 1f, 7.4f);
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Reads the hero once everything has moved it.</summary>
        [DefaultExecutionOrder(1000)]
        sealed class Eye : MonoBehaviour
        {
            public Action Look;
            void LateUpdate() => Look?.Invoke();
        }

        struct Back { public float Bend, Side, Head; }

        /// <summary>Bend (+ = forward) and side (+ = right) of the line from the hips to the neck, in degrees, and how far the head is in front (m).</summary>
        static Back Read(Dictionary<string, Transform> b, Vector3 origin, Quaternion facing)
        {
            var inv = Quaternion.Inverse(facing);
            Vector3 up = inv * (b["Neck"].position - b["Hips"].position), head = inv * (b["Head"].position - origin);
            return new Back { Bend = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, Side = Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg, Head = head.z };
        }

        static Dictionary<string, Transform> Bones(Component of) => of.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());

        Gamepad[] _pads;
        PlayerSimulation _hero;
        HeroMotion _motion;
        Dictionary<string, Transform> _bones;
        Eye _eye;
        Vector2 _along, _across;

        IEnumerator Begin()
        {
            _pads = new Gamepad[3];
            yield return StartMatch(ScenePath, _pads);
            var world = GameplayWorldHost.Instance.World;
            _hero = world.GetPlayer(1);
            for (int i = 0; i < 3; i++) world.GetPlayer(i == 1 ? 3 : i).Teleport(new Vector3(9f + i * 2f, 1f, 11.5f));
            _hero.Teleport(Start);
            yield return new WaitForSeconds(2f);
            _motion = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == _hero).GetComponentInChildren<HeroMotion>();
            _bones = Bones(_motion);
            _eye = _motion.gameObject.AddComponent<Eye>();
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            Vector2 Stick(Vector3 way) => new Vector2(Vector3.Dot(way, camRight), Vector3.Dot(way, camUp)).normalized;
            _along = Stick(Vector3.right); _across = Stick(Vector3.forward);
        }

        IEnumerator Ready(string model)
        {
            _eye.Look = null;
            _hero.Kit.SetWeapon(KitCatalog.Weapons().First(w => WeaponModels.NameOf(w) == model));
            _hero.Teleport(Start);
            Set(_pads[0].leftStick, _along); yield return Wait(4); Set(_pads[0].leftStick, Vector2.zero); yield return Wait(50);
        }

        static IEnumerator Wait(int images) { for (int i = 0; i < images; i++) yield return null; }

        [UnityTest, Timeout(400000)]
        public IEnumerator Back_OfTheClip_ReachesTheScreen()
        {
            yield return Begin();
            var agent = _motion.GetComponentInParent<PlayerAgent>().transform;
            var clips = _motion.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            // the same hero, far away, that plays the clip alone
            var copy = Object.Instantiate(Resources.Load<GameObject>("HerosHomme"), new Vector3(0f, -50f, 0f), Quaternion.identity);
            var pure = Bones(copy.transform);
            var pose = typeof(HeroMotion).GetField("_pose", Hidden).GetValue(_motion);
            var feet = (Vector3[])pose.GetType().GetField("_feet", Hidden).GetValue(pose);
            var time = typeof(HeroMotion).GetField("_strikeTime", Hidden);
            var problems = new List<string>();
            Time.captureFramerate = 60;
            try
            {
                foreach (string model in HeroStance.Models)
                {
                    string gesture = HeroGestureName(model);
                    var clip = clips.First(c => c.name == gesture);
                    var graph = PlayableGraph.Create("Pure");
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var play = AnimationClipPlayable.Create(graph, clip);
                    play.SetApplyFootIK(false);
                    AnimationPlayableOutput.Create(graph, "Pure", copy.GetComponent<Animator>()).SetSourcePlayable(play);
                    foreach (bool running in new[] { false, true })
                    {
                        yield return Ready(model);
                        if (running) { Set(_pads[0].leftStick, _along); yield return Wait(34); } // the lean of the start is over
                        float slip = 0f;
                        var asked = new List<Back>(); var shown = new List<Back>();
                        _eye.Look = () =>
                        {
                            if (!_motion.GetComponent<Animator>().GetCurrentAnimatorStateInfo(2).IsName(gesture)) return; // the dagger has another clip to come back
                            if (_motion.StrikeWeight < 0.98f || running && _motion.RunWeight < 1f) return;
                            play.SetTime((float)time.GetValue(_motion)); graph.Evaluate(0f);
                            asked.Add(Read(pure, copy.transform.position, copy.transform.rotation));
                            shown.Add(Read(_bones, _hero.Position, agent.rotation));
                            for (int f = 0; f < 2; f++) if (feet[f].y - _motion.transform.position.y < 0.16f) slip = Mathf.Max(slip, (_bones[f == 0 ? "Foot.L" : "Foot.R"].position - feet[f]).magnitude);
                        };
                        Press(_pads[0].buttonWest);
                        if (model != WeaponModels.Bow) { yield return null; yield return null; Release(_pads[0].buttonWest); yield return Wait(50); }
                        else { yield return Wait(46); Release(_pads[0].buttonWest); yield return Wait(12); }
                        _eye.Look = null;
                        Set(_pads[0].leftStick, Vector2.zero);
                        Assert.Greater(asked.Count, 3, model);
                        string Span(IEnumerable<float> v) => $"{v.Min():0} to {v.Max():0}";
                        float bend = asked.Zip(shown, (a, s) => Mathf.Abs(Mathf.DeltaAngle(a.Bend, s.Bend))).Max(), side = asked.Zip(shown, (a, s) => Mathf.Abs(Mathf.DeltaAngle(a.Side, s.Side))).Max();
                        float far = asked.Max(a => a.Head) - asked.Min(a => a.Head), seen = shown.Max(a => a.Head) - shown.Min(a => a.Head);
                        string what = $"{model} {(running ? "running" : "standing")}";
                        Debug.Log($"[HeroBack] {what}: bend clip {Span(asked.Select(a => a.Bend))}, game {Span(shown.Select(a => a.Bend))}, worst gap {bend:0} | side clip {Span(asked.Select(a => a.Side))}, game {Span(shown.Select(a => a.Side))}, worst gap {side:0} | head travels clip {far * 100f:0} cm, game {seen * 100f:0} cm | standing foot moved {slip * 100f:0.0} cm");
                        if (slip > 0.03f) problems.Add($"{what}: a standing foot moves {slip * 100f:0.0} cm");
                        if (bend > (running ? 8f : 5f)) problems.Add($"{what}: bend {bend:0} deg away from the clip");
                        if (seen < far * 0.7f - 0.02f) problems.Add($"{what}: the head travels {seen * 100f:0} cm instead of {far * 100f:0}");
                        if (model == WeaponModels.Disc) { yield return Wait(70); Press(_pads[0].buttonWest); yield return Wait(2); Release(_pads[0].buttonWest); yield return Wait(110); }
                    }
                    graph.Destroy();
                }
            }
            finally { Time.captureFramerate = 0; }
            Object.Destroy(copy);
            yield return Unload();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        static string HeroGestureName(string model) => model == WeaponModels.Light ? "Frappe" : model == WeaponModels.Heavy ? "Lourde" : model == WeaponModels.Dagger ? "Dague-ouvre" : model == WeaponModels.Spear ? "Lance" : model == WeaponModels.Bow ? "Arc" : model == WeaponModels.Crossbow ? "Arbalete" : "Disque";

        /// <summary>The whole body takes part in a start, a stop, a turn, a dash and a spell. HERO_BACK = file: the bend, image by image.</summary>
        [UnityTest, Timeout(200000)]
        public IEnumerator Body_GoesWithTheMovement()
        {
            yield return Begin();
            var pose = typeof(HeroMotion).GetField("_pose", Hidden).GetValue(_motion);
            var feet = (Vector3[])pose.GetType().GetField("_feet", Hidden).GetValue(pose);
            var bend = new List<float>(); var across = new List<float>(); var slip = new List<float>();
            var world = Quaternion.LookRotation(Vector3.right);
            void Record()
            {
                bend.Clear(); across.Clear(); slip.Clear();
                _eye.Look = () =>
                {
                    var b = Read(_bones, _hero.Position, world); // forward = along the street, right = toward the camera; the turn goes away from it
                    bend.Add(b.Bend); across.Add(-b.Side);
                    slip.Add(Mathf.Max((_bones["Foot.L"].position - feet[0]).magnitude, (_bones["Foot.R"].position - feet[1]).magnitude));
                };
            }
            void Say(string what, List<float> v) => Debug.Log($"[HeroBack] {what}: {string.Join(" ", v.Select(x => x.ToString("0")))} | feet away from the clip {slip.Max() * 100f:0.0} cm");
            Time.captureFramerate = 60;
            float rest, steady, start, stop, rock, turn, dash, after, spell, slipped = 0f;
            try
            {
                yield return Ready(WeaponModels.Light);
                Record(); yield return Wait(10); rest = bend.Average();
                Record(); Set(_pads[0].leftStick, _along); yield return Wait(45); Say("start", bend);
                start = bend.Take(20).Max(); steady = bend.Skip(33).Average(); slipped = Mathf.Max(slipped, slip.Max());
                Record(); Set(_pads[0].leftStick, _across); yield return Wait(30); Say("turn, to the side", across);
                turn = across.Max(); slipped = Mathf.Max(slipped, slip.Max());
                yield return Ready(WeaponModels.Light);
                Set(_pads[0].leftStick, _along); yield return Wait(40);
                Record(); Set(_pads[0].leftStick, Vector2.zero); yield return Wait(45); Say("stop", bend);
                stop = bend.Take(25).Min(); rock = bend.Skip(bend.IndexOf(stop)).Max(); slipped = Mathf.Max(slipped, slip.Max());
                yield return Ready(WeaponModels.Light);
                Record(); Set(_pads[0].leftStick, _along); yield return null; Press(_pads[0].buttonSouth); yield return null; Set(_pads[0].leftStick, Vector2.zero); yield return Wait(2); Release(_pads[0].buttonSouth);
                yield return Wait(45); Say("dash", bend);
                dash = bend.Max(); after = bend.Skip(bend.IndexOf(dash)).Min();
                yield return Ready(WeaponModels.Light);
                Record(); Press(_pads[0].leftShoulder); yield return Wait(3); Release(_pads[0].leftShoulder); yield return Wait(40); Say("spell", bend);
                spell = bend.Max();
            }
            finally { Time.captureFramerate = 0; }
            Debug.Log($"[HeroBack] rest {rest:0}, run {steady:0}, start {start:0}, stop {stop:0} then {rock:0}, turn {turn:0}, dash {dash:0} then {after:0}, spell {spell:0}, feet at most {slipped * 100f:0.0} cm away");
            yield return Unload();
            Assert.Greater(start, steady + 8f, "a start throws the body forward");
            Assert.Less(stop, rest - 8f, "a stop holds the body back");
            Assert.Greater(turn, 10f, "a turn leans into the curve");
            Assert.Greater(spell, rest + 8f, "a spell takes the body");
            Assert.Less(slipped, 0.03f, "the feet stay where the clip puts them");
        }
    }
}
