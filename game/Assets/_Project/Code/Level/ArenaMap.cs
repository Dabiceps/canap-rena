using System;
using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Level
{
    public enum CellKind { Void, Floor, Wall, Cover, Ramp }

    /// <summary>One legend entry of docs/level/FORMAT_MAP.md (version 1).</summary>
    public readonly struct CellType
    {
        public readonly CellKind Kind;
        public readonly int Level;          // top face of the floor at y = Level
        public readonly float Height;       // wall / cover: solid block height above the floor
        public readonly bool Bounces;       // wall / cover: projectiles bounce
        public readonly bool Destructible;  // cover: destroyed by Charge creuse (treated as fixed for now)
        public readonly Vector2Int Rises;   // ramp: plan direction of the rise (+x = (1,0), +z = (0,1))
        public readonly float From, To;     // ramp: heights above Level on the low and high edges (v1: 0 and 1)
        public readonly string Look;        // v2: what it is drawn as (bell, crate, plaster, wood...), null = plain
        public readonly string Ground;      // v2: wall / cover: look of the floor under it, seen once it is broken

        public CellType(CellKind kind, int level, float height, bool bounces, bool destructible, Vector2Int rises,
            float from = 0f, float to = 1f, string look = null, string ground = null)
        {
            From = from; To = to; Look = look; Ground = ground;
            Kind = kind; Level = level; Height = height; Bounces = bounces; Destructible = destructible; Rises = rises;
        }
    }

    public readonly struct ArenaSpawn
    {
        public readonly int Slot;
        public readonly int X;
        public readonly int Z;
        public readonly float YawDegrees;

        public ArenaSpawn(int slot, int x, int z, float yawDegrees) { Slot = slot; X = x; Z = z; YawDegrees = yawDegrees; }
    }

    /// <summary>Roof of a hollow house (v2): cells x0..x1, z0..z1 (inclusive), eaves at Y, ridge along X at Y + Rise.</summary>
    public readonly struct ArenaRoof
    {
        public readonly int X0, Z0, X1, Z1, Tint;
        public readonly float Y, Rise;
        public ArenaRoof(int x0, int z0, int x1, int z1, float y, float rise, int tint) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Y = y; Rise = rise; Tint = tint; }
    }

    /// <summary>Decor without collision (v2): a lamp post (A = its foot) or a lantern garland (A to B), falling with its zone.</summary>
    public readonly struct ArenaProp
    {
        public readonly bool Garland;
        public readonly Vector3 A, B;
        public readonly int Zone;
        public ArenaProp(bool garland, Vector3 a, Vector3 b, int zone) { Garland = garland; A = a; B = b; Zone = zone; }
    }

    /// <summary>Any other decor without collision (v2): what it is, where, facing where, how big; the view that draws the map knows the kinds.</summary>
    public readonly struct ArenaThing
    {
        public readonly string Kind;
        public readonly Vector3 At;
        public readonly float YawDegrees, Size;
        public readonly int Zone;
        public ArenaThing(string kind, Vector3 at, float yawDegrees, float size, int zone) { Kind = kind; At = at; YawDegrees = yawDegrees; Size = size; Zone = zone; }
    }

    /// <summary>
    /// A map in the block grid format v1 or v2 (docs/level/FORMAT_MAP.md). Cell (x, z) covers [x, x+1] x [z, z+1]
    /// from the grid origin; floor level L has its top face at y = L. Pure data, no scene dependency.
    /// </summary>
    public sealed class ArenaMap
    {
        public const int SupportedFormatVersion = 2; // v1 maps still load

        public string Id { get; private set; }
        public string Name { get; private set; }
        public int Width { get; private set; }
        public int Depth { get; private set; }
        public float CameraYawDegrees { get; private set; }
        public float CameraPitchDegrees { get; private set; }
        /// <summary>v2: field of view of the group camera, 0 = the scene camera stays as it is.</summary>
        public float CameraFov { get; private set; }
        /// <summary>v2: name of the dedicated view that draws the map, empty = plain blocks (ArenaBuilder).</summary>
        public string View { get; private set; } = "";
        public IReadOnlyList<ArenaRoof> Roofs => _roofs;
        public IReadOnlyList<ArenaProp> Props => _props;
        public IReadOnlyList<ArenaThing> Things => _things;
        /// <summary>v2: grid position of the origin of the drawn plates (docs/art/map/src/lieux.js), to place the scenery around.</summary>
        public Vector2 Origin { get; private set; }
        /// <summary>v2 sudden death pace of this map (NaN = the round tuning decides).</summary>
        public float CollapseInterval { get; private set; } = float.NaN;
        public float CollapseAnnounce { get; private set; } = float.NaN;
        public bool HasZones => _zones != null;
        public IReadOnlyList<ArenaSpawn> Spawns => _spawns;
        public IReadOnlyList<string> AllowedEvents => _events;
        public IReadOnlyList<int> CollapseRings => _rings;

        CellType[,] _cells;
        readonly List<ArenaSpawn> _spawns = new List<ArenaSpawn>();
        readonly List<string> _events = new List<string>();
        readonly List<int> _rings = new List<int>();
        readonly List<ArenaRoof> _roofs = new List<ArenaRoof>();
        readonly List<ArenaProp> _props = new List<ArenaProp>();
        readonly List<ArenaThing> _things = new List<ArenaThing>();
        int[,] _zones;

        /// <summary>Outside the grid = void.</summary>
        public CellType GetCell(int x, int z)
            => x < 0 || z < 0 || x >= Width || z >= Depth ? default : _cells[x, z];

        /// <summary>Feet position of a spawn: centre of its cell, on its floor level (grid origin at 0).</summary>
        public Vector3 SpawnPosition(ArenaSpawn s) => new Vector3(s.X + 0.5f, GetCell(s.X, s.Z).Level, s.Z + 0.5f);

        /// <summary>Sudden-death zone of a cell (-1 = none). Maps without zones: ring min(x, z, width-1-x, depth-1-z).</summary>
        public int RingOf(int x, int z) => _zones != null ? (x < 0 || z < 0 || x >= Width || z >= Depth ? -1 : _zones[x, z]) : Mathf.Min(Mathf.Min(x, z), Mathf.Min(Width - 1 - x, Depth - 1 - z));

        public static ArenaMap Parse(string json)
        {
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) throw new FormatException("Map: root must be an object");
            int version = Int(root, "formatVersion");
            if (version < 1 || version > SupportedFormatVersion) throw new FormatException($"Map: formatVersion {version} not supported");

            var map = new ArenaMap
            {
                Id = Str(root, "id"),
                Name = Str(root, "name"),
                Width = Int(root, "width"),
                Depth = Int(root, "depth"),
                CameraYawDegrees = Num(root, "cameraYawDegrees"),
                CameraPitchDegrees = Num(root, "cameraPitchDegrees"),
            };
            if (root.ContainsKey("view")) map.View = Str(root, "view");
            if (root.ContainsKey("cameraFov")) map.CameraFov = Num(root, "cameraFov");
            if (root.ContainsKey("originX")) map.Origin = new Vector2(Num(root, "originX"), Num(root, "originZ"));
            if (map.Width <= 0 || map.Depth <= 0) throw new FormatException("Map: width and depth must be > 0");

            var legend = new Dictionary<char, CellType>();
            foreach (var entry in Obj(root, "legend"))
            {
                if (entry.Key.Length != 1) throw new FormatException($"Map: legend key '{entry.Key}' must be one character");
                if (!(entry.Value is Dictionary<string, object> def)) throw new FormatException($"Map: legend '{entry.Key}' must be an object");
                legend[entry.Key[0]] = ParseCellType(entry.Key, def);
            }

            var grid = Arr(root, "grid");
            if (grid.Count != map.Depth) throw new FormatException($"Map: grid has {grid.Count} rows, depth is {map.Depth}");
            map._cells = new CellType[map.Width, map.Depth];
            for (int z = 0; z < map.Depth; z++)
            {
                if (!(grid[z] is string row) || row.Length != map.Width)
                    throw new FormatException($"Map: grid row {z} must be a string of {map.Width} characters");
                for (int x = 0; x < map.Width; x++)
                {
                    if (!legend.TryGetValue(row[x], out var cell)) throw new FormatException($"Map: character '{row[x]}' at ({x},{z}) not in legend");
                    map._cells[x, z] = cell;
                }
            }

            foreach (var item in Arr(root, "spawns"))
            {
                if (!(item is Dictionary<string, object> s)) throw new FormatException("Map: spawn must be an object");
                var spawn = new ArenaSpawn(Int(s, "slot"), Int(s, "x"), Int(s, "z"), Num(s, "yawDegrees"));
                if (map.GetCell(spawn.X, spawn.Z).Kind != CellKind.Floor)
                    throw new FormatException($"Map: spawn slot {spawn.Slot} at ({spawn.X},{spawn.Z}) is not on a floor cell");
                map._spawns.Add(spawn);
            }

            if (root.TryGetValue("allowedEvents", out var events) && events is List<object> evList)
                foreach (var e in evList) map._events.Add(e as string);

            if (root.TryGetValue("suddenDeath", out var sd) && sd is Dictionary<string, object> sdObj)
            {
                foreach (var r in Arr(sdObj, "collapseRings")) map._rings.Add(Convert.ToInt32(r));
                if (sdObj.ContainsKey("intervalSeconds")) map.CollapseInterval = Num(sdObj, "intervalSeconds");
                if (sdObj.ContainsKey("announceSeconds")) map.CollapseAnnounce = Num(sdObj, "announceSeconds");
                if (sdObj.ContainsKey("zones")) map._zones = ParseZones(Arr(sdObj, "zones"), map.Width, map.Depth);
            }

            if (root.ContainsKey("roofs"))
                foreach (var item in Arr(root, "roofs"))
                {
                    if (!(item is Dictionary<string, object> r)) throw new FormatException("Map: roof must be an object");
                    map._roofs.Add(new ArenaRoof(Int(r, "x0"), Int(r, "z0"), Int(r, "x1"), Int(r, "z1"), Num(r, "y"), Num(r, "rise"), Int(r, "tint")));
                }
            if (root.TryGetValue("decor", out var dv) && dv is Dictionary<string, object> decor)
            {
                foreach (var item in Optional(decor, "garlands"))
                {
                    var g = (Dictionary<string, object>)item;
                    map._props.Add(new ArenaProp(true, new Vector3(Num(g, "x0"), Num(g, "y0"), Num(g, "z0")), new Vector3(Num(g, "x1"), Num(g, "y1"), Num(g, "z1")), Int(g, "zone")));
                }
                foreach (var item in Optional(decor, "lamps"))
                {
                    var l = (Dictionary<string, object>)item;
                    map._props.Add(new ArenaProp(false, new Vector3(Num(l, "x"), Num(l, "y"), Num(l, "z")), default, Int(l, "zone")));
                }
                foreach (var item in Optional(decor, "things"))
                {
                    var t = (Dictionary<string, object>)item;
                    map._things.Add(new ArenaThing(Str(t, "kind"), new Vector3(Num(t, "x"), Num(t, "y"), Num(t, "z")), Num(t, "yawDegrees"), Num(t, "size"), Int(t, "zone")));
                }
            }

            return map;
        }

        static int[,] ParseZones(List<object> rows, int width, int depth)
        {
            if (rows.Count != depth) throw new FormatException($"Map: zones has {rows.Count} rows, depth is {depth}");
            var zones = new int[width, depth];
            for (int z = 0; z < depth; z++)
            {
                if (!(rows[z] is string row) || row.Length != width) throw new FormatException($"Map: zones row {z} must be a string of {width} characters");
                for (int x = 0; x < width; x++)
                    zones[x, z] = row[x] == '.' ? -1 : row[x] >= '0' && row[x] <= '9' ? row[x] - '0' : throw new FormatException($"Map: zone '{row[x]}' at ({x},{z}) is not a digit");
            }
            return zones;
        }

        static CellType ParseCellType(string key, Dictionary<string, object> def)
        {
            string kind = Str(def, "kind");
            string look = def.ContainsKey("look") ? Str(def, "look") : null;
            switch (kind)
            {
                case "void": return new CellType(CellKind.Void, 0, 0f, false, false, default);
                case "floor": return new CellType(CellKind.Floor, Int(def, "level"), 0f, false, false, default, look: look);
                case "wall":
                case "cover":
                    return new CellType(kind == "wall" ? CellKind.Wall : CellKind.Cover, Int(def, "level"), Num(def, "height"),
                        Bool(def, "bounces"), Bool(def, "destructible"), default, look: look, ground: def.ContainsKey("ground") ? Str(def, "ground") : null);
                case "ramp":
                    return new CellType(CellKind.Ramp, Int(def, "level"), 0f, false, false, ParseRise(Str(def, "rises"), key),
                        def.ContainsKey("from") ? Num(def, "from") : 0f, def.ContainsKey("to") ? Num(def, "to") : 1f, look);
                default: throw new FormatException($"Map: legend '{key}' has unknown kind '{kind}'");
            }
        }

        static Vector2Int ParseRise(string rise, string key)
        {
            switch (rise)
            {
                case "+x": return new Vector2Int(1, 0);
                case "-x": return new Vector2Int(-1, 0);
                case "+z": return new Vector2Int(0, 1);
                case "-z": return new Vector2Int(0, -1);
                default: throw new FormatException($"Map: legend '{key}' has unknown rise '{rise}'");
            }
        }

        static object Get(Dictionary<string, object> o, string field)
            => o.TryGetValue(field, out var v) && v != null ? v : throw new FormatException($"Map: missing field '{field}'");
        static string Str(Dictionary<string, object> o, string f) => Get(o, f) as string ?? throw new FormatException($"Map: '{f}' must be a string");
        static float Num(Dictionary<string, object> o, string f) => Get(o, f) is double d ? (float)d : throw new FormatException($"Map: '{f}' must be a number");
        static int Int(Dictionary<string, object> o, string f) => Get(o, f) is double d ? (int)d : throw new FormatException($"Map: '{f}' must be a number");
        static bool Bool(Dictionary<string, object> o, string f) => Get(o, f) is bool b ? b : throw new FormatException($"Map: '{f}' must be a boolean");
        static List<object> Arr(Dictionary<string, object> o, string f) => Get(o, f) as List<object> ?? throw new FormatException($"Map: '{f}' must be an array");
        static List<object> Optional(Dictionary<string, object> o, string f) => o.ContainsKey(f) ? Arr(o, f) : new List<object>();
        static Dictionary<string, object> Obj(Dictionary<string, object> o, string f)
            => Get(o, f) as Dictionary<string, object> ?? throw new FormatException($"Map: '{f}' must be an object");
    }
}
