using CanapRena.Core;

namespace CanapRena.Level
{
    /// <summary>Level -> Core adapter: the simulation reads the arena through <see cref="ITerrain"/>, never through ArenaMap.</summary>
    public static class ArenaTerrain
    {
        /// <summary>
        /// Builds the pure terrain of a map (cell (x, z) of the map = cell (x, z) of the terrain, metres from the grid
        /// origin). Wall and cover become blocks; a ramp keeps its rise direction. A fresh instance each call.
        /// </summary>
        public static GridTerrain Build(ArenaMap map)
        {
            int w = map.Width, d = map.Depth, n = w * d;
            var kinds = new TerrainCellKind[n];
            var levels = new int[n];
            var heights = new float[n];
            var bounces = new bool[n];
            var destructible = new bool[n];
            var riseX = new sbyte[n];
            var riseZ = new sbyte[n];
            for (int z = 0; z < d; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    var cell = map.GetCell(x, z);
                    levels[i] = cell.Level;
                    switch (cell.Kind)
                    {
                        case CellKind.Floor: kinds[i] = TerrainCellKind.Floor; break;
                        case CellKind.Wall:
                        case CellKind.Cover:
                            kinds[i] = TerrainCellKind.Block;
                            heights[i] = cell.Height;
                            bounces[i] = cell.Bounces;
                            destructible[i] = cell.Destructible;
                            break;
                        case CellKind.Ramp:
                            kinds[i] = TerrainCellKind.Ramp;
                            riseX[i] = (sbyte)cell.Rises.x;
                            riseZ[i] = (sbyte)cell.Rises.y;
                            break;
                        default: kinds[i] = TerrainCellKind.Void; break;
                    }
                }
            }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ);
        }
    }
}
