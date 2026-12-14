using System;

namespace CanapRena.Core
{
    public enum TerrainCellKind : byte { Void = 0, Floor = 1, Block = 2, Ramp = 3 }

    /// <summary>
    /// Pure-data <see cref="ITerrain"/> over flat arrays (index = z * width + x). Wall and cover are both
    /// <see cref="TerrainCellKind.Block"/>. Built by the Level loader from an ArenaMap, or by hand in tests.
    /// </summary>
    public sealed class GridTerrain : ITerrain
    {
        readonly int _width;
        readonly int _depth;
        readonly TerrainCellKind[] _kind0, _kind;
        readonly int[] _level;
        readonly float[] _height;
        readonly bool[] _bounces, _destructible;
        readonly sbyte[] _riseX, _riseZ;
        int _version;

        public int Width => _width;
        public int Depth => _depth;
        public int Version => _version;

        /// <summary>
        /// Arrays are copied, all of length width * depth. height: block height above its level (Block only);
        /// riseX / riseZ: unit rise direction of a Ramp (-1, 0 or 1), ignored otherwise. Null optional arrays = all zero / false.
        /// </summary>
        public GridTerrain(int width, int depth, TerrainCellKind[] kinds, int[] levels, float[] heights = null,
            bool[] bounces = null, bool[] destructible = null, sbyte[] riseX = null, sbyte[] riseZ = null)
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
            _riseX = Copy(riseX, n);
            _riseZ = Copy(riseZ, n);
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
                    y = _level[i] + t;
                    return true;
                default: return false;
            }
        }

        public bool IsBlocked(int cx, int cz, float yFrom, float yTo, out bool bounces)
        {
            bounces = false;
            if (cx < 0 || cz < 0 || cx >= _width || cz >= _depth) return false;
            int i = cz * _width + cx;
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
            if (_kind[i] != TerrainCellKind.Block || !_destructible[i]) return false;
            _kind[i] = TerrainCellKind.Floor;
            _version++;
            return true;
        }

        public int CollapseRing(int k)
        {
            int changed = 0;
            for (int z = 0; z < _depth; z++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int ring = Math.Min(Math.Min(x, z), Math.Min(_width - 1 - x, _depth - 1 - z));
                    if (ring != k) continue;
                    int i = z * _width + x;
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
            _version++;
        }

        /// <summary>Current kind of a cell (void outside the grid): for loaders and presentation.</summary>
        public TerrainCellKind KindAt(int cx, int cz)
            => cx < 0 || cz < 0 || cx >= _width || cz >= _depth ? TerrainCellKind.Void : _kind[cz * _width + cx];
    }
}
