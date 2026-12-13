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

        public CellType(CellKind kind, int level, float height, bool bounces, bool destructible, Vector2Int rises)
        {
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

    /// <summary>
    /// A map in the block grid format v1 (docs/level/FORMAT_MAP.md). Cell (x, z) covers [x, x+1] x [z, z+1]
    /// from the grid origin; floor level L has its top face at y = L. Pure data, no scene dependency.
    /// </summary>
    public sealed class ArenaMap
    {
        public const int SupportedFormatVersion = 1;

        public string Id { get; private set; }
        public string Name { get; private set; }
        public int Width { get; private set; }
        public int Depth { get; private set; }
        public float CameraYawDegrees { get; private set; }
        public float CameraPitchDegrees { get; private set; }
        public IReadOnlyList<ArenaSpawn> Spawns => _spawns;
        public IReadOnlyList<string> AllowedEvents => _events;
        public IReadOnlyList<int> CollapseRings => _rings;

        CellType[,] _cells;
        readonly List<ArenaSpawn> _spawns = new List<ArenaSpawn>();
        readonly List<string> _events = new List<string>();
        readonly List<int> _rings = new List<int>();

        /// <summary>Outside the grid = void.</summary>
        public CellType GetCell(int x, int z)
            => x < 0 || z < 0 || x >= Width || z >= Depth ? default : _cells[x, z];

        /// <summary>Feet position of a spawn: centre of its cell, on its floor level (grid origin at 0).</summary>
        public Vector3 SpawnPosition(ArenaSpawn s) => new Vector3(s.X + 0.5f, GetCell(s.X, s.Z).Level, s.Z + 0.5f);

        /// <summary>Sudden-death ring of a cell: r = min(x, z, width-1-x, depth-1-z).</summary>
        public int RingOf(int x, int z) => Mathf.Min(Mathf.Min(x, z), Mathf.Min(Width - 1 - x, Depth - 1 - z));

        public static ArenaMap Parse(string json)
        {
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) throw new FormatException("Map: root must be an object");
            int version = Int(root, "formatVersion");
            if (version != SupportedFormatVersion) throw new FormatException($"Map: formatVersion {version} not supported");

            var map = new ArenaMap
            {
                Id = Str(root, "id"),
                Name = Str(root, "name"),
                Width = Int(root, "width"),
                Depth = Int(root, "depth"),
                CameraYawDegrees = Num(root, "cameraYawDegrees"),
                CameraPitchDegrees = Num(root, "cameraPitchDegrees"),
            };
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
                foreach (var r in Arr(sdObj, "collapseRings")) map._rings.Add(Convert.ToInt32(r));

            return map;
        }

        static CellType ParseCellType(string key, Dictionary<string, object> def)
        {
            string kind = Str(def, "kind");
            switch (kind)
            {
                case "void": return new CellType(CellKind.Void, 0, 0f, false, false, default);
                case "floor": return new CellType(CellKind.Floor, Int(def, "level"), 0f, false, false, default);
                case "wall":
                case "cover":
                    return new CellType(kind == "wall" ? CellKind.Wall : CellKind.Cover, Int(def, "level"), Num(def, "height"),
                        Bool(def, "bounces"), Bool(def, "destructible"), default);
                case "ramp":
                    return new CellType(CellKind.Ramp, Int(def, "level"), 0f, false, false, ParseRise(Str(def, "rises"), key));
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
        static Dictionary<string, object> Obj(Dictionary<string, object> o, string f)
            => Get(o, f) as Dictionary<string, object> ?? throw new FormatException($"Map: '{f}' must be an object");
    }
}
