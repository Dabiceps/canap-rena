using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Level
{
    /// <summary>
    /// Builds a map as unit cubes with colliders, plus one empty "Spawn_slot" transform per spawn. Minimal:
    /// destructible covers are built as fixed blocks, no materials (default ones), one GameObject per block.
    /// </summary>
    public static class ArenaBuilder
    {
        const float RampThickness = 0.1f;

        public sealed class Result
        {
            public Transform Root;
            public Transform[] SpawnsBySlot;
        }

        /// <param name="origin">World position of the grid corner (cell (0,0) starts there).</param>
        public static Result Build(ArenaMap map, Vector3 origin, Transform parent = null)
        {
            var root = new GameObject("Arena_" + map.Id).transform;
            root.SetParent(parent, false);
            root.position = origin;

            var blocks = new GameObject("Blocks").transform;
            blocks.SetParent(root, false);
            for (int z = 0; z < map.Depth; z++)
            for (int x = 0; x < map.Width; x++)
                BuildCell(map.GetCell(x, z), x, z, blocks);

            int maxSlot = -1;
            foreach (var s in map.Spawns) maxSlot = Mathf.Max(maxSlot, s.Slot);
            var spawns = new Transform[maxSlot + 1];
            foreach (var s in map.Spawns)
            {
                var t = new GameObject("Spawn_" + s.Slot).transform;
                t.SetParent(root, false);
                t.localPosition = map.SpawnPosition(s);
                t.localRotation = Quaternion.Euler(0f, s.YawDegrees, 0f);
                spawns[s.Slot] = t;
            }
            return new Result { Root = root, SpawnsBySlot = spawns };
        }

        /// <summary>The built blocks under an arena root (inactive ones included). Call once, then pass to <see cref="Sync"/>.</summary>
        public static ArenaBlock[] CollectBlocks(Transform root) => root.GetComponentsInChildren<ArenaBlock>(true);

        /// <summary>
        /// Shows only what the terrain still has: a void cell (collapsed ring) hides its whole column, a removed
        /// wall / cover (destroyed block) hides the block and keeps its floor. Call when <see cref="ITerrain.Version"/> moves.
        /// Requires the arena built with the grid corner at the simulation origin (terrain cell = block X, Z).
        /// </summary>
        public static void Sync(ArenaBlock[] blocks, ITerrain terrain)
        {
            if (blocks == null || terrain == null) return;
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b == null) continue;
                bool show = terrain.TryGetGroundHeight(b.X + 0.5f, b.Z + 0.5f, out _);
                if (show && (b.Kind == CellKind.Wall || b.Kind == CellKind.Cover))
                    show = terrain.IsBlocked(b.X, b.Z, -1000f, 1000f, out _);
                if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
            }
        }

        static void BuildCell(CellType cell, int x, int z, Transform parent)
        {
            if (cell.Kind == CellKind.Void) return;
            float cx = x + 0.5f, cz = z + 0.5f;

            // Floor column: unit blocks from y = -1 up to y = level. Stacked (not one tall block) so that a ground
            // ray starting inside a raised column still hits the face below (the simulation does not read heights yet).
            for (int y = -1; y < Mathf.Max(cell.Level, 0); y++)
                Block("Floor", cell, x, z, parent, new Vector3(cx, y + 0.5f, cz), Vector3.one, Quaternion.identity);

            switch (cell.Kind)
            {
                case CellKind.Wall:
                case CellKind.Cover:
                    float h = Mathf.Max(cell.Height, 0.01f);
                    string name = cell.Kind == CellKind.Wall ? "Wall" : cell.Destructible ? "CoverDestructible" : "Cover";
                    Block(name, cell, x, z, parent, new Vector3(cx, cell.Level + h * 0.5f, cz), new Vector3(1f, h, 1f), Quaternion.identity);
                    break;
                case CellKind.Ramp:
                    // Inclined slab whose top face goes from y = level (low side) to level + 1 (rises side).
                    float yaw = Mathf.Atan2(cell.Rises.x, cell.Rises.y) * Mathf.Rad2Deg;
                    var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-45f, 0f, 0f);
                    var topCentre = new Vector3(cx, cell.Level + 0.5f, cz);
                    var centre = topCentre - rot * Vector3.up * (RampThickness * 0.5f);
                    Block("Ramp", cell, x, z, parent, centre, new Vector3(1f, RampThickness, Mathf.Sqrt(2f)), rot);
                    break;
            }
        }

        static void Block(string name, CellType cell, int x, int z, Transform parent, Vector3 localPos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"{name}_{x}_{z}";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var tag = go.AddComponent<ArenaBlock>();
            tag.Kind = name == "Floor" ? CellKind.Floor : cell.Kind;
            tag.X = x;
            tag.Z = z;
            tag.Destructible = name != "Floor" && cell.Destructible;
            tag.Bounces = name != "Floor" && cell.Bounces;
        }
    }
}
