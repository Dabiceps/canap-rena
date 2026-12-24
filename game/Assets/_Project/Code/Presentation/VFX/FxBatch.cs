using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.Presentation
{
    /// <summary>One mesh rebuilt at each image in fixed buffers: every quad of a layer is one draw call, and nothing is allocated.</summary>
    public sealed class FxBatch : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public Vector3 P; public Vector4 A, B, C, D; }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        readonly Mesh _mesh;
        readonly Material _material;
        readonly GameObject _go;
        readonly MeshRenderer _renderer;
        readonly int _capacity;
        NativeArray<Vertex> _vertices;
        Vertex _v;

        public int Count { get; private set; }

        public FxBatch(Transform parent, string name, int capacity, int queue, float bias)
        {
            _capacity = capacity;
            _vertices = new NativeArray<Vertex>(capacity * 4, Allocator.Persistent);
            _mesh = new Mesh { name = name, indexFormat = capacity * 4 > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(capacity * 4,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4));
            _mesh.SetIndexBufferParams(capacity * 6, IndexFormat.UInt16);
            var indices = new ushort[capacity * 6];
            for (int q = 0; q < capacity; q++)
            {
                int i = q * 6, v = q * 4;
                indices[i] = (ushort)v; indices[i + 1] = (ushort)(v + 1); indices[i + 2] = (ushort)(v + 2);
                indices[i + 3] = (ushort)v; indices[i + 4] = (ushort)(v + 2); indices[i + 5] = (ushort)(v + 3);
            }
            _mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quiet);
            _mesh.subMeshCount = 1;
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Quiet);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f); // the vertices are in world space: never culled, and it costs nothing when empty

            var shader = Resources.Load<Shader>("CombatFx");
            _material = new Material(shader) { name = name, renderQueue = queue };
            _material.SetFloat("_Bias", bias);
            _material.SetFloat("_Under", bias < 0f ? 6f : 8f); // on the ground: under the characters
            _go = new GameObject(name);
            _go.transform.SetParent(parent, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = true;
            _renderer.enabled = false;
        }

        public void Begin() => Count = 0;

        /// <summary>What the next quads share: the shape, its age (0-1), its opacity, its own light, its colours (linear).</summary>
        public void Style(FxShape shape, float seed, float age, float alpha, float own, float ratio, Vector3 color, float lit, Vector3 second, float param)
        {
            _v.A = new Vector4(0f, 0f, (float)shape, seed);
            _v.B = new Vector4(age, alpha, own, ratio);
            _v.C = new Vector4(color.x, color.y, color.z, lit);
            _v.D = new Vector4(second.x, second.y, second.z, param);
        }

        public void Quad(in Vector3 center, in Vector3 right, in Vector3 up)
            => Quad(center - right - up, center + right - up, center + right + up, center - right + up, -1f, 1f, -1f, 1f);

        /// <summary>Four corners: (u0, v0), (u1, v0), (u1, v1), (u0, v1).</summary>
        public void Quad(in Vector3 a, in Vector3 b, in Vector3 c, in Vector3 d, float u0, float u1, float v0, float v1)
        {
            if (Count >= _capacity) return;
            int i = Count++ * 4;
            _v.P = a; _v.A.x = u0; _v.A.y = v0; _vertices[i] = _v;
            _v.P = b; _v.A.x = u1; _vertices[i + 1] = _v;
            _v.P = c; _v.A.y = v1; _vertices[i + 2] = _v;
            _v.P = d; _v.A.x = u0; _vertices[i + 3] = _v;
        }

        public void End()
        {
            if (_renderer == null) return;
            bool any = Count > 0;
            if (_renderer.enabled != any) _renderer.enabled = any;
            if (!any) return;
            _mesh.SetVertexBufferData(_vertices, 0, 0, Count * 4, 0, Quiet);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * 6) { vertexCount = Count * 4, bounds = _mesh.bounds }, Quiet);
        }

        public void Dispose()
        {
            if (_vertices.IsCreated) _vertices.Dispose();
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_material != null) UnityEngine.Object.Destroy(_material);
        }
    }
}
