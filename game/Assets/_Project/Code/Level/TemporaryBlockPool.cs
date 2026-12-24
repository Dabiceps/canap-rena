using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Level
{
    /// <summary>
    /// Fixed pool of blocks that show the temporary terrain cells (pillars on floor, slabs on void) reported by
    /// <see cref="ITerrain.TemporaryAt"/>. Created once (inactive), then <see cref="Sync"/> only moves and toggles
    /// the pooled objects: no allocation after creation.
    /// </summary>
    public sealed class TemporaryBlockPool
    {
        public const int DefaultPillars = 16;
        public const int DefaultSlabs = 48; // 4 players x max 12 (AUG_TERRAIN_ICEBRIDGE)

        readonly ArenaBlock[] _pillars;
        readonly ArenaBlock[] _slabs;
        // Déménagement: a plain dark patch until the real hole is drawn. Made at the first hole.
        const int Holes = 32;
        ArenaBlock[] _holes;
        Transform _parent;

        public int PillarCapacity => _pillars.Length;
        public int SlabCapacity => _slabs.Length;
        public int TotalObjects => _pillars.Length + _slabs.Length;

        TemporaryBlockPool(ArenaBlock[] pillars, ArenaBlock[] slabs)
        {
            _pillars = pillars;
            _slabs = slabs;
        }

        /// <summary>Builds the pool under <paramref name="root"/> (the arena root, grid corner = simulation origin).</summary>
        public static TemporaryBlockPool Create(Transform root, int pillars = DefaultPillars, int slabs = DefaultSlabs)
        {
            var parent = new GameObject("TemporaryBlocks").transform;
            parent.SetParent(root, false);
            var p = new ArenaBlock[pillars];
            var s = new ArenaBlock[slabs];
            for (int i = 0; i < p.Length; i++) p[i] = Make("Pillar", CellKind.Cover, true, "CoverDestructible", parent);
            for (int i = 0; i < s.Length; i++) s[i] = Make("Slab", CellKind.Floor, false, "IceSlab", parent);
            return new TemporaryBlockPool(p, s) { _parent = parent };
        }

        static ArenaBlock Make(string name, CellKind kind, bool destructible, string material, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name + "_Pooled";
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<ArenaBlock>();
            b.Kind = kind; // Cover: OcclusionFader treats the pillar like any cover; Floor: ignored by it
            b.Destructible = destructible;
            b.Bounces = destructible;
            b.Temporary = true;
            ArenaBuilder.Paint(go, material);
            go.SetActive(false);
            return b;
        }

        /// <summary>Shows one pooled object per temporary cell, hides the rest. Cells beyond the capacity are not drawn.</summary>
        public void Sync(ITerrain terrain)
        {
            if (terrain == null) return;
            int np = 0, ns = 0, nh = 0;
            for (int z = 0; z < terrain.Depth; z++)
            for (int x = 0; x < terrain.Width; x++)
            {
                var kind = terrain.TemporaryAt(x, z);
                if (kind == TemporaryKind.Pillar && np < _pillars.Length)
                {
                    // Ground height of a pillar cell is the pillar top (ITerrain: top of a solid block); the block is 1 m high.
                    terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float pillarTop);
                    Place(_pillars[np++], x, z, new Vector3(x + 0.5f, pillarTop - 0.5f, z + 0.5f));
                }
                else if (kind == TemporaryKind.Slab && ns < _slabs.Length)
                {
                    terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float top);
                    Place(_slabs[ns++], x, z, new Vector3(x + 0.5f, top - 0.5f, z + 0.5f));
                }
                else if (kind == TemporaryKind.Hole && nh < Holes)
                {
                    if (_holes == null)
                    {
                        _holes = new ArenaBlock[Holes];
                        for (int i = 0; i < Holes; i++)
                        {
                            _holes[i] = Make("Hole", CellKind.Floor, false, "Hole", _parent);
                            _holes[i].transform.localScale = new Vector3(1f, 0.04f, 1f);
                        }
                    }
                    Place(_holes[nh++], x, z, new Vector3(x + 0.5f, EdgeHeight(terrain, x, z), z + 0.5f));
                }
            }
            for (; np < _pillars.Length; np++) Hide(_pillars[np]);
            for (; ns < _slabs.Length; ns++) Hide(_slabs[ns]);
            for (; _holes != null && nh < Holes; nh++) Hide(_holes[nh]);
        }

        // A hole has no height of its own: the ground beside it does (a tear is two cells wide).
        static float EdgeHeight(ITerrain terrain, int x, int z)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    if (terrain.TryGetGroundHeight(x + dx + 0.5f, z + dz + 0.5f, out float y) && !terrain.IsBlocked(x + dx, z + dz, y - 0.5f, y - 0.1f, out _)) return y;
            return 0f;
        }

        static void Place(ArenaBlock b, int x, int z, Vector3 localPos)
        {
            b.X = x;
            b.Z = z;
            b.transform.localPosition = localPos;
            if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
        }

        static void Hide(ArenaBlock b)
        {
            if (b.gameObject.activeSelf) b.gameObject.SetActive(false);
        }
    }
}
