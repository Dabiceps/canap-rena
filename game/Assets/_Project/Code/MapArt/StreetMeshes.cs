using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>One thing standing on the ground: a house (Roof >= 0), a crate group or a round object. Cells = z * width + x.</summary>
    public sealed class StreetProp
    {
        public int Zone, Roof = -1;
        public string Look;
        public int X0, Z0, X1, Z1, Level;
        public readonly List<int> Cells = new List<int>();
    }

    /// <summary>A rectangle of the ground of one zone: what is redrawn when a block of it breaks.</summary>
    public sealed class GroundPiece
    {
        public int Zone, X0, Z0, X1, Z1;
    }

    /// <summary>Geometry of a drawn map from its data and its <see cref="MapTheme"/>. No scene object here: the ground can be built on a worker thread.</summary>
    public sealed class StreetMeshes
    {
        readonly ArenaMap _map;
        readonly MapTheme _theme;
        readonly byte[] _under, _over; // paint of the ground below the level of a cell, and of the block above it (0 = an object)
        public readonly List<GroundPiece> Pieces = new List<GroundPiece>();
        public readonly List<StreetProp> Props = new List<StreetProp>();
        public readonly int ZoneCount;

        public StreetMeshes(ArenaMap map, MapTheme theme)
        {
            _map = map;
            _theme = theme;
            _under = new byte[map.Width * map.Depth];
            _over = new byte[_under.Length];
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++) ZoneCount = Mathf.Max(ZoneCount, map.RingOf(x, z) + 1);
            Paints();
            Cut();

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
                    if (!IsSolid(c) || c.Look == "hidden" || _over[z * map.Width + x] != 0 || taken.Contains(z * map.Width + x)) continue;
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

        public static bool IsSolid(in CellType c) => c.Kind == CellKind.Wall || c.Kind == CellKind.Cover;

        void Paints()
        {
            Paint Of(string look) => look != null && _theme.Ground.TryGetValue(look, out var p) ? p : _theme.Default;
            for (int z = 0; z < _map.Depth; z++)
                for (int x = 0; x < _map.Width; x++)
                {
                    int i = z * _map.Width + x;
                    var c = _map.GetCell(x, z);
                    string look = c.Look;
                    if (IsSolid(c))
                    {
                        if (look != null && _theme.Ground.TryGetValue(look, out var block))
                        {
                            _over[i] = (byte)block;
                            look = c.Ground ?? (_theme.Under.TryGetValue(look, out var under) ? under : look);
                        }
                        else look = c.Ground;
                    }
                    _under[i] = (byte)(IsHouse(x, z) ? Paint.WoodFloor : Of(look));
                }
        }

        // One piece per zone and per square of Chunk cells, trimmed to what it holds.
        void Cut()
        {
            var found = new Dictionary<Vector3Int, GroundPiece>();
            for (int z = 0; z < _map.Depth; z++)
                for (int x = 0; x < _map.Width; x++)
                {
                    int zone = _map.RingOf(x, z);
                    if (zone < 0 || _map.GetCell(x, z).Kind == CellKind.Void) continue;
                    var key = new Vector3Int(zone, x / _theme.Chunk, z / _theme.Chunk);
                    if (!found.TryGetValue(key, out var p))
                    {
                        found[key] = p = new GroundPiece { Zone = zone, X0 = x, X1 = x, Z0 = z, Z1 = z };
                        Pieces.Add(p);
                    }
                    p.X0 = Mathf.Min(p.X0, x);
                    p.X1 = Mathf.Max(p.X1, x);
                    p.Z0 = Mathf.Min(p.Z0, z);
                    p.Z1 = Mathf.Max(p.Z1, z);
                }
        }

        /// <summary>This cell is drawn by the ground itself: breaking it redraws the piece.</summary>
        public bool IsGroundBlock(int cell) => _over[cell] != 0;
        public Paint GroundPaint(int cell) => (Paint)(_over[cell] != 0 ? _over[cell] : _under[cell]);

        /// <summary>
        /// A piece of ground with its ramps. <paramref name="standing"/>[k] = zone k is still there: its ground joins this one without
        /// a seam. All false = a closed block, ready to slide away. <paramref name="solid"/>[cell] = the block of this cell is not broken.
        /// </summary>
        public MeshBuffer Ground(GroundPiece piece, bool[] standing, bool[] solid)
        {
            int zone = piece.Zone, x0 = piece.X0, z0 = piece.Z0, x1 = piece.X1, z1 = piece.Z1, bottom = _theme.Bottom, w = _map.Width;
            var buffer = new MeshBuffer();
            int Top(int x, int z)
            {
                var c = _map.GetCell(x, z);
                if (c.Kind == CellKind.Void) return bottom;
                if (c.Kind == CellKind.Ramp) return c.Level + Mathf.FloorToInt(c.From);
                return c.Level + (_over[z * w + x] != 0 && solid[z * w + x] ? Mathf.RoundToInt(c.Height) : 0);
            }

            int top = 0;
            for (int z = z0 - 2; z <= z1 + 2; z++)
                for (int x = x0 - 2; x <= x1 + 2; x++) top = Mathf.Max(top, Top(x, z) + 1);
            var g = new CellGrid(x0 - 2, bottom - 1, z0 - 2, x1 - x0 + 5, top - bottom + 2, z1 - z0 + 5);
            for (int z = z0 - 2; z <= z1 + 2; z++)
                for (int x = x0 - 2; x <= x1 + 2; x++)
                {
                    var c = _map.GetCell(x, z);
                    int owner = _map.RingOf(x, z);
                    if (c.Kind == CellKind.Void || owner < 0 || (owner != zone && !standing[owner])) continue;
                    int h = Top(x, z), i = z * w + x;
                    bool mine = owner == zone && x >= x0 && x <= x1 && z >= z0 && z <= z1;
                    for (int y = bottom; y < h; y++)
                    {
                        int t = y < c.Level || c.Kind == CellKind.Ramp ? _under[i] : _over[i];
                        if (_theme.Seam != Paint.None && y < h - 1 && SurfaceNets.Noise(x * 0.37f, y * 0.8f, z * 0.37f) > _theme.SeamAbove) t = (int)_theme.Seam;
                        g.Set(x, y, z, (byte)(mine ? t : t + CellGrid.Shared));
                    }
                }
            SurfaceNets.Build(g, buffer, _theme.Soft, wander: _theme.Wander);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (_map.RingOf(x, z) == zone && _map.GetCell(x, z).Kind == CellKind.Ramp) Ramp(buffer, x, z, _map.GetCell(x, z), (Paint)_under[z * w + x]);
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
        void Ramp(MeshBuffer b, int x, int z, CellType c, Paint paint)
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
                if (Vector3.Dot(Vector3.Cross(q - p, r - p), outward) >= 0f) b.Face(paint, p, q, r, s);
                else b.Face(paint, p, s, r, q);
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

        /// <summary>The manufactured part of the thing as it stands now: the whole crate or bell, the lanterns of a house.</summary>
        public ObjectMesh Objects(StreetProp p, GridTerrain terrain)
        {
            var b = new ObjectMesh();
            if (p.Roof < 0)
            {
                StreetObjects.Build(b, p, _theme.Skin, _map.Width, i => Stands(terrain, i % _map.Width, i / _map.Width));
                return b;
            }
            for (int x = p.X0 + 1; x < p.X1; x++) // on each side of the door
            {
                if (!IsDoor(p, x, p.Z0)) continue;
                if (Stands(terrain, x - 1, p.Z0)) StreetObjects.WallLantern(b, new Vector3(x - 0.14f, p.Level + 1.15f, p.Z0));
                if (Stands(terrain, x + 1, p.Z0)) StreetObjects.WallLantern(b, new Vector3(x + 1.14f, p.Level + 1.15f, p.Z0));
            }
            return b;
        }

        /// <summary>A house as it stands now in the terrain (walls lost, roof slices fallen).</summary>
        public MeshBuffer House(StreetProp p, GridTerrain terrain)
        {
            var b = new MeshBuffer();
            int height = 1;
            foreach (int i in p.Cells) height = Mathf.Max(height, Mathf.CeilToInt(_map.GetCell(i % _map.Width, i / _map.Width).Height));
            // one cell of ground below: the wall grows out of the street, its foot is not drawn
            var g = new CellGrid(p.X0 - 2, p.Level - 2, p.Z0 - 2, p.X1 - p.X0 + 5, height + 4, p.Z1 - p.Z0 + 5);
            var paint = Plaster(p);
            bool any = false;
            foreach (int i in p.Cells)
            {
                int x = i % _map.Width, z = i / _map.Width;
                bool wall = Stands(terrain, x, z);
                bool lintel = !wall && height > 2 && terrain.HasRoof(x, z) && IsDoor(p, x, z);
                if (!wall && !lintel) continue;
                any = true;
                if (wall) g.Set(x, p.Level - 1, z, CellGrid.Ghost);
                for (int y = lintel ? 2 : 0; y < height; y++) g.Set(x, p.Level + y, z, (byte)paint);
            }
            if (any) SurfaceNets.Build(g, b);
            HouseDetails(b, p, terrain);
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

        /// <summary>Lamp posts, garlands and other decor of a zone.</summary>
        public ObjectMesh Lanterns(int zone)
        {
            var b = new ObjectMesh();
            foreach (var p in _map.Props)
            {
                if (p.Zone != zone) continue;
                if (p.Garland) StreetObjects.Garland(b, p);
                else StreetObjects.LampPost(b, p.A);
            }
            foreach (var t in _map.Things)
                if (t.Zone == zone && t.Kind != "honey") StreetObjects.Thing(b, t, _theme.Skin);
            return b;
        }

        public static Vector3 GarlandPoint(in ArenaProp p, float t) => Vector3.Lerp(p.A, p.B, t) + Vector3.down * (0.5f * Mathf.Sin(t * Mathf.PI));
    }
}
