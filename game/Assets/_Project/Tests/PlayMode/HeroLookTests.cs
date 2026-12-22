using System;
using System.Collections;
using System.IO;
using System.Linq;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>The look of the hero model: one colour per player, a skirt and a sash that move and stay out of the legs.</summary>
    public sealed class HeroLookTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        protected override string CaptureFolder => Environment.GetEnvironmentVariable("HERO_LOOK"); // folder of the close views

        [UnityTest, Timeout(400000)]
        public IEnumerator Hero_WearsThePlayerColour_AndTheClothFollows()
        {
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var world = GameplayWorldHost.Instance.World;
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(new Vector3(10.2f + i * 1.5f, 1f, 7.4f));
            yield return new WaitForSeconds(2f);
            var agents = Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None).Where(a => a.Simulation != null).OrderBy(a => a.Simulation.Id).ToArray();
            foreach (var a in agents)
            {
                var skin = a.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(2, skin.sharedMesh.subMeshCount, "the face, then the rest");
                Assert.AreEqual(3, skin.sharedMaterials.Length, "and the outline on the rest only");
                Assert.Less((int)(skin.sharedMesh.GetIndexCount(0) + skin.sharedMesh.GetIndexCount(1)) / 3, 13000, "a game model");
                foreach (var m in skin.sharedMaterials.Take(2)) Assert.Less(Distance(m.GetColor("_TeamColor"), PlayerPalette.Get(a.Simulation.Id)), 0.01f, "colour of player " + a.Simulation.Id);
                Assert.IsTrue(a.GetComponentInChildren<HeroCloth>().enabled, "the cloth has its bones");
            }
            var lens = new GameObject("Close view").AddComponent<Camera>();
            lens.enabled = false;
            lens.fieldOfView = 24f;
            Vector3 centre = agents.Aggregate(Vector3.zero, (s, a) => s + a.transform.position) / 4f;
            Close(lens, "a-quatre-face", centre + Vector3.up * 0.95f, agents[0].transform.forward, 14f, 20f, 60f);
            void Alone(int id) { foreach (var a in agents) foreach (var r in a.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = id >= 0 && a.Simulation.Id != id; }
            for (int i = 0; i < 4; i++)
            {
                Alone(i);
                Close(lens, "b-joueur" + i, agents[i].transform.position + Vector3.up * 0.95f, agents[i].transform.forward, 5.6f, 8f, 25f);
            }
            Alone(1);
            Close(lens, "c-visage", agents[1].transform.position + Vector3.up * 1.62f, agents[1].transform.forward, 1.7f, 4f, 20f);
            Close(lens, "d-dos", agents[1].transform.position + Vector3.up * 0.95f, agents[1].transform.forward, 5.6f, 12f, 205f);
            Alone(-1);

            var sim = world.Players[1];
            var agent = agents[1];
            world.Players[0].Teleport(new Vector3(10.5f, 1f, 10f)); world.Players[2].Teleport(new Vector3(12f, 1f, 10f)); world.Players[3].Teleport(new Vector3(13.5f, 1f, 10f));
            sim.Teleport(new Vector3(9.2f, 1f, 7.4f));
            yield return new WaitForSeconds(1f);
            var bones = agent.GetComponentsInChildren<Transform>().ToLookup(t => t.name, t => t);
            Transform Bone(string n) => bones[n].First();
            var hips = Bone("Hips");
            var tips = Enumerable.Range(0, 8).Select(i => (Bone($"Pan{i}_1"), Bone($"Pan{i}_2"))).ToArray();
            var legs = new[] { (Bone("UpperLeg.L"), Bone("LowerLeg.L")), (Bone("UpperLeg.R"), Bone("LowerLeg.R")) };
            var ends = Enumerable.Range(0, 2).Select(i => Bone($"Bout{i}_3")).ToArray();
            var endsRest = ends.Select(e => hips.InverseTransformPoint(e.position)).ToArray();
            float drift = 0f, closest = 9f, low = 999f, high = -999f, farthest = 0f;
            // read after "yield return null": the bones hold the pose drawn in the last frame, cloth included
            void Measure()
            {
                foreach (var (a, b) in tips)
                {
                    var tip = b.position + b.up * Vector3.Distance(a.position, b.position);
                    foreach (var p in new[] { b.position, tip })
                        foreach (var (u, k) in legs)
                        {
                            var d = k.position - u.position;
                            closest = Mathf.Min(closest, Vector3.Distance(p, u.position + d * Mathf.Clamp01(Vector3.Dot(p - u.position, d) / d.sqrMagnitude)));
                        }
                    farthest = Mathf.Max(farthest, Vector3.Distance(tip, hips.position));
                }
                for (int i = 0; i < 2; i++)
                {
                    var outward = Vector3.ProjectOnPlane(hips.InverseTransformPoint(Bone($"Bout{i}_1").position), Vector3.up);
                    drift = Mathf.Max(drift, Mathf.Abs(Vector3.Dot(hips.InverseTransformPoint(ends[i].position) - endsRest[i], Vector3.Cross(Vector3.up, outward.normalized))));
                }
                var back = tips[4].Item2;
                float angle = Vector3.Angle(back.up, Vector3.down);
                low = Mathf.Min(low, angle); high = Mathf.Max(high, angle);
            }
            Time.captureFramerate = 60;
            try
            {
                Vector3 camRight = Camera.main.transform.right, camUp = Vector3.Cross(camRight, Vector3.up);
                var along = new Vector2(Vector3.Dot(Vector3.right, camRight), Vector3.Dot(Vector3.right, camUp)).normalized;
                var start = sim.Position;
                Set(pads[0].leftStick, along);
                for (int i = 0; i < 56; i++)
                {
                    yield return null;
                    Measure();
                    if (i >= 24 && i < 52 && i % 7 == 3) { Close(lens, $"e-course{i}-cote", agent.transform.position + Vector3.up * 0.95f, agent.transform.forward, 5.6f, 6f, 90f); Close(lens, $"f-course{i}-face", agent.transform.position + Vector3.up * 0.95f, agent.transform.forward, 5.6f, 14f, 25f); Close(lens, $"g-course{i}-dos", agent.transform.position + Vector3.up * 0.95f, agent.transform.forward, 5.6f, 25f, 200f); }
                }
                float ran = Vector3.Distance(sim.Position, start);
                Assert.Greater(ran, 3f, "the player did run");
                float runLow = low, runHigh = high;
                Press(pads[0].buttonSouth); yield return null; Release(pads[0].buttonSouth);
                for (int i = 0; i < 24; i++)
                {
                    yield return null;
                    Measure();
                    if (i == 3 || i == 8 || i == 14) Close(lens, $"h-dash{i:00}", agent.transform.position + Vector3.up * 0.8f, agent.transform.forward, 5.6f, 14f, 60f);
                }
                Set(pads[0].leftStick, Vector2.zero);
                for (int i = 0; i < 30; i++) yield return null;
                sim.Teleport(new Vector3(9.2f, 1f, 7.4f));
                for (int i = 0; i < 40; i++) yield return null;
                Press(pads[0].buttonWest); yield return null; Release(pads[0].buttonWest);
                for (int i = 0; i < 20; i++)
                {
                    yield return null;
                    Measure();
                    if (i == 3 || i == 6 || i == 9) Close(lens, $"i-frappe{i:00}", agent.transform.position + Vector3.up * 0.95f, agent.transform.forward, 5.6f, 14f, 20f);
                }
                for (int i = 0; i < 40; i++) yield return null;
                world.DealDirectDamage(0, sim.Id, 10000f, CanapRena.Core.Augmentations.AugTag.None);
                for (int i = 0; i < 90; i++) yield return null;
                Close(lens, "j-mort", agent.transform.position + Vector3.up * 0.3f, agent.transform.forward, 5.6f, 40f, 60f);
                Debug.Log($"[HeroCloth] skirt to the axis of a thigh at least {closest:0.000} m, back of the skirt {runLow:0} to {runHigh:0} degrees from the vertical on the run, tip at most {farthest:0.00} m from the hips, sash ends sideways at most {drift:0.000} m");
            }
            finally { Time.captureFramerate = 0; }
            Assert.Greater(closest, 0.06f, "the legs do not go through the skirt");
            Assert.Greater(high - low, 8f, "the skirt moves");
            Assert.Less(farthest, 0.75f, "and stays on the body");
            yield return Unload();
        }

        static float Distance(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        void Close(Camera lens, string name, Vector3 target, Vector3 forward, float distance, float up, float side)
        {
            if (string.IsNullOrEmpty(CaptureFolder)) return;
            Directory.CreateDirectory(CaptureFolder);
            int w = name.StartsWith("a-") ? 1600 : 900, h = 900;
            var from = Quaternion.AngleAxis(side, Vector3.up) * Quaternion.LookRotation(forward) * Quaternion.Euler(-up, 0f, 0f) * Vector3.forward;
            lens.transform.position = target + from * distance;
            lens.transform.LookAt(target);
            lens.nearClipPlane = 0.1f;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            lens.targetTexture = rt;
            lens.Render();
            lens.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(CaptureFolder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
