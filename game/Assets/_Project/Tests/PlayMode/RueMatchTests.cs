using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using CanapRena.Level;
using CanapRena.Match;
using CanapRena.Presentation;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// A whole round of four players on the lantern street, from the lobby to the end of the round, with virtual devices.
    /// With the RUE_CAPTURE environment variable set to a folder, writes the captures of docs/level/captures/rue there.
    /// </summary>
    public class RueMatchTests : InputTestFixture
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        static string CaptureFolder => Environment.GetEnvironmentVariable("RUE_CAPTURE");

        [UnityTest, Timeout(400000)]
        public IEnumerator FourPlayers_FromTheLobby_ToTheEndOfTheRound_BySuddenDeath()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var host = Object.FindFirstObjectByType<MatchHost>();
            var world = GameplayWorldHost.Instance.World;
            Assert.AreEqual(4, world.Players.Count);
            Assert.AreEqual(4, world.Players.Select(p => Vector3Int.FloorToInt(p.Position)).Distinct().Count(), "four different spawns");

            // the first pad walks: the devices do drive the players here
            var before = world.Players[1].Position;
            Set(pads[0].leftStick, new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.5f);
            Set(pads[0].leftStick, Vector2.zero);
            yield return null;
            Assert.Greater(Vector3.Distance(before, world.Players[1].Position), 0.2f, "the pad moves its player");

            // the camera keeps everybody in view, and comes closer when they gather
            var camera = Object.FindFirstObjectByType<GroupCamera>();
            Assert.IsNotNull(camera, "the map asks for the group camera");
            yield return new WaitForSeconds(1.5f);
            float far = camera.Distance;
            foreach (var p in world.Players)
            {
                var v = Camera.main.WorldToViewportPoint(p.Position);
                Assert.That(v.x, Is.InRange(0.02f, 0.98f));
                Assert.That(v.y, Is.InRange(0.02f, 0.98f));
            }
            var homes = world.Players.Select(p => p.Position).ToArray();
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(new Vector3(10.5f + i * 1.5f, 1f, 5.5f));
            yield return new WaitForSeconds(1.5f);
            Assert.Less(camera.Distance, far * 0.95f, "closer when the players are close");
            yield return Shot("2-proche");
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(homes[i]);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("1-large");

            if (!string.IsNullOrEmpty(CaptureFolder)) yield return Tour(host, world, homes);

            // then everybody waits for the sudden death: the streets have to finish the round alone
            float old = Time.timeScale;
            Time.timeScale = 8f;
            yield return Until(() => host.Round.Phase == RoundPhase.SuddenDeath, 60f);
            Assert.AreEqual(RoundPhase.SuddenDeath, host.Round.Phase);
            if (!string.IsNullOrEmpty(CaptureFolder))
            {
                Time.timeScale = 1f;
                yield return new WaitForSeconds(1.8f);
                yield return Shot("6-annonce");
                yield return Until(() => host.Round.RingsCollapsed == 1, 10f);
                yield return new WaitForSeconds(0.9f);
                yield return Shot("7-la-rue-du-bas-glisse");
                Time.timeScale = 8f;
                // the player of the final island lives on: the others are moved there too, to see the upper street go
                foreach (var p in world.Players) p.Teleport(new Vector3(22.5f + p.Id % 2, 4f, 14.5f + p.Id / 2));
                yield return Until(() => host.Round.RingsCollapsed == 5 || host.Round.Phase != RoundPhase.SuddenDeath, 30f);
                Time.timeScale = 1f;
                yield return new WaitForSeconds(0.9f);
                yield return Shot("8-la-rue-du-haut-glisse");
                yield return Unload();
                yield break;
            }
            int alive = world.Players.Count(p => p.State == PlayerLifeState.Alive);
            Assert.AreEqual(4, alive, "nobody falls before the sudden death");
            yield return Until(() => host.Round.Phase != RoundPhase.SuddenDeath, 60f);
            Time.timeScale = old;
            Assert.AreEqual(RoundPhase.RoundEnd, host.Round.Phase, "the round ends");
            Assert.Greater(host.Round.RingsCollapsed, 0);
            yield return Until(() => host.Round.Phase == RoundPhase.Draft, 20f);
            Assert.AreEqual(RoundPhase.Draft, host.Round.Phase);

            // next round: every street is back in its place
            Time.timeScale = 8f;
            yield return Until(() => host.Round.RoundNumber == 2 && host.Round.Phase == RoundPhase.Active, 40f);
            Time.timeScale = old;
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
            var view = Object.FindFirstObjectByType<StreetView>().transform;
            for (int i = 0; i < 8; i++)
            {
                var zone = view.Find("Zone" + i);
                Assert.IsTrue(zone.gameObject.activeSelf, "zone " + i);
                Assert.Less(zone.localPosition.magnitude, 0.001f, "zone " + i);
            }
            yield return Unload();
        }

        /// <summary>The hero model replaces the block of the players: right size, feet on the ground, animated, sword bone in place.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Hero_ReplacesTheBlock()
        {
            HeroBody.Mask = 0b0101; // two heroes, two blocks: the capture compares them
            yield return StartMatch(ScenePath, new Gamepad[3]);
            var world = GameplayWorldHost.Instance.World;
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(new Vector3(11f + i * 1.6f, 1f, 7.4f));
            yield return new WaitForSeconds(2f);
            yield return Shot("p1-heros-et-blocs");
            HeroBody.Mask = ~0;
            yield return new WaitForSeconds(1f);
            var agents = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).Where(a => a.Simulation != null).ToArray();
            Assert.AreEqual(4, agents.Length);
            foreach (var a in agents)
            {
                var hero = a.transform.Find(HeroBody.ObjectName);
                Assert.IsNotNull(hero, "player " + a.Simulation.Id + " wears the hero");
                var skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var ys = mesh.vertices.Select(v => skin.transform.TransformPoint(v).y - a.transform.position.y).ToArray();
                Object.Destroy(mesh);
                Debug.Log($"[Hero] player {a.Simulation.Id}: feet {ys.Min():0.000}, top {ys.Max():0.000}");
                Assert.That(ys.Min(), Is.InRange(-0.06f, 0.06f), "feet on the ground");
                Assert.That(ys.Max(), Is.InRange(1.75f, 2.15f), "about two metres");
                var animator = hero.GetComponent<Animator>();
                Assert.IsTrue(animator.isHuman && animator.GetCurrentAnimatorStateInfo(0).length > 1f, "plays the guard");
                Assert.IsTrue(hero.GetComponentsInChildren<Transform>().Any(t => t.name == HeroBody.WeaponBone), "sword bone");
                Assert.Greater(Vector3.Dot(hero.forward, a.transform.forward), 0.99f);
            }
            yield return Shot("p2-quatre-heros");
            world.Players[0].Teleport(new Vector3(8.5f, 1f, 5.5f)); world.Players[1].Teleport(new Vector3(12.5f, 1f, 10f));
            world.Players[2].Teleport(new Vector3(17f, 2.5f, 11f)); world.Players[3].Teleport(new Vector3(21f, 2f, 9.5f));
            yield return new WaitForSeconds(2f);
            yield return Shot("p3-large");
            yield return Unload();
        }

        /// <summary>
        /// The hero runs when the player moves and strikes when the player strikes, at the times of the simulation; the planted foot
        /// does not slide. With HERO_VIDEO set to a folder, writes one image out of two there (30 per second).
        /// </summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Hero_RunsAndStrikes_LikeTheSimulation()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            var sim = world.Players[1];
            var start = new Vector3(9.2f, 1f, 7.4f);
            world.Players[0].Teleport(new Vector3(10.5f, 1f, 10f)); world.Players[2].Teleport(new Vector3(12f, 1f, 10f)); world.Players[3].Teleport(new Vector3(13.5f, 1f, 10f));
            sim.Teleport(start);
            yield return new WaitForSeconds(2f);
            var agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == sim);
            var motion = agent.GetComponentInChildren<HeroMotion>();
            Assert.IsNotNull(motion);
            Transform Bone(string n) => motion.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var toes = new[] { Bone("Toes.L"), Bone("Toes.R") };
            var blade = Bone(HeroBody.WeaponBone);
            // the light sword: in the hand, light, its blade clear of the head on the run, its cutting edge first in the strike
            var sword = blade.Find(HeroBody.SwordName);
            Assert.IsNotNull(sword, "the sword is in the hand");
            var steel = sword.GetComponentsInChildren<MeshFilter>().First(f => !f.name.EndsWith("_Contour"));
            int swordTris = 0;
            for (int m = 0; m < steel.sharedMesh.subMeshCount; m++) swordTris += (int)steel.sharedMesh.GetIndexCount(m) / 3;
            Assert.Less(swordTris, 1500, "a light game model");
            var bladePts = steel.sharedMesh.vertices.Where(v => v.y > 0.15f).ToArray();
            float edgeSide = Mathf.Sign(steel.sharedMesh.bounds.max.x + steel.sharedMesh.bounds.min.x); // the cutting edge is the wide side
            var head = Bone("Head");
            float headClear = 9f;
            void Clear() { var c = head.position + Vector3.up * 0.1f; foreach (var v in bladePts) headClear = Mathf.Min(headClear, Vector3.Distance(steel.transform.TransformPoint(v), c)); }
            var edgeLead = new List<float>();
            Vector3 lastMid = Vector3.zero;
            string video = Environment.GetEnvironmentVariable("HERO_VIDEO");
            int image = 0, frame = 0;
            IEnumerator Frame()
            {
                yield return null;
                if (string.IsNullOrEmpty(video) || frame++ % 2 != 0) yield break;
                var cam = Camera.main;
                var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(video, $"{image++:0000}.jpg"), tex.EncodeToJPG(92));
                Object.Destroy(tex);
                RenderTexture.ReleaseTemporary(rt);
            }
            if (!string.IsNullOrEmpty(video)) { Directory.CreateDirectory(video); CanvasesToCamera(Camera.main); }
            Time.captureFramerate = 60;
            try
            {
                for (int i = 0; i < 20; i++) yield return Frame();
                Assert.AreEqual(0f, motion.RunWeight, "guard when the player stands");

                // run straight along the street: the stick is relative to the camera
                Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
                var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
                Set(pads[0].leftStick, along);
                var feet = new List<(Vector3 l, Vector3 r, float speed)>();
                int rise = -1;
                for (int i = 0; i < 62; i++)
                {
                    yield return Frame();
                    if (rise < 0 && motion.RunWeight >= 1f) rise = i + 1;
                    Clear();
                    if (i > 12) feet.Add((toes[0].position, toes[1].position, ((sim.Position - sim.PreviousPosition) / Time.fixedDeltaTime).magnitude));
                }
                Assert.Greater(feet.Min(f => f.speed), 5.9f, "nothing in the way: the measure is clean");
                Assert.AreEqual(1f, motion.RunWeight, "runs when the player moves");
                Set(pads[0].leftStick, Vector2.zero);
                int fall = 0;
                while (motion.RunWeight > 0f && fall < 60) { yield return Frame(); fall++; }
                Assert.AreEqual(0f, motion.RunWeight, "back to the guard");
                var slides = new List<float>();
                foreach (var side in new Func<(Vector3 l, Vector3 r, float speed), Vector3>[] { f => f.l, f => f.r })
                {
                    float low = feet.Min(f => side(f).y);
                    for (int i = 1; i < feet.Count; i++)
                    {
                        Vector3 a = side(feet[i - 1]), b = side(feet[i]);
                        if (Mathf.Max(a.y, b.y) < low + 0.02f) slides.Add(new Vector2(b.x - a.x, b.z - a.z).magnitude * 60f);
                    }
                }
                Debug.Log($"[Hero] run: speed {feet.Average(f => f.speed):0.00} m/s, guard to run {rise} images, run to guard {fall} images, planted foot {slides.Count} images, slide mean {slides.Average():0.00} worst {slides.Max():0.00} m/s");
                Assert.Less(slides.Average(), 0.35f, "the planted foot does not slide");

                // strike standing, then on the run
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 25; i++) yield return Frame();
                    if (pass == 1) { sim.Teleport(start); for (int i = 0; i < 20; i++) yield return Frame(); Set(pads[0].leftStick, along); for (int i = 0; i < 20; i++) yield return Frame(); }
                    Press(pads[0].buttonWest);
                    yield return Frame();
                    Release(pads[0].buttonWest);
                    var log = new System.Text.StringBuilder();
                    float peak = 0f, first = 999f, last = -999f, least = 1f;
                    int images = 0;
                    for (int i = 0; i < 40; i++)
                    {
                        yield return Frame();
                        if (!sim.IsStriking) { if (images > 0) break; continue; }
                        images++;
                        peak = Mathf.Max(peak, motion.StrikeWeight);
                        least = Mathf.Min(least, motion.RunWeight);
                        Assert.Greater(motion.GetComponent<Animator>().speed, 0f, "nobody in reach: no hit-stop in the measure");
                        var tip = blade.TransformPoint(new Vector3(0f, 1f, 0f)) - agent.transform.position;
                        float angle = Vector3.SignedAngle(sim.ActionDirection, new Vector3(tip.x, 0f, tip.z), Vector3.up);
                        if (sim.Action == PlayerAction.StrikeActive) { if (first > 900f) first = angle; last = angle; }
                        var mid = steel.transform.TransformPoint(new Vector3(0f, 0.6f, 0f));
                        if (sim.Action == PlayerAction.StrikeActive && images > 1) edgeLead.Add(Vector3.Dot(steel.transform.TransformDirection(Vector3.right * edgeSide), (mid - lastMid).normalized));
                        lastMid = mid;
                        Clear();
                        log.Append($"{sim.ActionTime:0.00}:{angle:0} ");
                    }
                    Debug.Log($"[Hero] strike {(pass == 0 ? "standing" : "running")}: {images} images, weight {peak:0.00}, run at least {least:0.00}, tip angle (time:degrees, left < 0) {log}");
                    Assert.AreEqual(1f, peak, 0.01f, "the strike is fully shown");
                    Assert.That(images, Is.InRange(19, 24), "0.36 s, like the simulation");
                    Assert.Greater(first, 60f, "the blade starts on the right");
                    Assert.Less(last, -20f, "and ends on the left");
                    if (pass == 1) Assert.AreEqual(1f, least, "the legs keep running");
                    for (int i = 0; i < 12; i++) yield return Frame();
                    Set(pads[0].leftStick, Vector2.zero);
                    for (int i = 0; i < 20; i++) yield return Frame();
                    Assert.AreEqual(0f, motion.StrikeWeight, "the strike is over");
                }
            }
            finally { Time.captureFramerate = 0; }
            Debug.Log($"[Hero] sword: {swordTris} triangles, blade to the head centre at least {headClear:0.00} m, cutting edge first {edgeLead.Average():0.00} (1 = straight ahead), along the bone {Vector3.Dot(steel.transform.up, blade.up):0.00}");
            Assert.Greater(headClear, 0.12f, "the blade does not go through the head");
            Assert.Greater(edgeLead.Average(), 0.5f, "the strike leads with the cutting edge");
            yield return Unload();
        }

        /// <summary>
        /// The sounds of the hero follow the simulation: a step each time a foot lands, one sound per event, and no body on the
        /// stone when the player dies in the void. Silent: the listener is at zero.
        /// </summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Hero_Sounds_FollowTheSimulation()
        {
            AudioListener.volume = 0f;
            foreach (var old in Object.FindObjectsByType<SfxPlayer>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var player = new GameObject("SfxPlayer (test)").AddComponent<SfxPlayer>();
            var sources = player.GetComponents<AudioSource>();
            var steps = new List<float>();
            var world = GameplayWorldHost.Instance.World;
            var sim = world.Players[1];
            var agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == sim);
            var motion = agent.GetComponentInChildren<HeroMotion>();
            var toes = new[] { "Toes.L", "Toes.R" }.Select(n => motion.GetComponentsInChildren<Transform>().First(t => t.name == n)).ToArray();
            void OnStep(int id) { if (id == sim.Id) steps.Add(motion.RunPhase); }
            bool Heard(string name) => sources.Any(s => s.clip != null && s.clip.name.StartsWith(name));
            void Forget() { foreach (var s in sources) { s.Stop(); s.clip = null; } }
            HeroMotion.FootPlanted += OnStep;
            try
            {
                world.Players[0].Teleport(new Vector3(10.5f, 1f, 10f)); world.Players[2].Teleport(new Vector3(12f, 1f, 10f)); world.Players[3].Teleport(new Vector3(13.5f, 1f, 10f));
                sim.Teleport(new Vector3(9.2f, 1f, 7.4f));
                yield return new WaitForSeconds(2f);
                Time.captureFramerate = 60;
                Forget(); steps.Clear();
                for (int i = 0; i < 20; i++) yield return null;
                Assert.IsFalse(Heard("pas"), "no step when the player stands");
                Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
                Set(pads[0].leftStick, new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized);
                var table = new List<(float phase, float l, float r)>();
                for (int i = 0; i < 62; i++)
                {
                    float shown = motion.RunPhase; // the bones read after the next yield are those of this phase
                    yield return null;
                    float ground = agent.transform.position.y;
                    if (motion.RunWeight >= 1f) table.Add((shown, toes[0].position.y - ground, toes[1].position.y - ground));
                }
                Set(pads[0].leftStick, Vector2.zero);
                Debug.Log("[HeroSfx] steps at " + string.Join(" ", steps.Select(p => p.ToString("0.00"))) + " | phase:left/right toe cm " + string.Join(" ", table.OrderBy(t => t.phase).Select(t => $"{t.phase:0.00}:{t.l * 100f:0}/{t.r * 100f:0}")));
                Assert.That(steps.Count, Is.InRange(2, 3), "two steps per cycle of 0.93 s");
                float Lowest(float phase) { var t = table.OrderBy(e => Mathf.Abs(Mathf.DeltaAngle(e.phase * 360f, phase * 360f))).First(); return Mathf.Min(t.l, t.r); }
                foreach (float p in steps)
                {
                    Assert.Less(Lowest(p), 0.07f, $"a foot is on the ground at the step {p:0.00}");
                    Assert.Greater(Lowest(p - 0.07f), 0.07f, $"both feet are in the air just before the step {p:0.00}");
                }
                Assert.IsTrue(Heard("pas"), "steps are heard");
                for (int i = 0; i < 30; i++) yield return null;

                IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl b) { Forget(); Press(b); yield return null; Release(b); for (int i = 0; i < 6; i++) yield return null; }
                yield return Tap(pads[0].buttonWest); Assert.IsTrue(Heard("epee"), "strike");
                for (int i = 0; i < 40; i++) yield return null;
                yield return Tap(pads[0].buttonSouth); Assert.IsTrue(Heard("dash"), "dash");
                for (int i = 0; i < 60; i++) yield return null;
                yield return Tap(pads[0].rightShoulder); Assert.IsTrue(Heard("sort_geste"), "spell");
                Forget();
                world.DealDirectDamage(0, sim.Id, 10000f, CanapRena.Core.Augmentations.AugTag.None);
                for (int i = 0; i < 10; i++) yield return null;
                Assert.IsTrue(Heard("mort"), "death on the street");
                Forget();
                var other = world.Players[2];
                other.Teleport(new Vector3(-30f, 1f, 8f));
                bool fell = false, landed = false;
                for (int i = 0; i < 130; i++) { yield return null; fell |= Heard("chute"); landed |= Heard("mort"); }
                Assert.AreEqual(PlayerLifeState.Dead, other.State);
                Assert.IsTrue(fell, "the fall is heard");
                Assert.IsFalse(landed, "dead in the void: no body on the stone");
            }
            finally
            {
                HeroMotion.FootPlanted -= OnStep;
                Time.captureFramerate = 0;
                AudioListener.volume = 1f;
                Object.Destroy(player.gameObject);
            }
            yield return Unload();
        }

        /// <summary>
        /// Dash, spell (standing, running, then right before a strike), fall into the void and death: each state is shown when the
        /// simulation is in it, and the sword in the hand stays clear of the head. Same HERO_VIDEO as above.
        /// </summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Hero_DashesCastsFallsAndDies_LikeTheSimulation()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            var sim = world.Players[1];
            var start = new Vector3(9.2f, 1f, 7.4f);
            world.Players[0].Teleport(new Vector3(10.5f, 1f, 10f)); world.Players[2].Teleport(new Vector3(12f, 1f, 10f)); world.Players[3].Teleport(new Vector3(13.5f, 1f, 10f));
            sim.Teleport(start);
            yield return new WaitForSeconds(2f);
            var agent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == sim);
            var motion = agent.GetComponentInChildren<HeroMotion>();
            Transform Bone(string n) => motion.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var head = Bone("Head");
            var hips = Bone("Hips");
            var handL = Bone("Hand.L");
            var chest = Bone("Chest");
            var steel = Bone(HeroBody.WeaponBone).Find(HeroBody.SwordName).GetComponentsInChildren<MeshFilter>().First(f => !f.name.EndsWith("_Contour"));
            var bladePts = steel.sharedMesh.vertices.Where(v => v.y > 0.15f).ToArray();
            var clear = new Dictionary<string, float>();
            void Clear(string state)
            {
                var c = head.position + Vector3.up * 0.1f;
                float d = bladePts.Min(v => Vector3.Distance(steel.transform.TransformPoint(v), c));
                clear[state] = clear.TryGetValue(state, out var was) ? Mathf.Min(was, d) : d;
            }
            string video = Environment.GetEnvironmentVariable("HERO_VIDEO");
            int image = 0, frame = 0;
            IEnumerator Frame()
            {
                yield return null;
                if (string.IsNullOrEmpty(video) || frame++ % 2 != 0) yield break;
                var cam = Camera.main;
                var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(video, $"b{image++:0000}.jpg"), tex.EncodeToJPG(92));
                Object.Destroy(tex);
                RenderTexture.ReleaseTemporary(rt);
            }
            IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button) { Press(button); yield return Frame(); Release(button); }
            if (!string.IsNullOrEmpty(video)) { Directory.CreateDirectory(video); CanvasesToCamera(Camera.main); }
            Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
            var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
            Time.captureFramerate = 60;
            try
            {
                for (int i = 0; i < 20; i++) yield return Frame();

                // dash from the guard, along the street
                Set(pads[0].leftStick, along);
                yield return Frame();
                yield return Tap(pads[0].buttonSouth);
                int dashImages = 0, late = -1;
                float lowHead = 9f, standHead = head.position.y - hips.position.y;
                for (int i = 0; i < 40; i++)
                {
                    if (sim.Action == PlayerAction.Dash)
                    {
                        dashImages++;
                        if (late < 0 && motion.DashWeight >= 1f) late = dashImages;
                        lowHead = Mathf.Min(lowHead, head.position.y - agent.transform.position.y);
                        Clear("dash");
                    }
                    else if (dashImages > 0 && motion.DashWeight <= 0f) break;
                    yield return Frame();
                }
                Set(pads[0].leftStick, Vector2.zero);
                Debug.Log($"[Hero] dash: {dashImages} images, fully shown after {late} image(s), head at least {lowHead:0.00} m above the feet");
                Assert.That(dashImages, Is.InRange(8, 10), "0.15 s, like the simulation");
                Assert.That(late, Is.InRange(1, 2), "shown at once");
                Assert.Less(lowHead, 1.3f, "the body is low in the dash");
                Assert.AreEqual(0f, motion.DashWeight, "gets up after the dash");

                // spell standing, running, then a strike right after
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < 50; i++) yield return Frame(); // spell cooldown 0.7 s
                    if (pass > 0) { sim.Teleport(start); Set(pads[0].leftStick, along); for (int i = 0; i < 20; i++) yield return Frame(); }
                    int before = sim.SpellsCast, shown = -1, cast = -1;
                    float reach = 0f, both = 0f;
                    Press(pads[0].rightShoulder);
                    for (int i = 0; i < 30; i++)
                    {
                        yield return Frame();
                        if (i == 0) Release(pads[0].rightShoulder);
                        if (pass == 2 && i == 2) Press(pads[0].buttonWest);
                        if (pass == 2 && i == 3) Release(pads[0].buttonWest);
                        if (sim.SpellsCast == before) continue;
                        if (cast < 0) cast = i;
                        if (shown < 0 && motion.SpellWeight >= 0.95f) shown = i - cast;
                        reach = Mathf.Max(reach, Vector3.Dot(handL.position - chest.position, agent.transform.forward));
                        both = Mathf.Max(both, Mathf.Min(motion.SpellWeight, motion.StrikeWeight));
                        Clear("spell");
                    }
                    Set(pads[0].leftStick, Vector2.zero);
                    string what = pass == 0 ? "standing" : pass == 1 ? "running" : "then a strike";
                    Debug.Log($"[Hero] spell {what}: cast on image {cast + 1} after the button, hand fully out {shown} image(s) after the cast, free hand {reach:0.00} m in front of the chest, spell and strike together {both:0.00}");
                    Assert.AreEqual(before + 1, sim.SpellsCast, "the shot goes");
                    Assert.That(cast, Is.InRange(0, 2), "the shot goes at once");
                    Assert.That(shown, Is.InRange(0, 2), "the hand follows the shot at once");
                    Assert.Greater(reach, 0.35f, "the free hand is thrown forward");
                    Assert.AreEqual(0f, motion.SpellWeight, "back to the guard");
                    if (pass == 1) Assert.AreEqual(1f, motion.RunWeight, "the legs keep running");
                    if (pass == 2) Assert.Greater(both, 0.5f, "the hand is still out when the strike starts");
                }
                for (int i = 0; i < 30; i++) yield return Frame();

                // death on the street: the body stays on the ground
                world.DealDirectDamage(0, sim.Id, 10000f, CanapRena.Core.Augmentations.AugTag.None);
                for (int i = 0; i < 90; i++) { yield return Frame(); Clear("death"); }
                float lying = head.position.y - agent.transform.position.y;
                Debug.Log($"[Hero] death: weight {motion.DeathWeight:0.00}, head {lying:0.00} m above the ground after 1.5 s");
                Assert.AreEqual(PlayerLifeState.Dead, sim.State);
                Assert.AreEqual(1f, motion.DeathWeight, "the death is shown");
                Assert.AreEqual(0f, motion.FallWeight);
                Assert.Less(lying, 0.5f, "lying on the ground");

                // another player walks off the street: falls, then dies under the floor
                var other = world.Players[2];
                var otherAgent = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).First(a => a.Simulation == other);
                var otherMotion = otherAgent.GetComponentInChildren<HeroMotion>();
                var otherHead = otherMotion.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
                other.Teleport(new Vector3(-30f, 1f, 8f));
                int fallImages = 0;
                for (int i = 0; i < 120 && other.State != PlayerLifeState.Dead; i++)
                {
                    yield return Frame();
                    if (other.State == PlayerLifeState.Falling) fallImages++;
                }
                for (int i = 0; i < 10; i++) yield return Frame();
                Debug.Log($"[Hero] fall: {fallImages} images falling, weight {otherMotion.FallWeight:0.00}, death weight {otherMotion.DeathWeight:0.00}");
                Assert.Greater(fallImages, 10, "falls before dying");
                Assert.AreEqual(PlayerLifeState.Dead, other.State);
                Assert.AreEqual(1f, otherMotion.FallWeight, "the fall is shown, and stays: dead under the floor");
                Assert.AreEqual(0f, otherMotion.DeathWeight);
            }
            finally { Time.captureFramerate = 0; }
            Debug.Log("[Hero] sword to the head centre at least: " + string.Join(", ", clear.Select(k => $"{k.Key} {k.Value:0.00} m")));
            foreach (var k in clear) Assert.Greater(k.Value, 0.12f, $"the blade does not go through the head ({k.Key})");
            yield return Unload();
        }

        // Lobby: the keyboard and three pads join, the keyboard starts, then the countdown runs out.
        IEnumerator StartMatch(string scene, Gamepad[] pads)
        {
            var kb = InputSystem.AddDevice<Keyboard>();
            for (int i = 0; i < pads.Length; i++) pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
            foreach (var p in pads) { Press(p.buttonSouth); yield return null; Release(p.buttonSouth); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Press(kb.enterKey); yield return null; Release(kb.enterKey);
            var host = Object.FindFirstObjectByType<MatchHost>();
            yield return Until(() => host.Round != null && host.Round.Phase == RoundPhase.Active, 40f);
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase);
        }

        // ---- captures (RUE_CAPTURE = folder) ----

        // Shade, houses, broken walls, then back home with a new terrain.
        static IEnumerator Tour(MatchHost host, GameplayWorld world, Vector3[] homes)
        {
            IEnumerator Place(string shot, params Vector3[] at)
            {
                for (int i = 0; i < 4; i++) world.Players[i].Teleport(at[i]);
                yield return new WaitForSeconds(1.6f);
                yield return Shot(shot);
            }
            // behind the lower houses, in a house, at the foot of the stairs
            yield return Place("3-ombre-et-cachettes", new Vector3(12.5f, 1f, 10f), new Vector3(11f, 3f, 15.5f), new Vector3(21f, 2f, 9.5f), new Vector3(7.5f, 1f, 8.5f));
            yield return Place("4-rampes-et-escaliers", new Vector3(7.8f, 0.5f, 5.5f), new Vector3(8f, 2f, 12.5f), new Vector3(17f, 2.5f, 11f), new Vector3(16.8f, 1.5f, 4.5f));
            for (int i = 0; i < 3; i++)
                world.Spawn(new CanapRena.Core.Augmentations.SpawnRequest { OwnerId = world.Players[0].Id, Kind = CanapRena.Core.Augmentations.OffensiveKind.Explosion, Position = new Vector3(12f + i * 1.5f, 1f, 12f - i * 1.5f), Radius = 1.6f });
            yield return Place("5-maison-cassee", new Vector3(8.5f, 1f, 6f), new Vector3(16.5f, 2f, 8f), new Vector3(17.5f, 2f, 6f), new Vector3(9.5f, 1f, 5f));
            // the crate closest to the players bursts
            var terrain = (CanapRena.Core.GridTerrain)host.Terrain;
            var crate = new StreetMeshes(ArenaMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Maps/RUE.json")))).Props
                .Where(p => p.Look == "crate").OrderBy(p => Vector2.Distance(new Vector2(p.X0, p.Z0), new Vector2(13f, 5f))).First();
            world.Spawn(new CanapRena.Core.Augmentations.SpawnRequest { OwnerId = world.Players[0].Id, Kind = CanapRena.Core.Augmentations.OffensiveKind.Explosion, Position = new Vector3(crate.X0 + 0.5f, crate.Level, crate.Z0 + 0.5f), Radius = 0.6f });
            yield return Until(() => terrain.KindAt(crate.X0, crate.Z0) != CanapRena.Core.TerrainCellKind.Block, 3f);
            Assert.AreNotEqual(CanapRena.Core.TerrainCellKind.Block, terrain.KindAt(crate.X0, crate.Z0), "the crate breaks");
            yield return new WaitForSeconds(0.2f);
            yield return Shot("9-caisse-cassee");
            foreach (var p in world.Players) p.Respawn(homes[p.Id]);
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator Shot(string name)
        {
            string folder = CaptureFolder;
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var cam = Camera.main;
            CanvasesToCamera(cam);
            float scale = Time.timeScale;
            Time.timeScale = 0f; // the moment asked for, not two frames later
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            for (int i = 0; i < 3; i++) yield return null;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Time.timeScale = scale;
        }

        // ---- measures (RUE_PERF = file to append to) ----

        [UnityTest, Timeout(400000)]
        public IEnumerator Perf_Ilot() { yield return Perf("Assets/_Project/Scenes/Dev/IlotTest.unity", "ILOT"); }

        [UnityTest, Timeout(400000)]
        public IEnumerator Perf_Rue() { yield return Perf(ScenePath, "RUE"); }

        /// <summary>
        /// Cost of a whole frame, processor and graphics card one after the other: scripts, simulation, interface and the camera
        /// drawn in 1920 x 1080, then one pixel read back, which waits for the graphics card. Pessimistic: a real game overlaps them.
        /// </summary>
        IEnumerator Perf(string scene, string label)
        {
            string file = Environment.GetEnvironmentVariable("RUE_PERF");
            if (string.IsNullOrEmpty(file)) yield break; // measures are only taken on request
            if (Environment.GetEnvironmentVariable("RUE_BLOCKS") == "1") HeroBody.Mask = 0; // same measure with the placeholder blocks
            yield return StartMatch(scene, new Gamepad[3]);
            var host = Object.FindFirstObjectByType<MatchHost>();
            var cam = Camera.main;
            CanvasesToCamera(cam);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            int renders = 0;
            void Count(UnityEngine.Rendering.ScriptableRenderContext c, Camera k) { if (k == cam) renders++; }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Count;
            var sw = new System.Diagnostics.Stopwatch();
            var all = new List<double>();
            var wait = new List<double>();
            void Flush()
            {
                RenderTexture.active = rt;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
            }
            IEnumerator Sample(string what, Func<bool> more)
            {
                for (int i = 0; i < 60; i++)
                {
                    yield return null;
                    Flush(); // no queue of images left when the first measure starts
                }
                all.Clear(); wait.Clear(); renders = 0;
                sw.Restart();
                while (more())
                {
                    yield return null;
                    double processor = sw.Elapsed.TotalMilliseconds;
                    Flush();
                    double total = sw.Elapsed.TotalMilliseconds;
                    sw.Restart();
                    all.Add(total);
                    wait.Add(total - processor);
                }
                double mean = all.Average(), worst = all.Max(), p95 = all.OrderBy(v => v).ElementAt((int)(all.Count * 0.95));
                string line = FormattableString.Invariant($"{label} | {what} | {all.Count} images | moyenne {mean:0.00} ms ({1000 / mean:0} i/s) | 95 % sous {p95:0.00} ms | pire {worst:0.0} ms | dont attente de la carte graphique {wait.Average():0.00} ms | rendus par image {(double)renders / all.Count:0.00}");
                File.AppendAllText(file, line + "\n");
                Debug.Log("[Perf] " + line);
            }
            if (!File.Exists(file)) File.AppendAllText(file, $"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceType}\n");
            yield return Sample("4 joueurs au depart", () => all.Count < 600);
            // breaking: one explosion every 0.2 s on the solid cells of the map, from one corner to the other
            var terrain = (CanapRena.Core.GridTerrain)host.Terrain;
            var world = GameplayWorldHost.Instance.World;
            var solid = new Queue<Vector3>();
            for (int i = 0; i < terrain.Width * terrain.Depth; i += 5)
                if (terrain.KindAt(i % terrain.Width, i / terrain.Width) == CanapRena.Core.TerrainCellKind.Block) solid.Enqueue(new Vector3(i % terrain.Width + 0.5f, 0f, i / terrain.Width + 0.5f));
            float next = 0f;
            yield return Sample("casse, une explosion toutes les 0,2 s", () =>
            {
                if (Time.time < next) return true;
                next = Time.time + 0.2f;
                if (solid.Count == 0) return false;
                world.Spawn(new CanapRena.Core.Augmentations.SpawnRequest { OwnerId = world.Players[0].Id, Kind = CanapRena.Core.Augmentations.OffensiveKind.Explosion, Position = solid.Dequeue(), Radius = 1.6f });
                return true;
            });
            Time.timeScale = 8f;
            yield return Until(() => host.Round.RoundTime > 49f, 60f);
            Time.timeScale = 1f;
            float end = Time.time + 12f;
            yield return Sample("mort subite, 12 s, 2 zones tombent", () => Time.time < end);
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Count;
            cam.targetTexture = null;
            rt.Release();
            yield return Unload();
        }

        // Batch mode never draws the overlay canvases: they go through the camera for the shot.
        static void CanvasesToCamera(Camera cam)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.5f;
            }
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < limit && !done()) yield return null;
        }

        static IEnumerator Unload()
        {
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(game);
            yield return null;
        }
    }
}
