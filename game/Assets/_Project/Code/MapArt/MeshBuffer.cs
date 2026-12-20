using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.MapArt
{
    /// <summary>What a triangle is made of: index in the tables of <see cref="StreetPalette"/>, carried in uv.x.</summary>
    public enum Paint : byte
    {
        None = 0, Pave = 1, WoodFloor = 2, Plaster = 3, PlasterDark = 4, Crate = 5, Tread = 6,
        RoofBlue = 7, RoofPurple = 8, RoofGreen = 9, Window = 10, Lantern = 11, Post = 12, City = 13, CityWindow = 14, Bronze = 15,
    }

    /// <summary>Growing triangle list, usable on a worker thread; <see cref="ToMesh"/> on the main thread only.</summary>
    public sealed class MeshBuffer
    {
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Paints = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public int Add(Vector3 p, Vector3 n, Paint paint)
        {
            Positions.Add(p);
            Normals.Add(n);
            Paints.Add(new Vector2((int)paint, 0f));
            return Positions.Count - 1;
        }

        /// <summary>Flat polygon, clockwise seen from its front (Unity winding).</summary>
        public void Face(Paint paint, params Vector3[] p)
        {
            var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            int first = Positions.Count;
            for (int i = 0; i < p.Length; i++) Add(p[i], n, paint);
            for (int i = 2; i < p.Length; i++) { Triangles.Add(first); Triangles.Add(first + i - 1); Triangles.Add(first + i); }
        }

        public void Box(Vector3 min, Vector3 max, Paint paint)
        {
            Vector3 a = min, b = max;
            Face(paint, new Vector3(a.x, b.y, a.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, a.z));
            Face(paint, new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z), new Vector3(a.x, a.y, b.z));
            Face(paint, new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, a.y, a.z));
            Face(paint, new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, a.y, b.z));
            Face(paint, new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, a.y, a.z));
            Face(paint, new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, a.y, b.z));
        }

        /// <summary>Extrudes a profile given in (z, y) from x0 to x1. The profile turns clockwise seen from -X.</summary>
        public void ExtrudeX(Paint paint, float x0, float x1, bool caps, params Vector2[] zy)
        {
            int n = zy.Length;
            Vector3 P(float x, int i) => new Vector3(x, zy[i % n].y, zy[i % n].x);
            for (int i = 0; i < n; i++) Face(paint, P(x0, i), P(x1, i), P(x1, i + 1), P(x0, i + 1));
        }

        /// <summary>Surface of revolution around the vertical axis; profile = (radius, y) from bottom to top.</summary>
        public void Lathe(Vector3 foot, Vector2[] profile, int segments, Paint paint)
        {
            int first = Positions.Count, rows = profile.Length;
            for (int r = 0; r < rows; r++)
            {
                var d = profile[Mathf.Min(r + 1, rows - 1)] - profile[Mathf.Max(r - 1, 0)];
                for (int s = 0; s <= segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments, c = Mathf.Cos(a), q = Mathf.Sin(a);
                    Add(foot + new Vector3(c * profile[r].x, profile[r].y, q * profile[r].x), new Vector3(c * d.y, -d.x, q * d.y).normalized, paint);
                }
            }
            for (int r = 0; r < rows - 1; r++)
                for (int s = 0; s < segments; s++)
                {
                    int i = first + r * (segments + 1) + s, j = i + segments + 1;
                    Triangles.AddRange(new[] { i, j, i + 1, i + 1, j, j + 1 });
                }
        }

        public void Sphere(Vector3 centre, float radius, float stretchY, Paint paint)
        {
            var p = new Vector2[7];
            for (int i = 0; i < p.Length; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.PI * i / (p.Length - 1);
                p[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * stretchY);
            }
            Lathe(centre, p, 10, paint);
        }

        public void Append(MeshBuffer o)
        {
            int first = Positions.Count;
            Positions.AddRange(o.Positions);
            Normals.AddRange(o.Normals);
            Paints.AddRange(o.Paints);
            for (int i = 0; i < o.Triangles.Count; i++) Triangles.Add(o.Triangles[i] + first);
        }

        public Mesh ToMesh(string name, Mesh reuse = null)
        {
            var m = reuse != null ? reuse : new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.Clear();
            m.indexFormat = Positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(Positions);
            m.SetNormals(Normals);
            m.SetUVs(0, Paints);
            m.SetTriangles(Triangles, 0);
            return m;
        }
    }

    /// <summary>1 m cells of paint around a piece of the map. <see cref="Ghost"/> = solid of somebody else: shapes the surface, draws nothing.</summary>
    public sealed class CellGrid
    {
        public const byte Ghost = 255;
        public readonly int X0, Y0, Z0, NX, NY, NZ;
        public readonly byte[] Cells;

        public CellGrid(int x0, int y0, int z0, int nx, int ny, int nz)
        {
            X0 = x0; Y0 = y0; Z0 = z0; NX = nx; NY = ny; NZ = nz;
            Cells = new byte[nx * ny * nz];
        }

        public void Set(int x, int y, int z, byte t) => Cells[(x - X0) + NX * ((y - Y0) + NY * (z - Z0))] = t;

        /// <summary>Local coordinates, 0 outside.</summary>
        public byte Local(int i, int j, int k) => i < 0 || j < 0 || k < 0 || i >= NX || j >= NY || k >= NZ ? (byte)0 : Cells[i + NX * (j + NY * k)];
    }

    /// <summary>
    /// Turns a <see cref="CellGrid"/> into a smooth hand-made looking surface (naive surface nets, port of docs/art/map/src/monde.js).
    /// Pure: same cells at the same place give the same vertices, so two neighbours built apart still meet exactly.
    /// </summary>
    public static class SurfaceNets
    {
        const int N = 4;               // samples per metre
        const float Sharp = 3.2f;      // how square the built edges stay
        const float Wobble = 0.16f;    // unevenness of the surface

        public static float Noise(float x, float y, float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z);
            float f = x - i, g = y - j, h = z - k;
            f = f * f * (3f - 2f * f); g = g * g * (3f - 2f * g); h = h * h * (3f - 2f * h);
            float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(Hash(i, j, k), Hash(i + 1, j, k), f), L(Hash(i, j + 1, k), Hash(i + 1, j + 1, k), f), g),
                     L(L(Hash(i, j, k + 1), Hash(i + 1, j, k + 1), f), L(Hash(i, j + 1, k + 1), Hash(i + 1, j + 1, k + 1), f), g), h);
        }

        static float Hash(int x, int y, int z)
        {
            uint h = unchecked((uint)(x * 374761393 + y * 668265263 + z * 1274126177));
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }

        static float Edge(float t) => Mathf.Clamp01((t - 0.5f) * Sharp + 0.5f);

        public static void Build(CellGrid g, MeshBuffer into)
        {
            const float s = 1f / N;
            int nx = g.NX * N + 1, ny = g.NY * N + 1, nz = g.NZ * N + 1, row = nx, slab = nx * ny;
            var f = new float[nx * ny * nz];
            int p = 0;
            for (int z = 0; z < nz; z++)
            {
                float c = z * s - 0.5f; int k = Mathf.FloorToInt(c); float h = Edge(c - k);
                for (int y = 0; y < ny; y++)
                {
                    float b = y * s - 0.5f; int j = Mathf.FloorToInt(b); float v = Edge(b - j);
                    for (int x = 0; x < nx; x++, p++)
                    {
                        float a = x * s - 0.5f; int i = Mathf.FloorToInt(a);
                        int v0 = g.Local(i, j, k) > 0 ? 1 : 0, v1 = g.Local(i + 1, j, k) > 0 ? 1 : 0, v2 = g.Local(i, j + 1, k) > 0 ? 1 : 0, v3 = g.Local(i + 1, j + 1, k) > 0 ? 1 : 0;
                        int v4 = g.Local(i, j, k + 1) > 0 ? 1 : 0, v5 = g.Local(i + 1, j, k + 1) > 0 ? 1 : 0, v6 = g.Local(i, j + 1, k + 1) > 0 ? 1 : 0, v7 = g.Local(i + 1, j + 1, k + 1) > 0 ? 1 : 0;
                        int sum = v0 + v1 + v2 + v3 + v4 + v5 + v6 + v7;
                        if (sum == 0) { f[p] = 0.5f; continue; }
                        if (sum == 8) { f[p] = -0.5f; continue; }
                        float u = Edge(a - i);
                        float r0 = v0 + (v1 - v0) * u, r1 = v2 + (v3 - v2) * u, r2 = v4 + (v5 - v4) * u, r3 = v6 + (v7 - v6) * u;
                        float q0 = r0 + (r1 - r0) * v, q1 = r2 + (r3 - r2) * v;
                        float X = g.X0 + x * s, Y = g.Y0 + y * s, Z = g.Z0 + z * s;
                        f[p] = 0.5f - (q0 + (q1 - q0) * h) + (Noise(X * 0.9f + 3f, Y * 0.9f, Z * 0.9f) - 0.5f) * Wobble + (Noise(X * 2.3f, Y * 2.3f + 5f, Z * 2.3f) - 0.5f) * Wobble * 0.5f;
                    }
                }
            }

            var id = new int[f.Length];
            var pos = new List<Vector3>();
            var val = new float[8];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int c0 = x + nx * (y + ny * z), neg = 0;
                        for (int j = 0; j < 8; j++)
                        {
                            val[j] = f[c0 + (j & 1) + ((j >> 1) & 1) * row + (j >> 2) * slab];
                            if (val[j] < 0f) neg++;
                        }
                        if (neg == 0 || neg == 8) continue;
                        float a = 0f, b = 0f, c = 0f; int e = 0;
                        for (int j = 0; j < 8; j++)
                            for (int ax = 0; ax < 3; ax++)
                            {
                                if (((j >> ax) & 1) != 0) continue;
                                float A = val[j], B = val[j | (1 << ax)];
                                if (A < 0f == B < 0f) continue;
                                float t = A / (A - B);
                                a += (j & 1) + (ax == 0 ? t : 0f);
                                b += ((j >> 1) & 1) + (ax == 1 ? t : 0f);
                                c += (j >> 2) + (ax == 2 ? t : 0f);
                                e++;
                            }
                        pos.Add(new Vector3(g.X0 + (x + a / e) * s, g.Y0 + (y + b / e) * s, g.Z0 + (z + c / e) * s));
                        id[c0] = pos.Count; // + 1, 0 = none
                    }

            var quads = new List<int>();
            var owner = new List<byte>();
            var normals = new Vector3[pos.Count];
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int c0 = x + nx * (y + ny * z);
                        bool inside = f[c0] < 0f;
                        for (int ax = 0; ax < 3; ax++)
                        {
                            int step = ax == 0 ? 1 : ax == 1 ? row : slab;
                            if (inside == f[c0 + step] < 0f) continue;
                            int u = ax == 0 ? row : ax == 1 ? slab : 1, o = ax == 0 ? slab : ax == 1 ? 1 : row;
                            int q0 = id[c0] - 1, q1 = id[c0 - u] - 1, q2 = id[c0 - u - o] - 1, q3 = id[c0 - o] - 1;
                            if (q0 < 0 || q1 < 0 || q2 < 0 || q3 < 0) continue;
                            if (!inside) { int t = q1; q1 = q3; q3 = t; }
                            // left-handed space: the winding of the three.js version is mirrored
                            var n = Vector3.Cross(pos[q2] - pos[q0], pos[q3] - pos[q1]);
                            float want = inside ? 1f : -1f;
                            if ((ax == 0 ? n.x : ax == 1 ? n.y : n.z) * want < 0f) { n = -n; int t = q1; q1 = q3; q3 = t; }
                            normals[q0] += n; normals[q1] += n; normals[q2] += n; normals[q3] += n;
                            float cx = (inside || ax != 0 ? x : x + 1) * s, cy = (inside || ax != 1 ? y : y + 1) * s, cz = (inside || ax != 2 ? z : z + 1) * s;
                            byte best = Nearest(g, cx, cy, cz);
                            if (best == CellGrid.Ghost || best == 0) continue;
                            quads.Add(q0); quads.Add(q1); quads.Add(q2); quads.Add(q3);
                            owner.Add(best);
                        }
                    }

            var remap = new Dictionary<int, int>();
            for (int q = 0; q < owner.Count; q++)
            {
                int V(int corner)
                {
                    int v = quads[q * 4 + corner], key = v * 256 + owner[q];
                    if (!remap.TryGetValue(key, out int n)) remap[key] = n = into.Add(pos[v], normals[v].normalized, (Paint)owner[q]);
                    return n;
                }
                int a = V(0), b = V(1), c = V(2), d = V(3);
                into.Triangles.Add(a); into.Triangles.Add(b); into.Triangles.Add(c);
                into.Triangles.Add(a); into.Triangles.Add(c); into.Triangles.Add(d);
            }
        }

        // The solid cell whose centre is the closest (largest axis distance) to an inside sample.
        static byte Nearest(CellGrid g, float x, float y, float z)
        {
            int ci = Mathf.FloorToInt(x), cj = Mathf.FloorToInt(y), ck = Mathf.FloorToInt(z);
            float best = 9f; byte found = 0;
            for (int k = -1; k < 2; k++)
                for (int j = -1; j < 2; j++)
                    for (int i = -1; i < 2; i++)
                    {
                        byte t = g.Local(ci + i, cj + j, ck + k);
                        if (t == 0) continue;
                        float d = Mathf.Max(Mathf.Abs(ci + i + 0.5f - x), Mathf.Max(Mathf.Abs(cj + j + 0.5f - y), Mathf.Abs(ck + k + 0.5f - z)));
                        if (d < best - 1e-4f) { best = d; found = t; }
                    }
            return found;
        }
    }
}
