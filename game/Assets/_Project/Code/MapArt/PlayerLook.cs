using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Toon characters with an outline (look C) on whatever mesh the agent carries. Waits until the presentation has tinted the agent
    /// (its "PlayerRing" exists), then replaces the body materials once. Effects (particles, trails, lines) are left alone.
    /// </summary>
    static class PlayerLook
    {
        const string Outline = "LookOutline", Ring = "PlayerRing";
        static readonly Material[] Bodies = new Material[PlayerPalette.Count], Outlines = new Material[PlayerPalette.Count];
        static float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _next = 0f;
            System.Array.Clear(Bodies, 0, PlayerPalette.Count);
            System.Array.Clear(Outlines, 0, PlayerPalette.Count);
        }

        public static void Tick()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            foreach (var a in Object.FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None))
                if (a.Simulation != null && a.transform.Find(Ring) != null) Apply(a.transform, ((a.Simulation.Id % 4) + 4) % 4);
        }

        static void Apply(Transform root, int id)
        {
            if (HeroBody.Wear(root, id, Ring)) return;
            int ci = PlayerPalette.IndexOf(id);
            if (Bodies[ci] == null) Build(id);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == Ring || r.name == Outline || r.sharedMaterial == Bodies[ci]) continue;
                r.sharedMaterial = Bodies[ci];
                if (r.transform.Find(Outline) != null) continue;
                var o = new GameObject(Outline);
                o.transform.SetParent(r.transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                var or = o.AddComponent<MeshRenderer>();
                or.sharedMaterial = Outlines[ci];
                or.shadowCastingMode = ShadowCastingMode.Off;
                or.receiveShadows = false;
            }
        }

        static void Build(int id)
        {
            int ci = PlayerPalette.IndexOf(id);
            var color = PlayerPalette.Get(id);
            var body = new Material(Resources.Load<Material>("LookTestShader_B").shader) { name = "Street_Player" + id };
            body.SetColor("_BaseColor", color);
            body.SetColor("_ShadowTint", new Color(0.62f, 0.62f, 0.85f)); // readable in the shade
            body.SetFloat("_SideDarken", 0.2f);
            body.SetFloat("_RimStrength", 0.4f);
            body.SetColor("_RimColor", new Color32(0xFF, 0xC7, 0x7A, 0xFF));
            body.SetFloat("_SpecStrength", 0.35f);
            Bodies[ci] = body;
            var line = new Material(Resources.Load<Material>("LookTestShader_Outline").shader) { name = "Street_Outline" + id };
            line.SetColor("_OutlineColor", Color.Lerp(new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f), new Color32(0x2B, 0x2A, 0x3A, 0xFF), 0.5f));
            line.SetFloat("_OutlineWidth", 2.5f);
            line.SetFloat("_Radial", 1f);
            Outlines[ci] = line;
        }
    }
}
