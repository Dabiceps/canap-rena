namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// What the simulation exposes to chain effects (Arc electrique): a deterministic dice roll and a jump to nearby
    /// targets. Separate from IEffectWorld; an effect asks for it with <c>context.World as IChainWorld</c>.
    /// </summary>
    public interface IChainWorld
    {
        /// <summary>True with probability <paramref name="probability"/> (0 or less = never, 1 or more = always, no draw in those cases). Seeded, deterministic.</summary>
        bool Roll(float probability);

        /// <summary>
        /// Hits up to <paramref name="maxTargets"/> living players within <paramref name="radius"/> of <paramref name="fromTargetId"/>
        /// (never the owner, never the origin target), nearest first. Damage fires no OnHit and no OnHurt (no loop); a death is credited to the owner.
        /// Then <paramref name="status"/> is applied to each target hit (empty StatusId = none; TargetId is filled per target).
        /// Returns the number of targets hit.
        /// </summary>
        int ChainHit(int ownerId, int fromTargetId, int maxTargets, float radius, float damage, AugTag tags, int generation, in StatusRequest status);
    }
}
