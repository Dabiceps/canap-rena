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
        /// <summary>A tube of radius 1 and height 1 with rows, for a wall that swells on its way up. uv = way round, height.</summary>
        public static Mesh Funnel(int round, int rows)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= rows; y++)
                for (int a = 0; a <= round; a++)
                {
                    if (y < rows && a < round) { int i = v.Count; t.AddRange(new[] { i, i + round + 1, i + 1, i + 1, i + round + 1, i + round + 2 }); }
                    float w = 6.2831853f * a / round; var o = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)); v.Add(o + Vector3.up * ((float)y / rows)); n.Add(o); uv.Add(new Vector2((float)a / round, (float)y / rows));
                }
            var m = Done("Funnel", v, n, uv, t);
            m.bounds = new Bounds(Vector3.up, new Vector3(6f, 5f, 6f));
            return m;
        }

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

        // ---- the block of ice around a body, and the pieces it breaks into: one solid, cut by planes ----

        sealed class Solid
        {
            public List<Vector3[]> Faces = new List<Vector3[]>();

            public static Solid Box(Vector3 a, Vector3 b)
            {
                Vector3 P(int x, int y, int z) => new Vector3(x == 0 ? a.x : b.x, y == 0 ? a.y : b.y, z == 0 ? a.z : b.z);
                var s = new Solid();
                s.Faces.Add(new[] { P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1) }); s.Faces.Add(new[] { P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0) });
                s.Faces.Add(new[] { P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0) }); s.Faces.Add(new[] { P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1) });
                s.Faces.Add(new[] { P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0) }); s.Faces.Add(new[] { P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1) });
                return s;
            }

            /// <summary>What lies under the plane (dot(n, p) &lt;= d), closed again by a flat face.</summary>
            public Solid Under(Vector4 plane)
            {
                Vector3 n = plane; var kept = new Solid(); var rim = new List<Vector3>();
                foreach (var face in Faces)
                {
                    var q = new List<Vector3>();
                    for (int i = 0; i < face.Length; i++)
                    {
                        Vector3 a = face[i], b = face[(i + 1) % face.Length]; float da = Vector3.Dot(n, a) - plane.w, db = Vector3.Dot(n, b) - plane.w;
                        if (da <= 0f) q.Add(a);
                        if (da * db < 0f) { var c = Vector3.Lerp(a, b, da / (da - db)); q.Add(c); rim.Add(c); }
                    }
                    if (q.Count > 2) kept.Faces.Add(q.ToArray());
                }
                var lid = new List<Vector3>();
                foreach (var p in rim) if (!lid.Exists(o => (o - p).sqrMagnitude < 1e-6f)) lid.Add(p);
                if (lid.Count < 3) return kept;
                var mid = Vector3.zero; foreach (var p in lid) mid += p / lid.Count;
                Vector3 x = (lid[0] - mid).normalized, y = Vector3.Cross(n.normalized, x);
                lid.Sort((p, o) => Mathf.Atan2(Vector3.Dot(p - mid, y), Vector3.Dot(p - mid, x)).CompareTo(Mathf.Atan2(Vector3.Dot(o - mid, y), Vector3.Dot(o - mid, x))));
                kept.Faces.Add(lid.ToArray());
                return kept;
            }

            public Vector3 Middle() { var m = Vector3.zero; int k = 0; foreach (var f in Faces) foreach (var p in f) { m += p; k++; } return m / Mathf.Max(1, k); }

            /// <param name="thick">Not see-through: the near faces only.</param>
            public Mesh Mesh(string name, Vector3 pivot, int seed, bool thick = false)
            {
                var v = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var inside = Middle();
                for (int side = thick ? 1 : 0; side < 2; side++) // the far faces, then the near ones
                {
                    var random = new System.Random(seed);
                    foreach (var face in Faces)
                    {
                        var c = Vector3.zero; foreach (var p in face) c += p / face.Length;
                        float tone = 0.05f + 0.85f * (float)random.NextDouble();
                        for (int i = 0; i < face.Length; i++)
                        {
                            Vector3 a = face[i], b = face[(i + 1) % face.Length], n = Vector3.Cross(a - c, b - c);
                            if (n.sqrMagnitude < 1e-9f) continue;
                            n.Normalize();
                            if (Vector3.Dot(n, c - inside) < 0f != (side == 0)) { (a, b) = (b, a); n = -n; }
                            float deep = Vector3.Cross(c - a, (b - a).normalized).magnitude; int at = v.Count;
                            v.Add(c - pivot); v.Add(a - pivot); v.Add(b - pivot); ns.Add(n); ns.Add(n); ns.Add(n);
                            float y = tone + (side == 0 ? 2f : 0f); uv.Add(new Vector2(deep, y)); uv.Add(new Vector2(0f, y)); uv.Add(new Vector2(0f, y));
                            t.Add(at); t.Add(at + 1); t.Add(at + 2);
                        }
                    }
                }
                return Done(name, v, ns, uv, t);
            }
        }

        static Vector4 Plane(float x, float y, float z, float px, float py, float pz) { var n = new Vector3(x, y, z).normalized; return new Vector4(n.x, n.y, n.z, Vector3.Dot(n, new Vector3(px, py, pz))); }

        /// <summary>The cuts along which the block breaks: 0 across the waist; under it 1, then 2 on its near side; above it 3, then 4 on its far side.</summary>
        public static readonly Vector4[] Cuts = { Plane(0.22f, 1f, -0.12f, 0f, 1.02f, 0f), Plane(1f, 0.35f, 0.45f, 0.06f, 0.5f, 0f), Plane(-0.35f, 0.6f, 1f, -0.2f, 0.45f, -0.05f), Plane(1f, -0.4f, -0.3f, -0.1f, 1.5f, 0f), Plane(0.2f, 1f, 0.7f, 0.3f, 1.55f, 0f) };
        public const int Pieces = 6;
        /// <summary>Where the middle of each piece is in the whole block.</summary>
        public static readonly Vector3[] PieceAt = new Vector3[Pieces];

        // Unequal faces, a slanted top, two cut corners: a block split from a lake, not a box. Z = away from the eye.
        static Solid Ice()
        {
            var s = Solid.Box(new Vector3(-1.2f, 0f, -1.2f), new Vector3(1.2f, 2.6f, 1.2f));
            s = s.Under(Plane(0.10f, 0.05f, -1f, 0f, 0f, -0.60f)); s = s.Under(Plane(-1f, 0.04f, -0.34f, -0.66f, 0f, 0f)); s = s.Under(Plane(1f, 0.02f, -0.24f, 0.68f, 0f, 0f));
            s = s.Under(Plane(0.62f, 0.07f, 1f, 0.36f, 0f, 0.46f)); s = s.Under(Plane(-0.52f, 0.07f, 1f, -0.30f, 0f, 0.50f));
            s = s.Under(Plane(-0.20f, 1f, -0.16f, 0f, 1.90f, 0f)); s = s.Under(Plane(-0.75f, 1f, -0.70f, -0.48f, 1.72f, -0.44f)); s = s.Under(Plane(1f, 0.62f, -0.75f, 0.62f, 1.62f, -0.50f));
            return s;
        }

        static Vector4 Other(Vector4 plane) => -plane;

        public static Mesh IceBlock() => Ice().Mesh("IceBlock", Vector3.zero, 4);

        public static Mesh IcePiece(int i) => Piece(Ice(), Cuts, PieceAt, i, "IcePiece");

        static Mesh Piece(Solid s, Vector4[] cuts, Vector3[] at, int i, string name, bool thick = false)
        {
            Solid low = s.Under(cuts[0]), high = s.Under(Other(cuts[0]));
            s = i == 0 ? low.Under(Other(cuts[1])) : i == 1 ? low.Under(cuts[1]).Under(cuts[2]) : i == 2 ? low.Under(cuts[1]).Under(Other(cuts[2]))
                : i == 3 ? high.Under(cuts[3]) : i == 4 ? high.Under(Other(cuts[3])).Under(cuts[4]) : high.Under(Other(cuts[3])).Under(Other(cuts[4]));
            at[i] = s.Middle();
            return s.Mesh(name + i, at[i], 10 + i, thick);
        }

        // ---- the ice mirror: a thick slab torn out of a frozen lake, 3 m wide along x, wide at its foot, a slanted top, its two sides cut in large facets ----
        public const float MirrorWidth = 3f;
        /// <summary>Same order as <see cref="Cuts"/>: 0 down the middle; left of it 1 then 2; right of it 3 then 4.</summary>
        public static readonly Vector4[] MirrorCuts = { Plane(1f, 0.30f, 0f, 0.08f, 0.8f, 0f), Plane(1f, -0.55f, 0f, -0.62f, 0.75f, 0f), Plane(0.35f, 1f, 0f, -1.1f, 0.70f, 0f), Plane(-0.22f, 1f, 0f, 0.8f, 0.68f, 0f), Plane(1f, 0.45f, 0f, 0.80f, 1.15f, 0f) };
        public static readonly Vector3[] MirrorPieceAt = new Vector3[Pieces];

        static Solid Mirror()
        {
            var s = Solid.Box(new Vector3(-1.5f, 0f, -0.34f), new Vector3(1.5f, 2f, 0.34f));
            s = s.Under(Plane(-0.17f, 1f, 0f, 0.2f, 1.60f, 0f)); s = s.Under(Plane(-0.9f, 0.7f, 0f, -1.32f, 1.12f, 0f)); s = s.Under(Plane(0.95f, 0.42f, 0f, 1.36f, 1.35f, 0f));
            for (int k = -1; k <= 1; k += 2)
            {
                s = s.Under(Plane(-0.13f, 0.11f, k, -0.55f, 0.75f, 0.235f * k)); s = s.Under(Plane(0.14f, 0.09f, k, 0.62f, 0.75f, 0.225f * k)); s = s.Under(Plane(0.03f, 0.26f, k, 0.1f, 1.15f, 0.190f * k));
                s = s.Under(Plane(0.10f * k, 0.95f, 0.62f * k, 0.1f, 1.53f, 0.10f * k)); s = s.Under(Plane(1f, 0.05f, 0.8f * k, 1.45f, 0.4f, 0.10f * k)); s = s.Under(Plane(-1f, 0.05f, 0.9f * k, -1.45f, 0.4f, 0.08f * k));
            }
            return s;
        }

        public static Mesh MirrorSlab() => Mirror().Mesh("Mirror", Vector3.zero, 7, true);
        public static Mesh MirrorPiece(int i) => Piece(Mirror(), MirrorCuts, MirrorPieceAt, i, "MirrorPiece", true);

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

        /// <summary>A splinter of paving or of ice, broken and not cut: five uneven sides, a slanted top, no right angle.</summary>
        public static Mesh Rock(int seed)
        {
            var c = new Cut { Random = new System.Random(seed), Inside = new Vector3(0f, 0.45f, 0f) }; const int N = 5;
            Vector3[] low = new Vector3[N], mid = new Vector3[N], top = new Vector3[N]; float lean = c.R(-0.22f, 0.22f), slant = c.R(0.10f, 0.26f);
            for (int i = 0; i < N; i++)
            {
                float a = 6.2832f * (i + c.R(-0.28f, 0.28f)) / N, r = c.R(0.38f, 0.60f), x = Mathf.Cos(a), z = Mathf.Sin(a);
                low[i] = new Vector3(x * r * 0.62f, 0.05f, z * r * 0.62f); mid[i] = new Vector3(x * r, c.R(0.26f, 0.50f), z * r);
                top[i] = new Vector3(x * r * 0.55f + lean, 0.80f + slant * x, z * r * 0.55f);
            }
            for (int i = 0; i < N; i++) { int j = (i + 1) % N; c.Face(low[i], mid[i], mid[j], low[j]); c.Face(mid[i], top[i], top[j], mid[j]); }
            c.Face(top); c.Face(low);
            return c.Mesh("Rock" + seed);
        }
    }
}
