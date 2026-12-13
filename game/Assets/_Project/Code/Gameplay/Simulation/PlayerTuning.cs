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
        [Min(0f)] public float strikeStartup = 0.06f;
        [Min(0f)] public float strikeActive = 0.10f;
        [Min(0f)] public float strikeRecovery = 0.20f;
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
        [Min(0.001f)] public float dashDuration = 0.15f;
        [Tooltip("Invulnerability from the start of the dash.")]
        [Min(0f)] public float dashInvulnerability = 0.12f;
        [Min(0f)] public float dashCooldown = 1.2f;

        [Header("Character")]
        public float maxHealth = 100f;
        [Tooltip("Knockback received x (1 + lostHealth / 100 x growth). GDD §2.3: 1.2.")]
        public float knockbackGrowth = 1.2f;
        [Tooltip("Half-angle of the aim assist cone, degrees.")]
        public float aimAssistAngle = 12f;
        [Tooltip("Not in §9.1: assist range, default = spell range.")]
        public float aimAssistRange = 10f;

        [Header("Buffers")]
        [Min(0f)] public float inputBuffer = 0.12f;
        [Min(0f)] public float coyoteTime = 0.1f;

        [Header("Not in §9.1 (proposals)")]
        [Tooltip("Body radius (GDD §2.3: 0.8 m wide).")]
        public float bodyRadius = 0.4f;
        [Tooltip("Knockback velocity lost per second (m/s²). 7 m/s base -> 1.75 m slide.")]
        public float knockbackDeceleration = 14f;
        [Tooltip("Gravity while falling into the void (m/s²).")]
        public float fallGravity = 25f;
        [Tooltip("Death once this many meters below the height where the fall started.")]
        public float fallDeathDepth = 5f;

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
        }
    }
}
