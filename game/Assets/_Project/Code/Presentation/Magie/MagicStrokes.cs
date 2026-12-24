using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Lines drawn by hand: a chain of points, each with its own width, joined without a gap whatever the angle. One mesh, one draw for all of them.
    /// Fill the chain (<see cref="Open"/>, <see cref="To"/>), then lay it whole or in pieces (<see cref="Lay"/>).
    /// </summary>
    sealed class MagicStrokes
    {
        const int MaxParts = 1800, MaxPoints = 256;

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 P; public Vector4 Info; } // x, y = side and weight (divided in the shader: straight at the points), z = half width, w = strength

        readonly Vector3[] _p = new Vector3[MaxPoints];
        readonly float[] _w = new float[MaxPoints], _s = new float[MaxPoints];
        readonly Mesh _mesh;
        readonly Material _material;
        readonly MeshRenderer _renderer;
        NativeArray<Corner> _corners;
        int _n, _drawn;
        Vector3 _eye;

        /// <summary>Length of the open chain.</summary>
        public float Length => _n > 0 ? _s[_n - 1] : 0f;
        public int Drawn => _drawn;

        public MagicStrokes(Transform root)
        {
            _corners = new NativeArray<Corner>(MaxParts * 4, Allocator.Persistent);
            _mesh = new Mesh { name = "MagicStrokes", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(MaxParts * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
            var index = new ushort[MaxParts * 6];
            for (int i = 0; i < MaxParts; i++) { int v = i * 4, t = i * 6; index[t] = (ushort)v; index[t + 1] = (ushort)(v + 2); index[t + 2] = (ushort)(v + 1); index[t + 3] = (ushort)(v + 1); index[t + 4] = (ushort)(v + 2); index[t + 5] = (ushort)(v + 3); }
            _mesh.SetIndexBufferParams(index.Length, IndexFormat.UInt16);
            _mesh.SetIndexBufferData(index, 0, 0, index.Length);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            var go = new GameObject("MagicStrokes");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _material = new Material(Resources.Load<Shader>("Magie/MagicStroke")) { name = "Magic_Stroke", hideFlags = HideFlags.DontSave };
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingOrder = 6;
            _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (_corners.IsCreated) _corners.Dispose();
            Object.Destroy(_mesh); Object.Destroy(_material);
        }

        public void Begin(Vector3 eye) { _eye = eye; _drawn = 0; _n = 0; }
        public void Open() => _n = 0;

        /// <summary>Next point of the chain; <paramref name="width"/> = full width there.</summary>
        public void To(Vector3 p, float width)
        {
            if (_n >= MaxPoints) return;
            float s = 0f;
            if (_n > 0) { s = (p - _p[_n - 1]).magnitude; if (s < 0.012f) return; s += _s[_n - 1]; }
            _p[_n] = p; _w[_n] = width; _s[_n++] = s;
        }

        /// <summary>Lays the part of the chain between two lengths. <paramref name="point"/> = length over which each cut end comes to a point; 0 = cut square.</summary>
        public void Lay(float from, float to, float wide, float strength, float pointIn, float pointOut, float lift = 0f)
        {
            from = Mathf.Max(0f, from); to = Mathf.Min(Length, to);
            if (_n < 2 || to - from < 0.02f || strength <= 0.01f || wide <= 0.01f) return;
            int i = 0;
            while (i < _n - 2 && _s[i + 1] <= from) i++;
            float at = from; bool first = true; Vector3 a = default, al = default; float aw = 0f;
            for (int guard = 0; guard < MaxPoints * 3 && _drawn < MaxParts; guard++)
            {
                float k = Mathf.Clamp01((at - _s[i]) / Mathf.Max(1e-4f, _s[i + 1] - _s[i]));
                var p = Vector3.Lerp(_p[i], _p[i + 1], k); p.y += lift;
                float w = Mathf.Lerp(_w[i], _w[i + 1], k) * wide;
                if (pointIn > 0f) w *= Mathf.Clamp01((at - from) / pointIn);
                if (pointOut > 0f) w *= Mathf.Clamp01((to - at) / pointOut);
                var side = Across(i, k, p);
                if (!first) Part(a, al, aw, p, side, w, strength);
                first = false; a = p; al = side; aw = w;
                if (at >= to - 1e-4f) break;
                float next = Mathf.Min(to, _s[i + 1]); // stops at each point of the chain, and where a tip begins or ends
                if (pointIn > 0f && at < from + pointIn - 1e-4f) next = Mathf.Min(next, from + pointIn);
                if (pointOut > 0f && at < to - pointOut - 1e-4f) next = Mathf.Min(next, to - pointOut);
                at = next;
                if (at >= _s[i + 1] - 1e-5f && i < _n - 2) i++;
            }
        }

        // Direction across the line, as the eye sees it; on a point of the chain, halfway between its two sides and a little longer (no gap, no overlap).
        Vector3 Across(int i, float k, Vector3 p)
        {
            var view = (p - _eye).normalized; Vector3 here = Flat(_p[i + 1] - _p[i], view), other = here;
            if (k <= 1e-4f && i > 0) other = Flat(_p[i] - _p[i - 1], view);
            else if (k >= 1f - 1e-4f && i < _n - 2) other = Flat(_p[i + 2] - _p[i + 1], view);
            var mean = here + other;
            if (mean.sqrMagnitude < 0.05f) mean = here;
            mean.Normalize();
            return Vector3.Cross(view, mean) * Mathf.Min(1.7f, 1f / Mathf.Max(0.3f, Vector3.Dot(mean, here)));
        }

        static Vector3 Flat(Vector3 v, Vector3 view) => (v - view * Vector3.Dot(v, view)).normalized;

        void Part(Vector3 a, Vector3 sa, float wa, Vector3 b, Vector3 sb, float wb, float strength)
        {
            if (_drawn >= MaxParts) return;
            int v = _drawn++ * 4; float ha = Mathf.Max(wa * 0.5f, 1e-4f), hb = Mathf.Max(wb * 0.5f, 1e-4f);
            _corners[v] = new Corner { P = a - sa * ha, Info = new Vector4(-ha, ha, ha, strength) };
            _corners[v + 1] = new Corner { P = a + sa * ha, Info = new Vector4(ha, ha, ha, strength) };
            _corners[v + 2] = new Corner { P = b - sb * hb, Info = new Vector4(-hb, hb, hb, strength) };
            _corners[v + 3] = new Corner { P = b + sb * hb, Info = new Vector4(hb, hb, hb, strength) };
        }

        public void End()
        {
            bool any = _drawn > 0;
            if (_renderer.enabled != any) _renderer.enabled = any;
            if (!any) return;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            _mesh.SetVertexBufferData(_corners, 0, 0, _drawn * 4, 0, quiet);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _drawn * 6), quiet);
        }

        public void Hide() { _drawn = 0; _n = 0; _renderer.enabled = false; }
    }
}
