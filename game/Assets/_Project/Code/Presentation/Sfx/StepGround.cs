using CanapRena.Level;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>What a foot lands on, for the sound of the steps.</summary>
    public enum StepSurface { Stone, Soil, Grass, Wood, Clay, Wax }

    /// <summary>From a cell of the map to the sound of its floor. Pure: the map says what each cell is drawn as.</summary>
    public static class StepGround
    {
        /// <summary>The surface of a look of Resources/Maps. False = a look nobody has sorted yet: stone.</summary>
        public static bool TryOf(string look, out StepSurface surface)
        {
            switch (look)
            {
                case null: case "": case "brick": case "crown": case "slate": surface = StepSurface.Stone; return true;
                case "soil": case "earth": surface = StepSurface.Soil; return true;
                case "grass": case "moss": surface = StepSurface.Grass; return true;
                case "deck": case "hold": case "hull": case "wood": surface = StepSurface.Wood; return true;
                case "clay": surface = StepSurface.Clay; return true;
                case "comb": case "wax": surface = StepSurface.Wax; return true;
                default: surface = StepSurface.Stone; return false;
            }
        }

        /// <summary>The look of the floor of a cell: under a block, the floor that is seen once it is broken; in a house, planks (as StreetMeshes paints them).</summary>
        public static string FloorLook(ArenaMap map, int x, int z)
        {
            var roofs = map.Roofs;
            for (int i = 0; i < roofs.Count; i++) // no foreach: through the interface it allocates, at each step
            {
                var r = roofs[i];
                if (x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1) return "wood";
            }
            var cell = map.GetCell(x, z);
            if (cell.Kind != CellKind.Wall && cell.Kind != CellKind.Cover) return cell.Look;
            return cell.Ground ?? (TryOf(cell.Look, out _) ? cell.Look : null); // a block of earth stands on earth; a crate says nothing
        }

        /// <summary>Under these feet (metres from the grid origin). No map, outside, unknown = stone.</summary>
        public static StepSurface At(ArenaMap map, Vector3 feet)
        {
            if (map == null) return StepSurface.Stone;
            TryOf(FloorLook(map, Mathf.FloorToInt(feet.x), Mathf.FloorToInt(feet.z)), out var surface);
            return surface;
        }
    }
}
