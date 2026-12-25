using System;

namespace CanapRena.Core
{
    public enum TerrainCellKind : byte { Void = 0, Floor = 1, Block = 2, Ramp = 3 }

    /// <summary>
    /// A slice of roof over some cells: solid from Bottom to Top, free underneath (hollow house). It stands while at least
    /// MinSupports of its support blocks stand, and an explosion touching it brings it down. Cells = z * width + x.
    /// </summary>
    public sealed class TerrainRoof
    {
        public int[] Cells = Array.Empty<int>();
        public int[] Supports = Array.Empty<int>();
        public int MinSupports;
        public float Bottom, Top;
    }

    /// <summary>Optional per-map data of <see cref="GridTerrain"/> (map format v2). Null fields = the v1 behaviour.</summary>
    public sealed class TerrainExtras
    {
        /// <summary>Ramp heights above the cell level on its low and high edges (null = 0 and 1).</summary>
        public float[] RampFrom, RampTo;
        /// <summary>Collapse zone of each cell, -1 = never collapses (null = square rings from the border).</summary>
        public int[] Zones;
        public TerrainRoof[] Roofs;
    }

    /// <summary>
    /// Pure-data <see cref="ITerrain"/> over flat arrays (index = z * width + x). Wall and cover are both
    /// <see cref="TerrainCellKind.Block"/>. Built by the Level loader from an ArenaMap, or by hand in tests.
    /// </summary>
    public sealed class GridTerrain : ITerrain
    {
        readonly int _width;
        readonly int _depth;
        readonly TerrainCellKind[] _kind0, _kind;
        readonly int[] _level, _level0;
        readonly float[] _height, _height0;
        readonly bool[] _bounces, _destructible, _bounces0, _destructible0;
        readonly TemporaryKind[] _temp;
        readonly bool[] _collapsed;
        readonly sbyte[] _riseX, _riseZ;
        readonly float[] _rampFrom, _rampTo;
        readonly int[] _zones;
        readonly TerrainRoof[] _roofs;
        readonly int[] _roofOf; // index in _roofs + 1, 0 = open sky
        readonly bool[] _roofUp;
        int _version;

        public int Width => _width;
        public int Depth => _depth;
        public int Version => _version + Redraws * (1 << 16);

        /// <summary>Online: moved when the match went back before a change of the ground, so that the same number never means two different grounds on screen. Never read by the simulation.</summary>
        public static int Redraws;

        /// <summary>
        /// Arrays are copied, all of length width * depth. height: block height above its level (Block only);
        /// riseX / riseZ: unit rise direction of a Ramp (-1, 0 or 1), ignored otherwise. Null optional arrays = all zero / false.
        /// </summary>
        public GridTerrain(int width, int depth, TerrainCellKind[] kinds, int[] levels, float[] heights = null,
            bool[] bounces = null, bool[] destructible = null, sbyte[] riseX = null, sbyte[] riseZ = null, TerrainExtras extras = null)
        {
            if (width <= 0 || depth <= 0) throw new ArgumentException("GridTerrain: width and depth must be > 0");
            int n = width * depth;
            if (kinds == null || kinds.Length != n || levels == null || levels.Length != n)
                throw new ArgumentException("GridTerrain: kinds and levels must have width * depth entries");
            _width = width;
            _depth = depth;
            _kind0 = (TerrainCellKind[])kinds.Clone();
            _kind = (TerrainCellKind[])kinds.Clone();
            _level = (int[])levels.Clone();
            _height = Copy(heights, n);
            _bounces = Copy(bounces, n);
            _destructible = Copy(destructible, n);
            _level0 = (int[])_level.Clone();
            _height0 = (float[])_height.Clone();
            _bounces0 = (bool[])_bounces.Clone();
            _destructible0 = (bool[])_destructible.Clone();
            _temp = new TemporaryKind[n];
            _collapsed = new bool[n];
            _riseX = Copy(riseX, n);
            _riseZ = Copy(riseZ, n);
            _rampFrom = Copy(extras?.RampFrom, n);
            _rampTo = Copy(extras?.RampTo, n);
            if (extras?.RampTo == null) for (int i = 0; i < n; i++) _rampTo[i] = 1f;
            _zones = extras?.Zones != null ? Copy(extras.Zones, n) : null;
            _roofs = extras?.Roofs ?? Array.Empty<TerrainRoof>();
            _roofUp = new bool[_roofs.Length];
            _roofOf = new int[n];
            for (int r = 0; r < _roofs.Length; r++)
            {
                _roofUp[r] = true;
                foreach (int c in _roofs[r].Cells) _roofOf[c] = r + 1;
            }
        }

        static T[] Copy<T>(T[] src, int n)
        {
            if (src == null) return new T[n];
            if (src.Length != n) throw new ArgumentException("GridTerrain: optional array must have width * depth entries");
            return (T[])src.Clone();
        }

        public bool TryGetGroundHeight(float x, float z, out float y)
        {
            y = 0f;
            int cx = (int)Math.Floor(x), cz = (int)Math.Floor(z);
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
            switch (_kind[i])
            {
                case TerrainCellKind.Floor: y = _level[i]; return true;
                case TerrainCellKind.Block: y = _level[i] + _height[i]; return true;
                case TerrainCellKind.Ramp:
                    // t = 0 on the low edge, 1 on the high edge, along the rise axis.
                    float fx = x - cx, fz = z - cz;
                    float t = _riseX[i] != 0 ? (_riseX[i] > 0 ? fx : 1f - fx) : (_riseZ[i] > 0 ? fz : 1f - fz);
                    y = _level[i] + _rampFrom[i] + t * (_rampTo[i] - _rampFrom[i]);
                    return true;
                default: return false;
            }
        }

        public bool IsBlocked(int cx, int cz, float yFrom, float yTo, out bool bounces)
        {
            bounces = false;
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
            int roof = _roofOf[i] - 1;
            if (roof >= 0 && _roofUp[roof] && yTo > _roofs[roof].Bottom && yFrom < _roofs[roof].Top) return true;
            if (_kind[i] != TerrainCellKind.Block) return false;
            float bottom = _level[i], top = bottom + _height[i];
            if (yTo <= bottom || yFrom >= top) return false;
            bounces = _bounces[i];
            return true;
        }

        public bool IsBlockedAt(float x, float z, float yFrom, float yTo, out bool bounces)
            => IsBlocked((int)Math.Floor(x), (int)Math.Floor(z), yFrom, yTo, out bounces);

        public bool DestroyBlock(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
            if (_kind[i] != TerrainCellKind.Block || !_destructible[i])
            {
                int roof = _roofOf[i] - 1;
                if (roof < 0 || !_roofUp[roof]) return false;
                _roofUp[roof] = false;
                _version++;
                return true;
            }
            if (_temp[i] != TemporaryKind.None) { _temp[i] = TemporaryKind.None; RestoreCell(i); }
            _kind[i] = TerrainCellKind.Floor;
            RefreshRoofs();
            _version++;
            return true;
        }

        // Rare (a block was just lost): a roof slice without enough support left falls.
        void RefreshRoofs()
        {
            for (int r = 0; r < _roofs.Length; r++)
            {
                if (!_roofUp[r]) continue;
                int standing = 0;
                var supports = _roofs[r].Supports;
                for (int s = 0; s < supports.Length; s++) if (_kind[supports[s]] == TerrainCellKind.Block) standing++;
                if (standing < _roofs[r].MinSupports) _roofUp[r] = false;
            }
        }

        /// <summary>True while the cell is under a standing roof slice.</summary>
        public bool HasRoof(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int r = _roofOf[cz * _width + cx] - 1;
            return r >= 0 && _roofUp[r];
        }

        void RestoreCell(int i)
        {
            _level[i] = _level0[i];
            _height[i] = _height0[i];
            _bounces[i] = _bounces0[i];
            _destructible[i] = _destructible0[i];
        }

        public bool PlaceTemporary(int cx, int cz, TemporaryKind kind)
        {
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
            if (_temp[i] != TemporaryKind.None) return false;
            if (kind == TemporaryKind.Pillar)
            {
                if (_kind[i] != TerrainCellKind.Floor) return false;
                _kind[i] = TerrainCellKind.Block;
                _height[i] = 1f;
                _bounces[i] = true;
                _destructible[i] = true;
            }
            else if (kind == TemporaryKind.Slab)
            {
                if (_kind[i] != TerrainCellKind.Void || _collapsed[i]) return false;
                _kind[i] = TerrainCellKind.Floor;
                _level[i] = _level0[i]; // a void cell carries the level of the street it borders (0 in v1 maps)
            }
            else if (kind == TemporaryKind.Hole)
            {
                if (_kind[i] != TerrainCellKind.Floor) return false;
                _kind[i] = TerrainCellKind.Void;
            }
            else return false;
            _temp[i] = kind;
            _version++;
            return true;
        }

        public bool RemoveTemporary(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
            var kind = _temp[i];
            if (kind == TemporaryKind.None) return false;
            _temp[i] = TemporaryKind.None;
            RestoreCell(i);
            _kind[i] = kind == TemporaryKind.Slab ? TerrainCellKind.Void : TerrainCellKind.Floor;
            _version++;
            return true;
        }

        public TemporaryKind TemporaryAt(int cx, int cz)
            => cx < 0 || cz < 0 || cx >= _width || cz >= _depth ? TemporaryKind.None : _temp[cz * _width + cx];

        /// <summary>True if the cell was turned into void by <see cref="CollapseRing"/> (until Reset).</summary>
        public bool IsCollapsed(int cx, int cz)
            => cx >= 0 && cz >= 0 && cx < _width && cz < _depth && _collapsed[cz * _width + cx];

        /// <summary>Collapse zone of a cell (the value CollapseRing takes), -1 outside the grid.</summary>
        public int ZoneAt(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return -1;
            return _zones != null ? _zones[cz * _width + cx] : Math.Min(Math.Min(cx, cz), Math.Min(_width - 1 - cx, _depth - 1 - cz));
        }

        public int CollapseRing(int k)
        {
            int changed = 0;
            for (int z = 0; z < _depth; z++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int i = z * _width + x;
                    int ring = _zones != null ? _zones[i] : Math.Min(Math.Min(x, z), Math.Min(_width - 1 - x, _depth - 1 - z));
                    if (ring != k) continue;
                    if (_roofOf[i] > 0) _roofUp[_roofOf[i] - 1] = false;
                    _collapsed[i] = true;
                    if (_temp[i] != TemporaryKind.None) { _temp[i] = TemporaryKind.None; RestoreCell(i); }
                    if (_kind[i] == TerrainCellKind.Void) continue;
                    _kind[i] = TerrainCellKind.Void;
                    changed++;
                }
            }
            if (changed > 0) _version++;
            return changed;
        }

        public void Reset()
        {
            Array.Copy(_kind0, _kind, _kind.Length);
            Array.Copy(_level0, _level, _level.Length);
            Array.Copy(_height0, _height, _height.Length);
            Array.Copy(_bounces0, _bounces, _bounces.Length);
            Array.Copy(_destructible0, _destructible, _destructible.Length);
            Array.Clear(_temp, 0, _temp.Length);
            for (int r = 0; r < _roofUp.Length; r++) _roofUp[r] = true;
            Array.Clear(_collapsed, 0, _collapsed.Length);
            _version++;
        }

        /// <summary>Current kind of a cell (void outside the grid): for loaders and presentation.</summary>
        public TerrainCellKind KindAt(int cx, int cz)
            => cx < 0 || cz < 0 || cx >= _width || cz >= _depth ? TerrainCellKind.Void : _kind[cz * _width + cx];
    }
}
