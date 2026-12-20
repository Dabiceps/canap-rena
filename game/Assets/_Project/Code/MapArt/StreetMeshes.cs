using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>One thing standing on the street: a house (Roof >= 0), a crate group or a bell. Cells = z * width + x.</summary>
    public sealed class StreetProp
    {
        public int Zone, Roof = -1;
        public string Look;
        public int X0, Z0, X1, Z1, Level;
        public readonly List<int> Cells = new List<int>();
    }

    /// <summary>Geometry of the lantern street from the map data. No scene object here: the ground can be built on a worker thread.</summary>
    public sealed class StreetMeshes
    {
        const int Bottom = -7; // the streets stand on tall walls that sink into the night
        readonly ArenaMap _map;
        public readonly List<StreetProp> Props = new List<StreetProp>();
        public readonly int ZoneCount;

        public StreetMeshes(ArenaMap map)
        {
            _map = map;
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++) ZoneCount = Mathf.Max(ZoneCount, map.RingOf(x, z) + 1);

            var taken = new HashSet<int>();
            for (int r = 0; r < map.Roofs.Count; r++)
            {
                var roof = map.Roofs[r];
                var p = new StreetProp
                {
                    Roof = r, Look = "house", X0 = roof.X0, Z0 = roof.Z0, X1 = roof.X1, Z1 = roof.Z1,
                    Zone = map.RingOf(roof.X0, roof.Z0), Level = map.GetCell(roof.X0, roof.Z0).Level,
                };
                for (int z = roof.Z0; z <= roof.Z1; z++)
                    for (int x = roof.X0; x <= roof.X1; x++)
                    {
                        p.Cells.Add(z * map.Width + x);
                        taken.Add(z * map.Width + x);
                    }
                Props.Add(p);
            }

            var todo = new Stack<Vector2Int>();
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    var c = map.GetCell(x, z);
                    if (!IsSolid(c) || taken.Contains(z * map.Width + x)) continue;
                    var p = new StreetProp { Look = c.Look ?? "crate", X0 = x, Z0 = z, X1 = x, Z1 = z, Zone = map.RingOf(x, z), Level = c.Level };
                    todo.Push(new Vector2Int(x, z));
                    while (todo.Count > 0)
                    {
                        var q = todo.Pop();
                        var o = map.GetCell(q.x, q.y);
                        if (!IsSolid(o) || (o.Look ?? "crate") != p.Look || o.Level != p.Level || !taken.Add(q.y * map.Width + q.x)) continue;
                        p.Cells.Add(q.y * map.Width + q.x);
                        p.X0 = Mathf.Min(p.X0, q.x);
                        p.X1 = Mathf.Max(p.X1, q.x);
                        p.Z0 = Mathf.Min(p.Z0, q.y);
                        p.Z1 = Mathf.Max(p.Z1, q.y);
                        todo.Push(q + Vector2Int.right);
                        todo.Push(q + Vector2Int.left);
                        todo.Push(q + Vector2Int.up);
                        todo.Push(q + Vector2Int.down);
                    }
                    Props.Add(p);
                }
        }

        static bool IsSolid(in CellType c) => c.Kind == CellKind.Wall || c.Kind == CellKind.Cover;

        /// <summary>
        /// Ground of a zone with its ramps. <paramref name="standing"/>[k] = zone k is still there: its ground joins this one without
        /// a seam. All false = a closed block, ready to slide away.
        /// </summary>
        public MeshBuffer Ground(int zone, bool[] standing)
        {
            int x0 = int.MaxValue, z0 = int.MaxValue, x1 = -1, z1 = -1;
            for (int z = 0; z < _map.Depth; z++)
                for (int x = 0; x < _map.Width; x++)
                {
                    if (_map.RingOf(x, z) != zone) continue;
                    x0 = Mathf.Min(x0, x);
                    x1 = Mathf.Max(x1, x);
                    z0 = Mathf.Min(z0, z);
                    z1 = Mathf.Max(z1, z);
                }
            var buffer = new MeshBuffer();
            if (x1 < 0) return buffer;

            int top = 0;
            for (int z = z0 - 2; z <= z1 + 2; z++)
                for (int x = x0 - 2; x <= x1 + 2; x++) top = Mathf.Max(top, _map.GetCell(x, z).Level + 1);
            var g = new CellGrid(x0 - 2, Bottom - 1, z0 - 2, x1 - x0 + 5, top - Bottom + 2, z1 - z0 + 5);
            for (int z = z0 - 2; z <= z1 + 2; z++)
                for (int x = x0 - 2; x <= x1 + 2; x++)
                {
                    var c = _map.GetCell(x, z);
                    int owner = _map.RingOf(x, z);
                    if (c.Kind == CellKind.Void || owner < 0 || (owner != zone && !standing[owner])) continue;
                    int h = c.Level + (c.Kind == CellKind.Ramp ? Mathf.FloorToInt(c.From) : 0);
                    byte t = owner != zone ? CellGrid.Ghost : (byte)(IsHouse(x, z) ? Paint.WoodFloor : Paint.Pave);
                    for (int y = Bottom; y < h; y++) g.Set(x, y, z, t);
                }
            SurfaceNets.Build(g, buffer);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (_map.RingOf(x, z) == zone && _map.GetCell(x, z).Kind == CellKind.Ramp) Ramp(buffer, x, z, _map.GetCell(x, z));
            return buffer;
        }

        bool IsHouse(int x, int z)
        {
            foreach (var r in _map.Roofs)
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1) return true;
            return false;
        }

        bool SameRamp(int x, int z, in CellType c)
        {
            var o = _map.GetCell(x, z);
            return o.Kind == CellKind.Ramp && o.Level == c.Level && o.Rises == c.Rises && Mathf.Approximately(o.From, c.From);
        }

        // Dark wedge and pale treads: four per metre, the same sign on every slope of the game.
        void Ramp(MeshBuffer b, int x, int z, CellType c)
        {
            bool alongX = c.Rises.x != 0;
            float sign = alongX ? c.Rises.x : c.Rises.y, lo = c.Level + c.From, hi = c.Level + c.To, under = c.Level + Mathf.FloorToInt(c.From) - 0.3f;

            // t along the rise from the low edge, w across
            Vector3 P(float t, float w, float y)
            {
                float a = sign > 0f ? t : 1f - t;
                return alongX ? new Vector3(x + a, y, z + w) : new Vector3(x + w, y, z + a);
            }
            void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(q - p, r - p), outward) >= 0f) b.Face(Paint.Pave, p, q, r, s);
                else b.Face(Paint.Pave, p, s, r, q);
            }

            Vector3 across = alongX ? Vector3.forward : Vector3.right, along = (alongX ? Vector3.right : Vector3.forward) * sign;
            bool openA = !SameRamp(alongX ? x : x - 1, alongX ? z - 1 : z, c), openB = !SameRamp(alongX ? x : x + 1, alongX ? z + 1 : z, c);
            float w0 = openA ? 0.05f : 0f, w1 = openB ? 0.95f : 1f;
            const float skin = 0.06f;
            Quad(P(0, w0, lo - skin), P(1, w0, hi - skin), P(1, w1, hi - skin), P(0, w1, lo - skin), Vector3.up);
            Quad(P(0, w0, under), P(1, w0, under), P(1, w0, hi - skin), P(0, w0, lo - skin), -across);
            Quad(P(0, w1, under), P(1, w1, under), P(1, w1, hi - skin), P(0, w1, lo - skin), across);
            Quad(P(1, w0, under), P(1, w1, under), P(1, w1, hi - skin), P(1, w0, hi - skin), along);
            const int treads = 4;
            for (int i = 0; i < treads; i++)
            {
                float t0 = (i + 0.16f) / treads, t1 = (i + 0.84f) / treads, y = Mathf.Lerp(lo, hi, (i + 0.5f) / treads);
                Vector3 p = P(t0, w0, y - 0.09f), q = P(t1, w1, y + 0.035f);
                b.Box(Vector3.Min(p, q), Vector3.Max(p, q), Paint.Tread);
            }
        }

        /// <summary>The thing as it stands now in the terrain (walls lost, roof slices fallen).</summary>
        public MeshBuffer Prop(StreetProp p, GridTerrain terrain)
        {
            var b = new MeshBuffer();
            if (p.Look == "bell")
            {
                if (Stands(terrain, p.X0, p.Z0)) Bell(b, new Vector3((p.X0 + p.X1 + 1) * 0.5f, p.Level, (p.Z0 + p.Z1 + 1) * 0.5f));
                return b;
            }
            bool house = p.Roof >= 0;
            int height = 1;
            foreach (int i in p.Cells) height = Mathf.Max(height, Mathf.CeilToInt(_map.GetCell(i % _map.Width, i / _map.Width).Height));
            // one cell of ground below: the wall grows out of the street, its foot is not drawn
            var g = new CellGrid(p.X0 - 2, p.Level - 2, p.Z0 - 2, p.X1 - p.X0 + 5, height + 4, p.Z1 - p.Z0 + 5);
            var paint = !house ? Paint.Crate : Plaster(p);
            bool any = false;
            foreach (int i in p.Cells)
            {
                int x = i % _map.Width, z = i / _map.Width;
                bool wall = Stands(terrain, x, z);
                bool lintel = !wall && house && height > 2 && terrain.HasRoof(x, z) && IsDoor(p, x, z);
                if (!wall && !lintel) continue;
                any = true;
                if (wall) g.Set(x, p.Level - 1, z, CellGrid.Ghost);
                for (int y = lintel ? 2 : 0; y < height; y++) g.Set(x, p.Level + y, z, (byte)paint);
            }
            if (any) SurfaceNets.Build(g, b);
            if (house) HouseDetails(b, p, terrain);
            return b;
        }

        static bool Stands(GridTerrain terrain, int x, int z)
            => terrain.KindAt(x, z) == TerrainCellKind.Block && terrain.TemporaryAt(x, z) == TemporaryKind.None;

        bool IsDoor(StreetProp p, int x, int z) => z == p.Z0 && x > p.X0 && x < p.X1 && _map.GetCell(x, z).Kind == CellKind.Floor;

        Paint Plaster(StreetProp p) => _map.GetCell(p.X0, p.Z0).Look == "plaster2" ? Paint.PlasterDark : Paint.Plaster;

        void HouseDetails(MeshBuffer b, StreetProp p, GridTerrain terrain)
        {
            var roof = _map.Roofs[p.Roof];
            var tile = (Paint)((int)Paint.RoofBlue + roof.Tint);
            var plaster = Plaster(p);
            float zc = (p.Z0 + p.Z1 + 1) * 0.5f, half = (p.Z1 - p.Z0 + 2.1f) * 0.5f, y = roof.Y, rise = roof.Rise;
            for (int x = p.X0; x <= p.X1; x++)
            {
                if (!terrain.HasRoof(x, p.Z0)) continue;
                bool first = x == p.X0, last = x == p.X1;
                float x0 = x - (first ? 0.35f : 0f), x1 = x + 1f + (last ? 0.35f : 0f);
                // profile in (z, y): under the near eaves, up and over the ridge, back under
                var s = new[]
                {
                    new Vector2(zc - half, y - 0.06f), new Vector2(zc - half, y + 0.16f), new Vector2(zc, y + rise + 0.24f),
                    new Vector2(zc + half, y + 0.16f), new Vector2(zc + half, y - 0.06f), new Vector2(zc, y + rise),
                };
                Vector3 A(int i) => new Vector3(x0, s[i].y, s[i].x);
                Vector3 B(int i) => new Vector3(x1, s[i].y, s[i].x);
                for (int i = 0; i < 6; i++) b.Face(tile, A(i), A((i + 1) % 6), B((i + 1) % 6), B(i));
                b.Face(tile, A(0), A(5), A(2), A(1));
                b.Face(tile, A(5), A(4), A(3), A(2));
                b.Face(tile, B(0), B(1), B(2), B(5));
                b.Face(tile, B(5), B(2), B(3), B(4));
                if (!first && !last) continue;
                Vector3 G(float gx, float gy, float gz) => new Vector3(x + gx, gy, gz);
                float foot = y - 0.02f, near = zc - half + 0.6f, far = zc + half - 0.6f, tip = y + rise - 0.1f;
                b.Face(plaster, G(0.25f, foot, near), G(0.25f, foot, far), G(0.25f, tip, zc));
                b.Face(plaster, G(0.75f, foot, near), G(0.75f, tip, zc), G(0.75f, foot, far));
            }
            // lit windows on the street side and on the east gable
            for (int x = p.X0 + 1; x < p.X1; x += 2)
                if (Stands(terrain, x, p.Z0)) Window(b, new Vector3(x + 0.5f, y - 0.5f, p.Z0 - 0.07f), false);
            for (int z = p.Z0 + 1; z < p.Z1; z += 2)
                if (Stands(terrain, p.X1, z)) Window(b, new Vector3(p.X1 + 1.07f, y - 0.5f, z + 0.5f), true);
            // a small lantern on each side of the door
            for (int x = p.X0 + 1; x < p.X1; x++)
            {
                if (!IsDoor(p, x, p.Z0)) continue;
                if (Stands(terrain, x - 1, p.Z0)) DoorLantern(b, new Vector3(x - 0.18f, p.Level + 1.5f, p.Z0 - 0.26f));
                if (Stands(terrain, x + 1, p.Z0)) DoorLantern(b, new Vector3(x + 1.18f, p.Level + 1.5f, p.Z0 - 0.26f));
            }
        }

        static void DoorLantern(MeshBuffer b, Vector3 p)
        {
            b.Sphere(p, 0.15f, 1.25f, Paint.Lantern);
            b.Box(p + new Vector3(-0.09f, 0.17f, -0.09f), p + new Vector3(0.09f, 0.23f, 0.09f), Paint.Post);
        }

        static void Window(MeshBuffer b, Vector3 c, bool side)
        {
            void Part(float w, float h, float depth, Paint paint)
            {
                var half = side ? new Vector3(0.03f, h * 0.5f, w * 0.5f) : new Vector3(w * 0.5f, h * 0.5f, 0.03f);
                var o = side ? new Vector3(depth, 0f, 0f) : new Vector3(0f, 0f, -depth);
                b.Box(c + o - half, c + o + half, paint);
            }
            Part(0.72f, 0.82f, 0f, Paint.Post);
            Part(0.56f, 0.66f, 0.03f, Paint.Window);
            Part(0.05f, 0.66f, 0.06f, Paint.Post);
            Part(0.56f, 0.05f, 0.06f, Paint.Post);
        }

        static void Bell(MeshBuffer b, Vector3 foot)
        {
            b.Lathe(foot, new[]
            {
                new Vector2(1.04f, 0f), new Vector2(1.06f, 0.12f), new Vector2(0.92f, 0.2f), new Vector2(0.9f, 0.36f), new Vector2(0.95f, 0.42f), new Vector2(0.88f, 0.48f),
                new Vector2(0.78f, 0.9f), new Vector2(0.82f, 0.96f), new Vector2(0.74f, 1.02f), new Vector2(0.68f, 1.2f), new Vector2(0.45f, 1.5f), new Vector2(0f, 1.6f),
            }, 28, Paint.Bronze);
            const int n = 24; // crown ring
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                b.Sphere(foot + new Vector3(Mathf.Cos(a) * 0.2f, 1.72f + Mathf.Sin(a) * 0.17f, 0f), 0.075f, 1f, Paint.Bronze);
            }
        }

        /// <summary>Lamp posts and garlands of a zone.</summary>
        public MeshBuffer Lanterns(int zone)
        {
            var b = new MeshBuffer();
            foreach (var p in _map.Props)
            {
                if (p.Zone != zone) continue;
                if (!p.Garland)
                {
                    b.Lathe(p.A, new[] { new Vector2(0.08f, 0f), new Vector2(0.06f, 1.5f) }, 8, Paint.Post);
                    b.Box(p.A + new Vector3(-0.18f, 1.44f, -0.18f), p.A + new Vector3(0.18f, 1.86f, 0.18f), Paint.Lantern);
                    b.Lathe(p.A + Vector3.up * 1.87f, new[] { new Vector2(0.28f, 0f), new Vector2(0f, 0.22f) }, 4, Paint.RoofBlue);
                    continue;
                }
                const int n = 16;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = GarlandPoint(p, i / (float)n), c = GarlandPoint(p, (i + 1) / (float)n);
                    var d = (c - a).normalized;
                    var u = Vector3.Cross(d, Vector3.up).normalized * 0.02f;
                    var v = Vector3.Cross(u, d).normalized * 0.02f;
                    if (v.y < 0f) v = -v;
                    b.Face(Paint.Post, a - u, c - u, c + v, a + v);
                    b.Face(Paint.Post, a + v, c + v, c - u, a - u);
                    b.Face(Paint.Post, a + v, c + v, c + u, a + u);
                    b.Face(Paint.Post, a + u, c + u, c + v, a + v);
                }
                b.Sphere(GarlandPoint(p, 0.22f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
                b.Sphere(GarlandPoint(p, 0.5f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
                b.Sphere(GarlandPoint(p, 0.78f) + Vector3.down * 0.26f, 0.2f, 1.2f, Paint.Lantern);
            }
            return b;
        }

        public static Vector3 GarlandPoint(in ArenaProp p, float t) => Vector3.Lerp(p.A, p.B, t) + Vector3.down * (0.5f * Mathf.Sin(t * Mathf.PI));

        /// <summary>The sleeping city around the arena: out of reach, one mesh.</summary>
        public MeshBuffer City()
        {
            var b = new MeshBuffer();
            var rng = new System.Random(91);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            float mx = _map.Width * 0.5f, mz = _map.Depth * 0.5f;
            for (int i = 0; i < 270; i++)
            {
                float x = R(-56f, 56f), z = R(-40f, 52f), w = R(2f, 3.6f), l = R(2.4f, 4f), k = R(2f, 4f), o = R(-0.5f, 0.5f);
                if (z < 17f && z > -18f && Mathf.Abs(x) < 23f) continue;
                float y = z > 0f ? Mathf.Lerp(-2f, 4f, z / 40f) - Mathf.Max(0f, Mathf.Abs(x) - 23f) * 0.12f : -7f + z * 0.28f;
                var c = new Vector3(mx + x, y, mz + z);
                b.Box(c + new Vector3(-w * 0.5f, -8f, -l * 0.5f), c + new Vector3(w * 0.5f, k, l * 0.5f), Paint.City);
                float h = l * 0.5f + 0.4f, x0 = c.x - w * 0.5f - 0.25f, x1 = c.x + w * 0.5f + 0.25f, ey = y + k;
                var tile = (Paint)((int)Paint.RoofBlue + i % 3);
                Vector3 a0 = new Vector3(x0, ey, c.z - h), a1 = new Vector3(x1, ey, c.z - h), t0 = new Vector3(x0, ey + 1.5f, c.z);
                Vector3 t1 = new Vector3(x1, ey + 1.5f, c.z), b0 = new Vector3(x0, ey, c.z + h), b1 = new Vector3(x1, ey, c.z + h);
                b.Face(tile, a0, t0, t1, a1);
                b.Face(tile, t0, b0, b1, t1);
                b.Face(tile, a0, b0, t0);
                b.Face(tile, a1, t1, b1);
                if (i % 2 == 0) continue;
                var q = new Vector3(c.x + o, ey - 0.8f, c.z - l * 0.5f - 0.03f);
                b.Face(Paint.CityWindow, q + new Vector3(-0.25f, -0.3f, 0f), q + new Vector3(-0.25f, 0.3f, 0f), q + new Vector3(0.25f, 0.3f, 0f), q + new Vector3(0.25f, -0.3f, 0f));
            }
            return b;
        }
    }
}
