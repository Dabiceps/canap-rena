using System.Collections.Generic;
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
            var from = new float[n];
            var to = new float[n];
            for (int z = 0; z < d; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    var cell = map.GetCell(x, z);
                    levels[i] = cell.Level;
                    from[i] = cell.From;
                    to[i] = cell.To;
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
                        default:
                            kinds[i] = TerrainCellKind.Void;
                            levels[i] = NearestLevel(map, x, z); // an ice slab laid there continues the street next to it
                            break;
                    }
                }
            }
            var extras = new TerrainExtras { RampFrom = from, RampTo = to, Roofs = Roofs(map) };
            if (map.HasZones)
            {
                extras.Zones = new int[n];
                for (int i = 0; i < n; i++) extras.Zones[i] = map.RingOf(i % w, i / w);
            }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ, extras);
        }

        /// <summary>One roof slice per column of a house. It falls with the first wall it loses (gable columns: with the second).</summary>
        static TerrainRoof[] Roofs(ArenaMap map)
        {
            var list = new List<TerrainRoof>();
            foreach (var roof in map.Roofs)
                for (int x = roof.X0; x <= roof.X1; x++)
                {
                    var cells = new List<int>();
                    var supports = new List<int>();
                    for (int z = roof.Z0; z <= roof.Z1; z++)
                    {
                        cells.Add(z * map.Width + x);
                        if (map.GetCell(x, z).Kind == CellKind.Wall) supports.Add(z * map.Width + x);
                    }
                    bool gable = x == roof.X0 || x == roof.X1;
                    list.Add(new TerrainRoof
                    {
                        Cells = cells.ToArray(), Supports = supports.ToArray(), MinSupports = supports.Count - (gable ? 1 : 0),
                        Bottom = roof.Y, Top = roof.Y + roof.Rise,
                    });
                }
            return list.ToArray();
        }

        static int NearestLevel(ArenaMap map, int x, int z)
        {
            int best = int.MaxValue, level = 0;
            for (int dz = -3; dz <= 3; dz++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    var c = map.GetCell(x + dx, z + dz);
                    int d = dx * dx + dz * dz;
                    if (c.Kind == CellKind.Void || d >= best) continue;
                    best = d;
                    level = c.Level;
                }
            return level;
        }
    }
}
