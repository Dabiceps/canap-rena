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
    }
}
