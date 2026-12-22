using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.MapArt
{
    /// <summary>Flat colours of the manufactured objects (coordination/sessions/da-map.md, « fabriqué »). Lit = its own light only.</summary>
    public readonly struct ObjectPaint
    {
        public readonly Vector3 Linear;
        public readonly float Lit;

        public ObjectPaint(uint rgb, float lit = 0f)
        {
            Linear = new Vector3(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));
            Lit = lit;
        }

        static float Channel(uint c) => Mathf.Pow(((c & 255) / 255f + 0.055f) / 1.055f, 2.4f); // sRGB, every colour here is above the linear toe

        public static readonly ObjectPaint Wood = new ObjectPaint(0x7E5C52), Slat = new ObjectPaint(0xA5806F), Iron = new ObjectPaint(0x3B4468);
        public static readonly ObjectPaint Bronze = new ObjectPaint(0x40717F), BronzeLight = new ObjectPaint(0xA3B8B0); // less blue than the plate: the moon adds its own, and blue is a player
        public static readonly ObjectPaint Stone = new ObjectPaint(0x8E86A6), Tile = new ObjectPaint(0x41658C);
        /// <summary>Paper and glass: cream, never the yellow of the yellow player.</summary>
        public static readonly ObjectPaint Glow = new ObjectPaint(0xFFE3B5, 1f), GlowWarm = new ObjectPaint(0xF7B98A, 1f);
    }

    /// <summary>
    /// Objects assembled from separate hard-edged parts (port of geo(), bloc() and tour() of docs/art/map/src/objets.js). Every vertex
    /// also carries the normal of the welded part: the outline pushes along it, so its shell never opens at the corners.
    /// </summary>
    public sealed class ObjectMesh
    {
        public const float ChamferLight = 1.55f;
        public readonly List<Vector3> Positions = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>(), _shell = new List<Vector3>();
        readonly List<Vector4> _colors = new List<Vector4>();
        readonly List<int> _triangles = new List<int>();

        // part being built, around its own origin
        readonly List<Vector3> _p = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<float> _light = new List<float>();
        readonly Dictionary<Vector3Int, Vector3> _weld = new Dictionary<Vector3Int, Vector3>();

        /// <summary>Applied to every part: where the object stands, and its size.</summary>
        public Vector3 Origin;
        public float Scale = 1f;

        // Clockwise seen from the front (Unity winding).
        void Triangle(Vector3 a, Vector3 b, Vector3 c, float light)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            _p.Add(a); _p.Add(b); _p.Add(c);
            for (int i = 0; i < 3; i++) { _n.Add(n); _light.Add(light); }
        }

        // For a part that is convex around its origin: whatever the order given, it faces outwards.
        void Outward(Vector3 a, Vector3 b, Vector3 c, float light)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) Triangle(a, c, b, light); else Triangle(a, b, c, light);
        }

        static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);

        void Place(ObjectPaint paint, Vector3 at, Quaternion turn, bool outline)
        {
            _weld.Clear();
            if (outline)
                for (int i = 0; i < _p.Count; i += 3)
                {
                    var n = Vector3.Cross(_p[i + 1] - _p[i], _p[i + 2] - _p[i]);
                    for (int k = 0; k < 3; k++)
                    {
                        var key = Key(_p[i + k]);
                        _weld.TryGetValue(key, out var sum);
                        _weld[key] = sum + n;
                    }
                }
            for (int i = 0; i < _p.Count; i++)
            {
                _triangles.Add(Positions.Count);
                Positions.Add(Origin + (at + turn * _p[i]) * Scale);
                _normals.Add(turn * _n[i]);
                _shell.Add(outline ? turn * Vector3.Normalize(_weld[Key(_p[i])] * 1000f) : Vector3.zero); // zero = no outline
                var c = paint.Linear * _light[i];
                _colors.Add(new Vector4(c.x, c.y, c.z, paint.Lit));
            }
            _p.Clear(); _n.Clear(); _light.Clear();
        }

        /// <summary>Box with a lighter chamfer; <paramref name="at"/> = its centre.</summary>
        public void Block(ObjectPaint paint, Vector3 size, float chamfer, Vector3 at, bool outline = true)
        {
            var h = size * 0.5f;
            // corner of the box on the face of axis ax
            Vector3 V(Vector3 s, int ax)
            {
                var v = Vector3.zero;
                for (int i = 0; i < 3; i++) v[i] = s[i] * (i == ax ? h[i] : h[i] - chamfer);
                return v;
            }
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float light)
            {
                Outward(a, b, c, light);
                Outward(a, c, d, light);
            }
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, d = (a + 2) % 3;
                Vector3 S(float sa, float sb, float sd) { var s = Vector3.zero; s[a] = sa; s[b] = sb; s[d] = sd; return s; }
                for (int s = -1; s <= 1; s += 2)
                {
                    Quad(V(S(s, -1, -1), a), V(S(s, 1, -1), a), V(S(s, 1, 1), a), V(S(s, -1, 1), a), 1f);
                    for (int u = -1; u <= 1; u += 2) Quad(V(S(s, u, -1), a), V(S(s, u, 1), a), V(S(s, u, 1), b), V(S(s, u, -1), b), ChamferLight);
                }
            }
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var s = new Vector3(i, j, k);
                        Outward(V(s, 0), V(s, 1), V(s, 2), ChamferLight);
                    }
            Place(paint, at, Quaternion.identity, outline);
        }

        /// <summary>
        /// Solid of revolution with sharp steps; profile = (radius, height, light of the step that starts here) from bottom to top.
        /// Round above 12 sides, flat facets below.
        /// </summary>
        public void Turned(ObjectPaint paint, Vector3[] profile, int sides, float phase, Vector3 at, Quaternion turn, bool outline = true)
        {
            Vector3 P(Vector3 row, int i)
            {
                float a = (i % sides) * Mathf.PI * 2f / sides + phase;
                return new Vector3(row.x * Mathf.Cos(a), row.y, -row.x * Mathf.Sin(a));
            }
            for (int s = 0; s < profile.Length - 1; s++)
            {
                Vector3 lo = profile[s], hi = profile[s + 1];
                int first = _p.Count;
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = P(lo, i), b = P(lo, i + 1), c = P(hi, i + 1), d = P(hi, i);
                    if (lo.x > 1e-4f) Triangle(a, b, c, lo.z);
                    if (hi.x > 1e-4f) Triangle(a, c, d, lo.z);
                }
                if (sides <= 12) continue;
                var slope = new Vector2(hi.y - lo.y, lo.x - hi.x).normalized;
                for (int i = first; i < _p.Count; i++)
                {
                    var r = new Vector3(_p[i].x, 0f, _p[i].z).normalized;
                    _n[i] = r * slope.x + Vector3.up * slope.y;
                }
            }
            Place(paint, at, turn, outline);
        }

        public void Turned(ObjectPaint paint, Vector3[] profile, int sides = 32, float phase = 0f, Vector3 at = default, bool outline = true)
            => Turned(paint, profile, sides, phase, at, Quaternion.identity, outline);

        /// <summary>Curved bar with flat facets along a line, closed at both ends; one radius per point.</summary>
        public void Tube(ObjectPaint paint, Vector3[] line, float[] radius, int sides, bool outline = true)
        {
            var rings = new Vector3[line.Length][];
            var u = Vector3.zero;
            for (int k = 0; k < line.Length; k++)
            {
                var d = (line[Mathf.Min(k + 1, line.Length - 1)] - line[Mathf.Max(k - 1, 0)]).normalized;
                if (k == 0) u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                u = (u - d * Vector3.Dot(u, d)).normalized;
                var v = Vector3.Cross(d, u);
                rings[k] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    rings[k][i] = line[k] + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius[k];
                }
            }
            void Facing(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) < 0f) Triangle(a, c, b, 1f); else Triangle(a, b, c, 1f);
            }
            for (int k = 0; k + 1 < line.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    var mid = (line[k] + line[k + 1]) * 0.5f;
                    if (radius[k] > 1e-4f) Facing(rings[k][i], rings[k][j], rings[k + 1][j], mid);
                    if (radius[k + 1] > 1e-4f) Facing(rings[k][i], rings[k + 1][j], rings[k + 1][i], mid);
                }
            int last = line.Length - 1;
            for (int i = 1; i + 1 < sides; i++)
            {
                if (radius[0] > 1e-4f) Facing(rings[0][0], rings[0][i], rings[0][i + 1], line[1]);
                if (radius[last] > 1e-4f) Facing(rings[last][0], rings[last][i], rings[last][i + 1], line[last - 1]);
            }
            Place(paint, Vector3.zero, Quaternion.identity, outline);
        }

        /// <summary>Thin square rope between two points, no outline.</summary>
        public void Rope(ObjectPaint paint, Vector3 from, Vector3 to, float half)
        {
            var d = to - from;
            Vector3 u = Vector3.Cross(d, Vector3.up).normalized * half, v = Vector3.Cross(u, d).normalized * half, e = d * 0.5f;
            var ring = new[] { u + v, u - v, -u - v, -u + v };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                Outward(a - e, b - e, b + e, 1f);
                Outward(a - e, b + e, a + e, 1f);
            }
            Place(paint, (from + to) * 0.5f, Quaternion.identity, false);
        }

        public Mesh ToMesh(string name, Mesh reuse = null)
        {
            var m = reuse != null ? reuse : new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.Clear();
            m.indexFormat = Positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(Positions);
            m.SetNormals(_normals);
            m.SetUVs(0, _colors);
            m.SetUVs(1, _shell);
            m.SetTriangles(_triangles, 0);
            return m;
        }
    }
}
