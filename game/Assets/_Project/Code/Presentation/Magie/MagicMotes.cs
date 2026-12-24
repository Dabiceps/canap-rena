using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.Presentation
{
    /// <summary>Numbers read by MagicMote.shader.</summary>
    enum Mote { FireDrop = 0, Dust = 1, IceChip = 2, WaterDrop = 3, Leaf = 4, Spark = 5, Grit = 6, InkDrop = 7, Glow = 8, Billow = 9 }

    /// <summary>Every small flying thing of the spells: one fixed list, one mesh, one draw. The oldest gives its place when the list is full.</summary>
    sealed class MagicMotes
    {
        public const int Max = 900;

        struct One
        {
            public Mote Kind;
            public Vector3 P, V;
            public float Age, Life, Size, Stretch, Gravity, Drag, Floor, Spin, Seed, Grow;
            public Color Color;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 P; public Vector4 C; public Vector2 Uv; public Vector3 Info; }

        readonly One[] _all = new One[Max];
        readonly Mesh _mesh;
        readonly Material _material;
        readonly MeshRenderer _renderer;
        NativeArray<Corner> _corners;
        int _count, _drawn;
        uint _seed = 7919u;

        public int Alive => _count;

        public MagicMotes(Transform root)
        {
            _corners = new NativeArray<Corner>(Max * 4, Allocator.Persistent);
            _mesh = new Mesh { name = "MagicMotes", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(Max * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3));
            var index = new ushort[Max * 6];
            for (int i = 0; i < Max; i++) { int v = i * 4, t = i * 6; index[t] = (ushort)v; index[t + 1] = (ushort)(v + 2); index[t + 2] = (ushort)(v + 1); index[t + 3] = (ushort)(v + 1); index[t + 4] = (ushort)(v + 2); index[t + 5] = (ushort)(v + 3); }
            _mesh.SetIndexBufferParams(index.Length, IndexFormat.UInt16);
            _mesh.SetIndexBufferData(index, 0, 0, index.Length);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            var go = new GameObject("MagicMotes");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _material = new Material(Resources.Load<Shader>("Magie/MagicMote")) { name = "Magic_Mote", hideFlags = HideFlags.DontSave };
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingOrder = 8;
            _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_corners.IsCreated) _corners.Dispose();
            Object.Destroy(_mesh); Object.Destroy(_material);
        }

        public float Rand() { _seed = _seed * 1664525u + 1013904223u; return (_seed >> 8) / 16777216f; }
        public float Rand(float a, float b) => a + (b - a) * Rand();
        public Vector3 Around(float up) => new Vector3(Rand(-1f, 1f), Rand(0f, up), Rand(-1f, 1f));

        /// <summary><paramref name="stretch"/> = length over width, along the flight; 0 = turned at random. <paramref name="grow"/> = times its size at the end of its life.</summary>
        public void Emit(Mote kind, Vector3 p, Vector3 v, float size, float life, Color color, float stretch = 0f, float gravity = 0f, float drag = 0f, float floor = -1000f, float grow = 1f)
        {
            int at = _count;
            if (_count < Max) _count++;
            else { at = 0; for (int i = 1; i < Max; i++) if (_all[i].Life - _all[i].Age < _all[at].Life - _all[at].Age) at = i; } // the one nearest to its end
            float s = Rand();
            _all[at] = new One { Kind = kind, P = p, V = v, Size = size, Life = Mathf.Max(0.02f, life), Color = color, Stretch = stretch, Gravity = gravity, Drag = drag, Floor = floor, Grow = grow, Seed = s, Spin = (s - 0.5f) * 14f };
        }

        public void Clear() { _count = 0; _drawn = 0; _renderer.enabled = false; }

        public void Tick(float dt)
        {
            for (int i = 0; i < _count; i++)
            {
                ref var m = ref _all[i];
                m.Age += dt;
                if (m.Age >= m.Life) { _all[i--] = _all[--_count]; continue; }
                m.V.y -= m.Gravity * dt;
                if (m.Drag > 0f) m.V *= Mathf.Exp(-m.Drag * dt);
                m.P += m.V * dt;
                if (m.P.y < m.Floor && m.V.y < 0f)
                {
                    m.P.y = m.Floor;
                    if (m.Kind == Mote.WaterDrop || m.Kind == Mote.InkDrop) m.Age = m.Life; // it lands: gone next image
                    else { m.V = new Vector3(m.V.x * 0.45f, -m.V.y * 0.32f, m.V.z * 0.45f); m.Spin *= 0.5f; }
                }
            }
            _drawn = 0;
        }

        Vector3 _right, _up, _eye;

        public void Look(Transform camera) { _right = camera.right; _up = camera.up; _eye = camera.position; }

        /// <summary>One for this image only (what turns with the tornado, what follows a body). Between Tick and End.</summary>
        public void Put(Mote kind, Vector3 p, Vector3 along, float size, float stretch, Color color, float seed, float life = 0f)
        {
            if (_drawn >= Max) return;
            Vector3 x, y;
            if (along.sqrMagnitude > 1e-6f)
            {
                var view = (p - _eye).normalized; // lying along the flight, facing the eye
                x = along - view * Vector3.Dot(along, view);
                x = x.sqrMagnitude > 1e-6f ? x.normalized : _right;
                y = Vector3.Cross(view, x);
                x *= Mathf.Max(1f, stretch);
            }
            else { x = _right; y = _up; }
            x *= size * 0.5f; y *= size * 0.5f;
            var c = new Vector4(color.r, color.g, color.b, color.a);
            var info = new Vector3((float)kind, seed, life);
            int v = _drawn++ * 4;
            _corners[v] = new Corner { P = p - x - y, C = c, Uv = new Vector2(-1f, -1f), Info = info };
            _corners[v + 1] = new Corner { P = p + x - y, C = c, Uv = new Vector2(1f, -1f), Info = info };
            _corners[v + 2] = new Corner { P = p - x + y, C = c, Uv = new Vector2(-1f, 1f), Info = info };
            _corners[v + 3] = new Corner { P = p + x + y, C = c, Uv = new Vector2(1f, 1f), Info = info };
        }

        public void End()
        {
            for (int i = 0; i < _count; i++)
            {
                ref var m = ref _all[i];
                float k = m.Age / m.Life, size = m.Size * Mathf.Lerp(1f, m.Grow, 1f - (1f - k) * (1f - k));
                var c = m.Color;
                if (m.Kind == Mote.Dust) c.a *= Mathf.Clamp01(k * 9f) * (1f - k) * (1f - k * 0.4f);
                else if (m.Kind == Mote.Glow) c.a *= 1f - k;
                else if (m.Kind == Mote.Billow) size *= Mathf.Min(1f, 0.35f + k * 9f); // it swells at once, then breaks up in the shader
                else size *= Mathf.Clamp01((1f - k) * 3f);
                var along = m.Stretch > 0f ? m.V : m.Kind == Mote.Dust || m.Kind == Mote.Glow || m.Kind == Mote.Billow ? Vector3.zero
                    : _right * Mathf.Cos(m.Seed * 6.28f + m.Spin * m.Age) + _up * Mathf.Sin(m.Seed * 6.28f + m.Spin * m.Age);
                Put(m.Kind, m.P, along, size, m.Stretch > 0f ? m.Stretch : 1f, c, m.Seed, k);
            }
            bool any = _drawn > 0;
            if (_renderer.enabled != any) _renderer.enabled = any;
            if (!any) return;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            _mesh.SetVertexBufferData(_corners, 0, 0, _drawn * 4, 0, quiet);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _drawn * 6), quiet);
        }
    }
}
