using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Player tuning. Defaults = GDD §9.1 (starting values). Values marked "not in §9.1" are proposals to validate.
    /// Values augmentations may change are copied as stat bases into the StatSheet (ApplyBaseStats);
    /// feel timings (acceleration, strike frames, buffers) stay here.
    /// </summary>
    [CreateAssetMenu(menuName = "CanapRena/Gameplay/Player Tuning", fileName = "PlayerTuning")]
    public sealed class PlayerTuning : ScriptableObject
    {
        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 6f;
        [Tooltip("Seconds from rest to max speed.")]
        [Min(0.001f)] public float accelerationTime = 0.08f;
        [Tooltip("Seconds from max speed to stop.")]
        [Min(0.001f)] public float decelerationTime = 0.06f;
        [Range(0f, 0.95f)] public float stickDeadZone = 0.2f;

        [Header("Strike")]
        public float strikeDamage = 12f;
        [Tooltip("Full arc in degrees.")]
        public float strikeArc = 120f;
        public float strikeRange = 1.6f;
        [Min(0f)] public float strikeStartup = 0.04f;
        [Min(0f)] public float strikeActive = 0.10f;
        [Min(0f)] public float strikeRecovery = 0.22f;
        public float strikeKnockback = 7f;
        [Tooltip("Speed factor during the whole strike (0.5 = -50 %).")]
        [Range(0f, 1f)] public float strikeMoveSpeedFactor = 0.5f;

        [Header("Spell (base projectile)")]
        public float spellDamage = 15f;
        public float spellSpeed = 14f;
        public float spellRange = 10f;
        [Min(0f)] public float spellCooldown = 0.7f;
        public float spellRadius = 0.25f;
        public float spellKnockback = 3f;

        [Header("Dash")]
        public float dashDistance = 4f;
        [Min(0.001f)] public float dashDuration = 0.16f;
        [Tooltip("Share of the dash distance covered in each of its steps, in order (FEEL §3: 30 m/s x 5, 24, 16, 10 = 15 % x 5, 12, 8, 5 %). The length of a step is dashDuration / count.")]
        public float[] dashProfile = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f, 0.12f, 0.08f, 0.05f };
        [Tooltip("Speed (m/s) pushed into the legs when a dash ends with the stick held; it decays to the walking speed.")]
        public float dashExitSpeed = 10f;
        [Tooltip("Metres added to the lunge of a blow asked for during a dash (KIT: it slides on until the middle of the recovery).")]
        [Min(0f)] public float dashBlowLunge = 0.9f;
        [Tooltip("A dash stops when this share of its move is blocked...")]
        [Range(0f, 1f)] public float dashWallBlocked = 0.8f;
        [Tooltip("...during this many steps in a row (FEEL §3).")]
        [Min(1)] public int dashWallSteps = 2;
        [Tooltip("Invulnerability from the start of the dash.")]
        [Min(0f)] public float dashInvulnerability = 0.12f;
        [Min(0f)] public float dashCooldown = 1.2f;

        [Header("Hit-stop (FEEL §3): the target of a blow stays on the spot for a moment")]
        [Tooltip("Freeze (s) of a blow of hitStopLowDamage or less (the dagger: 20 ms).")]
        [Min(0f)] public float hitStopMin = 0.02f;
        public float hitStopLowDamage = 5f;
        [Tooltip("Freeze (s) at hitStopCapDamage.")]
        [Min(0f)] public float hitStopMax = 0.08f;
        [Min(0.01f)] public float hitStopCapDamage = 26f;
        [Tooltip("Sliding window (s) over which one player's total freeze is capped.")]
        [Min(0.01f)] public float hitStopWindow = 0.3f;
        [Tooltip("Most freeze (s) one player can take within the window, whoever hits them and however often.")]
        [Min(0f)] public float hitStopBudget = 0.08f;

        [Header("Base elements of the spells (what a fire, ice or lightning spell does on its own)")]
        public float baseBurnSeconds = 2f;
        public float baseBurnPerSecond = 3f;
        public float baseFrostSeconds = 2f;
        [Tooltip("Damage of the light touch a dash, a parry or a well gives when a card on it needs a hit (element, lifesteal, kill).")]
        [Min(0f)] public float contactDamage = 6f;
        public float baseFrostSlow = 0.12f;
        public int baseFrostStacks = 3;
        public float baseFrostLock = 0.8f;
        public float baseShockSeconds = 1.5f;

        [Header("Hits")]
        [Tooltip("No single hit goes above this (ARMES §3).")]
        [Min(1f)] public float maxHitDamage = 60f;
        [Tooltip("Damage of a blow that gives the reference strength of a status or an effect (ARMES §3: effects follow the strength of the blow).")]
        [Min(1f)] public float referenceStrikeDamage = 12f;

        [Header("Parry (KIT §1)")]
        [Min(0.01f)] public float parryWindow = 0.2f;
        [Min(0f)] public float parryCooldown = 1.5f;
        [Tooltip("Seconds without any action after a parry that caught nothing.")]
        [Min(0f)] public float parryMissRecovery = 0.25f;
        [Tooltip("Speed pushed into a parried attacker (m/s) and the slow that follows.")]
        public float parryKnockback = 7f;
        [Range(0f, 1f)] public float parrySlow = 0.4f;
        [Min(0f)] public float parrySlowDuration = 0.5f;
        [Tooltip("Seconds without any action nor step for who struck a parried blow (not for a parried shot).")]
        [Min(0f)] public float parryStun = 0.6f;
        [Tooltip("Seconds after a stun during which no parry can stun again: no chain.")]
        [Min(0f)] public float parryStunImmunity = 1.2f;

        [Header("Character")]
        public float maxHealth = 100f;
        [Tooltip("Knockback received x (1 + lostHealth / 100 x growth). GDD §2.3: 1.2.")]
        public float knockbackGrowth = 1.2f;
        [Tooltip("Half-angle of the aim assist cone, degrees.")]
        public float aimAssistAngle = 12f;
        [Tooltip("Not in §9.1: assist range, default = spell range.")]
        public float aimAssistRange = 10f;

        [Header("Buffers")]
        [Min(0f)] public float inputBuffer = 0.16f;
        [Tooltip("Max seconds between two strikes for the second to continue a chain (AUG_MELEE_THIRD, GDD §4.6).")]
        [Min(0f)] public float strikeChainWindow = 0.8f;
        [Min(0f)] public float coyoteTime = 0.1f;

        [Header("Not in §9.1 (proposals)")]
        [Tooltip("Body radius (GDD §2.3: 0.8 m wide).")]
        public float bodyRadius = 0.4f;
        [Tooltip("Knockback velocity lost per second (m/s²). 7 m/s base -> 1.75 m slide.")]
        public float knockbackDeceleration = 14f;
        [Tooltip("Gravity while falling into the void (m/s²).")]
        public float fallGravity = 25f;
        [Tooltip("Death once this many meters below the height where the fall started: 1.1 m = 0.30 s at 25 m/s² (nobody climbs back; the image keeps falling).")]
        public float fallDeathDepth = 1.1f;

        [Header("Terrain collisions (not in §9.1)")]
        [Tooltip("Ground more than this above the feet is an obstacle, less is climbed (ramps, low blocks). INTEGRATION.md: 0.4.")]
        [Min(0f)] public float stepHeight = 0.4f;
        [Tooltip("Height of the body: a block must cross [feet + stepHeight, feet + bodyHeight] to block.")]
        [Min(0.1f)] public float bodyHeight = 1.8f;

        [Header("Spell vs terrain (not in §9.1)")]
        [Tooltip("The spell is blocked by a solid volume crossing [spell y + bottom, spell y + top] (a 1 m cover stops it because it leaves from the feet).")]
        public float projectileSliceBottom = DefaultProjectileSliceBottom;
        public float projectileSliceTop = DefaultProjectileSliceTop;
        [Tooltip("Distance between two terrain probes along the spell's path (m).")]
        [Min(0.02f)] public float projectileProbeSpacing = DefaultProjectileProbeSpacing;

        [Header("Orbs, blink, pillars (not in §9.1)")]
        [Tooltip("Degrees per second of the orbs of AUG_PROJ_ORBIT.")]
        public float orbitTurnSpeed = 200f;
        [Tooltip("Seconds before the same owner's orbs hurt the same target again (GDD §4.3 rule 6).")]
        [Min(0.05f)] public float orbitHitInterval = 0.5f;
        [Tooltip("Step between two landing tests of the blink (m).")]
        [Min(0.02f)] public float blinkProbeSpacing = 0.1f;
        [Tooltip("Distance from a pillar's face at which a glacier pillar freezes (m, on top of the body radius).")]
        public float pillarFreezeReach = 0.15f;
        [Tooltip("Seconds before the same pillar freezes the same target again.")]
        public float pillarFreezeCooldown = 2.5f;

        public const float DefaultProjectileSliceBottom = 0.1f;
        public const float DefaultProjectileSliceTop = 0.9f;
        public const float DefaultProjectileProbeSpacing = 0.2f;

        [Header("Offensive objects (zones, explosions, statuses; not in §9.1)")]
        [Tooltip("Distance between two segments of a trail zone (m).")]
        [Min(0.05f)] public float zoneSegmentSpacing = 0.5f;
        [Tooltip("Seconds between two damage ticks of zones and between two StatusDamage events.")]
        [Min(0.05f)] public float zoneTickInterval = 0.25f;
        [Tooltip("Knockback speed of an explosion (m/s, before the target multiplier).")]
        public float explosionKnockback = 6f;
        [Tooltip("An effect cannot spawn an object of a higher generation (GDD §4.3: depth 2).")]
        [Min(0)] public int maxOffensiveGeneration = 2;
        [Tooltip("Offensive objects a player can have flying at once; the oldest disappears first (GDD 4.3).")]
        [Min(1)] public int maxObjectsPerPlayer = 60;
        [Tooltip("BUILDS.md: objects alive at once for one cast (the shots, their children, the echoes). Beyond it the new ones are not born; nothing in flight is ever removed.")]
        [Min(1)] public int maxObjectsPerLaunch = 40;
        [Tooltip("BUILDS.md: the most one cast takes from one person, all its objects together.")]
        [Min(1f)] public float maxDamagePerLaunch = 60f;
        /// <summary>A child is this share of the size of its mother (BUILDS.md).</summary>
        public const float ChildScale = 0.65f;
        /// <summary>Under this share of the size of the first shot nothing is born any more (BUILDS.md).</summary>
        public const float MinScale = 0.25f;
        [Min(0f)] public float reprieveSeconds = 1.2f;
        [Tooltip("Zones alive at the same time in the world (fixed pool, read when the first player is added).")]
        [Min(1)] public int zonePoolSize = 128;

        /// <summary>Writes the stat bases. Generic multipliers (Knockback, KnockbackTaken) start at 1.</summary>
        public void ApplyBaseStats(StatSheet stats)
        {
            stats.SetBase(StatIds.MoveSpeed, moveSpeed);
            stats.SetBase(StatIds.MaxHealth, maxHealth);
            stats.SetBase(StatIds.StrikeDamage, strikeDamage);
            stats.SetBase(StatIds.StrikeArc, strikeArc);
            stats.SetBase(StatIds.StrikeRange, strikeRange);
            stats.SetBase(StatIds.StrikeKnockback, strikeKnockback);
            stats.SetBase(StatIds.SpellDamage, spellDamage);
            stats.SetBase(StatIds.SpellSpeed, spellSpeed);
            stats.SetBase(StatIds.SpellRange, spellRange);
            stats.SetBase(StatIds.SpellCooldown, spellCooldown);
            stats.SetBase(StatIds.SpellRadius, spellRadius);
            stats.SetBase(StatIds.SpellKnockback, spellKnockback);
            stats.SetBase(StatIds.DashDistance, dashDistance);
            stats.SetBase(StatIds.DashCooldown, dashCooldown);
            stats.SetBase(StatIds.DashInvulnerability, dashInvulnerability);
            stats.SetBase(StatIds.Knockback, 1f);
            stats.SetBase(StatIds.KnockbackTaken, 1f);
            stats.SetBase(StatIds.Acceleration, 1f);
            stats.SetBase(StatIds.HitboxScale, 1f);
            stats.SetBase(StatIds.MagnetRadius, 0f);
            stats.SetBase(StatIds.MagnetTurnRate, 0f);
            stats.SetBase(StatIds.ReactionPower, 1f);
            stats.SetBase(StatIds.ReactionRadius, 1f);
            stats.SetBase(StatIds.OrbitCount, 0f);
            stats.SetBase(StatIds.OrbitRadius, 0f);
            stats.SetBase(StatIds.OrbitDamage, 0f);
            stats.SetBase(StatIds.DashCharges, 1f);
            stats.SetBase(StatIds.DashBlink, 0f);
            stats.SetBase(StatIds.StrikeReflect, 0f);
            stats.SetBase(StatIds.ParryWindow, parryWindow);
            stats.SetBase(StatIds.AimAssist, 0f);
            stats.SetBase(StatIds.Reprieve, 0f);
            stats.SetBase(StatIds.PillarFreeze, 0f);
            stats.SetBase(StatIds.PillarShards, 0f);
            stats.SetBase(StatIds.PillarShardDamage, 0f);
        }
    }
}
