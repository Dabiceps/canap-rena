namespace CanapRena.Core
{
    /// <summary>Temporary cell laid by an augmentation (pillar on floor, slab over void, hole in a floor).</summary>
    public enum TemporaryKind : byte { None = 0, Pillar = 1, Slab = 2, Hole = 3 }

    /// <summary>
    /// What the pure simulation knows about the arena. Plan coordinates are metres: cell (cx, cz) covers
    /// [cx, cx+1] x [cz, cz+1]; floor level L has its top face at y = L. Outside the grid = void.
    /// Implemented by <see cref="GridTerrain"/>; read by Gameplay (collisions, round), filled by Level (loader).
    /// No allocation per call, deterministic, no UnityEngine type.
    /// </summary>
    public interface ITerrain
    {
        int Width { get; }
        int Depth { get; }

        /// <summary>Increments on every change (DestroyBlock, CollapseRing, Reset): presentation redraws when it moves.</summary>
        int Version { get; }

        /// <summary>
        /// Walkable surface height at (x, z): floor level, ramp slope (continuous along the rise axis),
        /// or top of a solid block (level + height). False = void (nothing to stand on).
        /// </summary>
        bool TryGetGroundHeight(float x, float z, out float y);

        /// <summary>
        /// True if the solid block of cell (cx, cz) (wall or cover, from its floor level to level + height)
        /// or the standing roof over it overlaps the vertical span [yFrom, yTo]. Touching exactly (yFrom == block top) is not blocked.
        /// <paramref name="bounces"/> = projectiles bounce on it (low walls). Void, floor and ramp cells never block.
        /// </summary>
        bool IsBlocked(int cx, int cz, float yFrom, float yTo, out bool bounces);

        /// <summary>Same test for the cell containing the point (x, z) (projectiles, dash probes).</summary>
        bool IsBlockedAt(float x, float z, float yFrom, float yTo, out bool bounces);

        /// <summary>Removes a destructible block (the cell becomes plain floor of its level), or the roof over an open cell. False if none to remove.</summary>
        bool DestroyBlock(int cx, int cz);

        /// <summary>Turns every cell of collapse zone k into void (v1 maps: ring min(x, z, width-1-x, depth-1-z) == k). Returns the cells changed.</summary>
        int CollapseRing(int k);

        /// <summary>
        /// Lays a temporary cell. Pillar: only on a <see cref="TerrainCellKind.Floor"/> cell (becomes a height-1, bouncing,
        /// destructible block). Slab: only on non-collapsed void (becomes level-0 floor).
        /// Hole: only on a floor cell (becomes void until it is removed). Version++ on success.
        /// </summary>
        bool PlaceTemporary(int cx, int cz, TemporaryKind kind);

        /// <summary>Puts the cell back to its state before <see cref="PlaceTemporary"/> (a collapsed cell stays void). False if none.</summary>
        bool RemoveTemporary(int cx, int cz);

        /// <summary>The temporary kind currently on the cell (None if none, outside the grid, destroyed or collapsed).</summary>
        TemporaryKind TemporaryAt(int cx, int cz);

        /// <summary>Back to the initial state (new round). Version still increments.</summary>
        void Reset();
    }
}
