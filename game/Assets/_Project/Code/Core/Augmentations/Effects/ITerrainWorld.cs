namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// What the simulation exposes to terrain effects (pillar, ice bridge). Separate from IEffectWorld so existing
    /// worlds and fakes stay valid; an effect asks for it with <c>context.World as ITerrainWorld</c>.
    /// </summary>
    public interface ITerrainWorld
    {
        /// <summary>
        /// Lays temporary terrain for <paramref name="seconds"/>. <paramref name="lineLength"/> 0 = the cell of
        /// <paramref name="position"/> moved back 0.3 m along <paramref name="direction"/> (an impact lies inside the block face);
        /// above 0 = every cell of the line position + direction x lineLength. At most <paramref name="maxPerOwner"/> cells of that
        /// kind per owner: the oldest disappears first. True if at least one cell was laid.
        /// </summary>
        bool PlaceTerrain(int ownerId, UnityEngine.Vector3 position, UnityEngine.Vector3 direction, TemporaryKind kind,
            float seconds, int maxPerOwner, float lineLength);
    }
}
