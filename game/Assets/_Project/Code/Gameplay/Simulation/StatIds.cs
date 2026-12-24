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

        /// <summary>Rebounds a projectile gets on bouncing surfaces (base 0, scoped PROJ by AUG_PROJ_BOUNCE).</summary>
        public const string Bounces = "Bounces";
        /// <summary>Fraction of damage lost per rebound (0.1 = -10 %).</summary>
        public const string BounceDamageFalloff = "BounceDamageFalloff";

        /// <summary>Targets a projectile passes through before stopping (base 0, scoped PROJ by AUG_PROJ_PIERCE).</summary>
        public const string Pierce = "Pierce";
        /// <summary>Degrees per second (base 0 = off) at which a projectile turns toward the nearest enemy (AUG_PROJ_SEEK).</summary>
        public const string SeekTurnRate = "SeekTurnRate";
        /// <summary>Half-angle in degrees of the homing cone around the projectile direction.</summary>
        public const string SeekCone = "SeekCone";
        /// <summary>1 = the projectile comes back to its owner at the end of its range (base 0, AUG_PROJ_BOOMERANG).</summary>
        public const string BoomerangReturn = "BoomerangReturn";
        /// <summary>Damage multiplier on the return leg (0.7 = 70 %). 0 or less = default 0.7.</summary>
        public const string BoomerangReturnDamage = "BoomerangReturnDamage";

        /// <summary>BUILDS: base 0; per metre travelled, the share of its first radius a shot gains (Avalanche), up to three times that radius. It also carries the crates in its way.</summary>
        public const string AvalancheGrowth = "AvalancheGrowth";
        /// <summary>BUILDS: base 0; above 0 = the shot born at the cast turns around its caster instead of leaving (Satellites). Casting again sends them all.</summary>
        public const string Satellites = "Satellites";
        /// <summary>BUILDS: base 0; above 0 = turning the aim turns the shots of the cast in flight (Laisse).</summary>
        public const string Leash = "Leash";
        /// <summary>BUILDS: base 0; above 0 = the shot born at the cast rises, then falls in three drops where the caster aims (Pluie).</summary>
        public const string Rain = "Rain";
        /// <summary>BUILDS: base 0; above 0 = two of the owner's shots that touch make one bigger (Fusion).</summary>
        public const string Fusion = "Fusion";
        /// <summary>BUILDS: base 0; metres between two seeds (Semis): the OnTravel trigger fires that often.</summary>
        public const string SowEvery = "SowEvery";

        /// <summary>Multiplier (base 1) on acceleration and braking (MAL_SOAP).</summary>
        public const string Acceleration = "Acceleration";
        /// <summary>Multiplier (base 1) on the radius at which this player is hit by strikes, spells and explosions (MAL_BIGHEAD).</summary>
        public const string HitboxScale = "HitboxScale";
        /// <summary>Metres (base 0 = off): enemy projectiles closer than this are bent toward this player (MAL_MAGNET).</summary>
        public const string MagnetRadius = "MagnetRadius";
        /// <summary>Degrees per second (base 0) of that deflection.</summary>
        public const string MagnetTurnRate = "MagnetTurnRate";

        /// <summary>Base 0; above 0 = Foreuse: the owner's explosions destroy every destructible block of their radius.</summary>
        public const string DrillBlocks = "DrillBlocks";

        /// <summary>Multiplier (base 1) on the damage of the elemental reactions credited to this player (Catalyseur: +0.5).</summary>
        public const string ReactionPower = "ReactionPower";
        /// <summary>Multiplier (base 1) on the radius of the explosions of those reactions (Catalyseur: +0.3).</summary>
        public const string ReactionRadius = "ReactionRadius";

        /// <summary>Orbs turning around the player (base 0, AUG_PROJ_ORBIT), their orbit radius and contact damage.</summary>
        public const string OrbitCount = "OrbitCount";
        public const string OrbitRadius = "OrbitRadius";
        public const string OrbitDamage = "OrbitDamage";

        /// <summary>Dashes that can be chained before waiting (base 1, AUG_DASH_DOUBLE); they recharge one at a time.</summary>
        public const string DashCharges = "DashCharges";
        /// <summary>Above 0 = the dash is a teleport through blocks (AUG_DASH_BLINK).</summary>
        public const string DashBlink = "DashBlink";
        /// <summary>Above 0 = strikes send enemy projectiles back as the striker's own (AUG_MELEE_REFLECT).</summary>
        public const string StrikeReflect = "StrikeReflect";
        /// <summary>Length of the parry window in seconds (the base is the tuning value; cards on the parry change it).</summary>
        /// <summary>Degrees either side of the aim inside which an action turns toward the nearest enemy (Tête chercheuse on a strike, a dash, a zone).</summary>
        public const string AimAssist = "AimAssist";
        public const string ParryWindow = "ParryWindow";

        /// <summary>Seconds (base 0 = off) an enemy touching an own pillar is frozen (FUS_GLACIER).</summary>
        public const string PillarFreeze = "PillarFreeze";
        /// <summary>Ice shards a pillar bursts into when it ends, and their damage (FUS_GLACIER).</summary>
        public const string PillarShards = "PillarShards";
        public const string PillarShardDamage = "PillarShardDamage";
        /// <summary>Sursis: above 0, one killing blow per round leaves 1 HP.</summary>
        public const string Reprieve = "Reprieve";
    }
}
