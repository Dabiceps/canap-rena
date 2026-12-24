namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// What the simulation exposes to effects that act on a player's own body (forced dash, spell deviation,
    /// self damage). Separate from IEffectWorld so existing worlds and fakes stay valid; an effect asks for it
    /// with <c>context.World as IPlayerControlWorld</c>.
    /// </summary>
    public interface IPlayerControlWorld
    {
        /// <summary>Announces a dash, then makes the player dash in their move direction after <paramref name="telegraphSeconds"/>. Ignored while one is pending.</summary>
        void RequestForcedDash(int playerId, float telegraphSeconds);

        /// <summary>
        /// Bends the base spell <paramref name="projectileId"/> by a deterministic random angle in
        /// [-maxAngleDegrees, +maxAngleDegrees], one cast out of <paramref name="everyN"/> (counted per player).
        /// </summary>
        void DeviateSpell(int playerId, int projectileId, int everyN, float maxAngleDegrees);

        /// <summary>Damage to the player themself (ignores i-frames, no knockback). A death is credited to their last attacker, else to themself.</summary>
        void DamageSelf(int playerId, float amount, AugTag tags);

        /// <summary>Heals the player by <paramref name="amount"/>, capped at their max health. Ignored when not alive.</summary>
        void HealSelf(int playerId, float amount);

        /// <summary>
        /// Damage thrown back at <paramref name="attackerId"/> by <paramref name="defenderId"/>, with a knockback away from the defender.
        /// Fires no OnHit and no OnHurt (no loop between two reflecting players); a death is credited to the defender.
        /// </summary>
        void ReflectDamage(int defenderId, int attackerId, float amount, float knockback, AugTag tags);

        /// <summary>Strikes chained so far by the player (a strike less than the chain window after the previous one continues it; 0 = none yet).</summary>
        int GetStrikeChain(int playerId);

        /// <summary>
        /// Queues a second launch of the base spell <paramref name="sourceProjectileId"/> after <paramref name="delaySeconds"/>, at
        /// <paramref name="damageFactor"/> of its damage, as generation 1. Fixed-size queue per world, emptied on death and round end.
        /// </summary>
        /// <param name="lineage">The lineage of the echo: the cards that acted on its ancestors plus the echo card (BUILDS.md).</param>
        void RecastSpell(int playerId, int sourceProjectileId, float delaySeconds, float damageFactor, ulong lineage = 0UL);
    }
}
