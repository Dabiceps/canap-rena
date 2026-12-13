namespace CanapRena.Gameplay
{
    /// <summary>
    /// Stat ids read through StatSheet (never fields on the player). Bases come from PlayerTuning;
    /// augmentations modify them with StatModifierEffect. Strike stats are read with the MELEE tag,
    /// spell stats with PROJ, dash stats with DASH.
    /// </summary>
    public static class StatIds
    {
        public const string MoveSpeed = "MoveSpeed";
        public const string MaxHealth = "MaxHealth";

        public const string StrikeDamage = "StrikeDamage";
        public const string StrikeArc = "StrikeArc";
        public const string StrikeRange = "StrikeRange";
        public const string StrikeKnockback = "StrikeKnockback";

        public const string SpellDamage = "SpellDamage";
        public const string SpellSpeed = "SpellSpeed";
        public const string SpellRange = "SpellRange";
        public const string SpellCooldown = "SpellCooldown";
        public const string SpellRadius = "SpellRadius";
        public const string SpellKnockback = "SpellKnockback";

        public const string DashDistance = "DashDistance";
        public const string DashCooldown = "DashCooldown";
        public const string DashInvulnerability = "DashInvulnerability";

        /// <summary>Generic multiplier (base 1) on knockback dealt, scoped by tags (ex. AUG_MELEE_BAT: Multiply, MELEE).</summary>
        public const string Knockback = "Knockback";
        /// <summary>Generic multiplier (base 1) on knockback received (DEF augmentations).</summary>
        public const string KnockbackTaken = "KnockbackTaken";
    }
}
