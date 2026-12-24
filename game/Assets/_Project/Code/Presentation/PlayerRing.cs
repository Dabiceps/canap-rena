using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The coloured band around the feet of a player: laid on the real ground every image (<see cref="GroundRing"/>), inside the white one of the interface.</summary>
    [DefaultExecutionOrder(100)]
    sealed class PlayerRing : MonoBehaviour
    {
        const int Segments = GroundRing.Ways;
        const float Inner = 0.55f, Outer = 0.78f, Whole = 0.92f, Lift = 0.04f; // Whole = the outer edge of the white ring: both leave the wall together

        readonly Vector3[] _at = new Vector3[(Segments + 1) * 2];
        readonly float[] _reach = new float[GroundRing.Ways];
        Mesh _mesh;
        Material _material;

        public static void Create(PlayerAgent agent, Color color)
        {
            var go = new GameObject("PlayerRing");
            go.transform.SetParent(agent.transform, false);
            var ring = go.AddComponent<PlayerRing>();
            ring._mesh = new Mesh { name = "PlayerRing", hideFlags = HideFlags.DontSave };
            ring._mesh.MarkDynamic();
            var tri = new int[Segments * 6];
            for (int s = 0; s < Segments; s++)
            {
                int b = s * 2, t = s * 6;
                tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 3;
                tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
            }
            ring._mesh.vertices = ring._at;
            ring._mesh.triangles = tri;
            ring._mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            go.AddComponent<MeshFilter>().sharedMesh = ring._mesh;
            ring._material = new Material(Resources.Load<Shader>("GroundRing")) { name = "PlayerRing", hideFlags = HideFlags.DontSave };
            ring._material.SetColor("_BaseColor", color);
            ring._material.SetFloat("_Lit", 1f);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = ring._material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            var host = GameplayWorldHost.Instance;
            var terrain = host != null && host.World != null ? host.World.Terrain : null;
            var feet = transform.parent.position;
            transform.SetPositionAndRotation(feet, Quaternion.identity);
            GroundRing.Fill(terrain, feet, Whole, _reach);
            for (int s = 0; s <= Segments; s++)
            {
                float a = Mathf.PI * 2f * s / Segments, x = Mathf.Cos(a), z = Mathf.Sin(a), k = GroundRing.At(_reach, a) / Whole;
                for (int e = 0; e < 2; e++)
                {
                    float r = (e == 0 ? Inner : Outer) * k;
                    _at[s * 2 + e] = new Vector3(x * r, GroundRing.Height(terrain, feet, x * r, z * r) + Lift, z * r);
                }
            }
            _mesh.vertices = _at;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_material != null) Destroy(_material); }
    }
}
