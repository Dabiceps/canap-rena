using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The few shapes the spell effects are drawn on, all built by code: quads, a tube for the curtains of fire, cut crystals and blocks, the grid of the wave, the ribbons of the wind.</summary>
    static class MagicMeshes
    {
        static Mesh Done(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = "Magic" + name, hideFlags = HideFlags.DontSave };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>One unit square: standing in XY, or lying in XZ. uv = -1..1.</summary>
        public static Mesh Quad(bool ground)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 - 0.5f, y = i / 2 - 0.5f;
                v.Add(ground ? new Vector3(x, 0f, y) : new Vector3(x, y, 0f)); n.Add(ground ? Vector3.up : Vector3.back); uv.Add(new Vector2(x, y) * 2f);
            }
            return Done(ground ? "Ground" : "Quad", v, n, uv, new List<int> { 0, 2, 1, 1, 2, 3 });
        }

        /// <summary>Open tube, radius 1, height 1: the shader gives it its slope and its flames.</summary>
        public static Mesh Tube(int sides)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= sides; i++)
                for (int k = 0; k < 2; k++)
                {
                    float a = 2f * Mathf.PI * i / sides;
                    v.Add(new Vector3(Mathf.Cos(a), k, Mathf.Sin(a))); n.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); uv.Add(new Vector2((float)i / sides, k));
                }
            for (int i = 0; i < sides * 2; i += 2) t.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
            var m = Done("Tube", v, n, uv, t);
            m.bounds = new Bounds(Vector3.up, new Vector3(12f, 4f, 12f)); // the shader widens it
            return m;
        }

        /// <summary>Grid 0-1 in uv only (the wave is shaped by its shader).</summary>
        public static Mesh Grid(int nx, int ny)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++) { v.Add(new Vector3((float)x / nx, 0f, (float)y / ny)); n.Add(Vector3.up); uv.Add(new Vector2((float)x / nx, (float)y / ny)); }
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++) { int i = y * (nx + 1) + x; t.AddRange(new[] { i, i + nx + 1, i + 1, i + 1, i + nx + 1, i + nx + 2 }); }
            var m = Done("Grid", v, n, uv, t);
            m.bounds = new Bounds(Vector3.zero, new Vector3(12f, 4f, 6f));
            return m;
        }

        /// <summary>Flat bands for the funnel: uv = along, across; normal.x = number of the band.</summary>
        public static Mesh Ribbons(int count, int steps)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int r = 0; r < count; r++)
                for (int s = 0; s <= steps; s++)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        if (s < steps && k < 0) { int i = v.Count; t.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 }); }
                        v.Add(new Vector3(r, k, s)); n.Add(new Vector3(r, 0f, 0f)); uv.Add(new Vector2((float)s / steps, k));
                    }
            var m = Done("Ribbons", v, n, uv, t);
            m.bounds = new Bounds(Vector3.up, new Vector3(6f, 5f, 6f));
            return m;
        }

        // ---- cut shapes: flat faces, uv.x = distance to the edge of the face, uv.y = tone of the face ----

        sealed class Cut
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> T = new List<int>();
            public Vector3 Inside;
            public System.Random Random;
            public float R(float a, float b) => a + (b - a) * (float)Random.NextDouble();

            public void Face(params Vector3[] p)
            {
                var c = Vector3.zero;
                foreach (var q in p) c += q / p.Length;
                float deep = float.MaxValue, tone = R(0f, 1f);
                for (int i = 0; i < p.Length; i++) { Vector3 a = p[i], e = p[(i + 1) % p.Length] - a; deep = Mathf.Min(deep, Vector3.Cross(c - a, e).magnitude / Mathf.Max(e.magnitude, 1e-4f)); }
                for (int i = 0; i < p.Length; i++)
                {
                    Vector3 a = p[i], b = p[(i + 1) % p.Length], n = Vector3.Cross(a - c, b - c).normalized;
                    if (Vector3.Dot(n, c - Inside) < 0f) { (a, b) = (b, a); n = -n; }
                    int at = V.Count;
                    V.Add(c); V.Add(a); V.Add(b); N.Add(n); N.Add(n); N.Add(n);
                    Uv.Add(new Vector2(deep, tone)); Uv.Add(new Vector2(0f, tone)); Uv.Add(new Vector2(0f, tone));
                    T.Add(at); T.Add(at + 1); T.Add(at + 2);
                }
            }

            public Mesh Mesh(string name) => Done(name, V, N, Uv, T);
        }

        /// <summary>A point of ice along +Y: one unit high, about one unit wide, unequal faces.</summary>
        public static Mesh Crystal(int seed, int sides, float shoulder)
        {
            var c = new Cut { Random = new System.Random(seed), Inside = new Vector3(0f, 0.4f, 0f) };
            var low = new Vector3[sides]; var mid = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * (i + c.R(-0.22f, 0.22f)) / sides; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                low[i] = d * c.R(0.30f, 0.38f); mid[i] = d * c.R(0.42f, 0.52f) + Vector3.up * (shoulder + c.R(-0.10f, 0.10f));
            }
            var tip = new Vector3(c.R(-0.08f, 0.08f), 1f, c.R(-0.08f, 0.08f));
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                c.Face(low[i], mid[i], mid[j]); c.Face(low[i], mid[j], low[j]);
                c.Face(mid[i], tip, mid[j]);
            }
            c.Face(low);
            return c.Mesh("Crystal" + seed);
        }

        /// <summary>Ice around a body: irregular, 2 units high, closed on top.</summary>
        public static Mesh Shell(int seed)
        {
            var c = new Cut { Random = new System.Random(seed), Inside = Vector3.up };
            const int sides = 7;
            float[] at = { 0f, 0.55f, 1.35f, 1.95f }, wide = { 0.62f, 0.58f, 0.50f, 0.26f };
            var rings = new Vector3[4][];
            for (int k = 0; k < 4; k++)
            {
                rings[k] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = 2f * Mathf.PI * (i + 0.5f * (k % 2) + c.R(-0.16f, 0.16f)) / sides;
                    rings[k][i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (wide[k] * c.R(0.9f, 1.12f)) + Vector3.up * (at[k] + (k == 0 ? 0f : c.R(-0.10f, 0.10f)));
                }
            }
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    if (k % 2 == 0) { c.Face(rings[k][i], rings[k + 1][i], rings[k][j]); c.Face(rings[k][j], rings[k + 1][i], rings[k + 1][j]); }
                    else { c.Face(rings[k][i], rings[k + 1][i], rings[k + 1][j]); c.Face(rings[k][i], rings[k + 1][j], rings[k][j]); }
                }
            c.Face(rings[3]);
            return c.Mesh("Shell");
        }

        /// <summary>A block cut by hand: one unit on each side, foot at y = 0, worn upper edges.</summary>
        public static Mesh Block(int seed, float rough)
        {
            var c = new Cut { Random = new System.Random(seed), Inside = new Vector3(0f, 0.5f, 0f) };
            Vector3[] low = new Vector3[4], high = new Vector3[4], top = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -0.5f : 0.5f, z = i < 2 ? -0.5f : 0.5f;
                low[i] = new Vector3(x, 0f, z) + new Vector3(c.R(-1f, 1f), 0f, c.R(-1f, 1f)) * rough * 0.4f;
                high[i] = new Vector3(x * c.R(0.96f, 1f), 0.90f + c.R(-1f, 1f) * rough, z * c.R(0.96f, 1f));
                top[i] = new Vector3(x * 0.86f, 1f + c.R(-1f, 0.3f) * rough, z * 0.86f) + new Vector3(c.R(-1f, 1f), 0f, c.R(-1f, 1f)) * rough * 0.5f;
            }
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; c.Face(low[i], high[i], high[j], low[j]); c.Face(high[i], top[i], top[j], high[j]); }
            c.Face(top); c.Face(low);
            return c.Mesh("Block" + seed);
        }
    }
}
