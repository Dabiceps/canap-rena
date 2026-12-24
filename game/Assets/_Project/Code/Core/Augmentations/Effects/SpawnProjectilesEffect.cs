using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    public enum FanLayout
    {
        /// <summary>count extra projectiles alternating right / left of the subject direction, angle degrees between neighbours (Salve: +2 at 15 degrees).</summary>
        AlternatingStep = 0,
        /// <summary>count projectiles spread evenly over angle degrees in total, centred on the subject direction (Fourche: 3 over 60; count 1 = straight ahead).</summary>
        EvenTotal = 1,
        /// <summary>count projectiles evenly around a full circle of angle degrees (Oeil du cyclone, Feu d'artifice: 8 over 360 = every 45 degrees, no duplicate at the seam).</summary>
        Ring = 2,
        /// <summary>One projectile at a right angle to the subject, on the left then the right at each call (Semis: Args.Chain counts the calls).</summary>
        Side = 3,
    }

    /// <summary>
    /// Spawns projectiles around the direction of the trigger subject. One class, three augmentations in data:
    /// Salve (OnCast, AlternatingStep), Fourche (OnImpact, EvenTotal), Lame d'onde (OnStrike, count 1, range 5).
    /// Damage = the subject's Args.Amount x damageFactor. The spawned projectile is generation + 1 and the world
    /// re-fires OnCast for it, so inheritable PROJ effects (trail...) apply: stop the recursion with maxSourceGeneration.
    /// </summary>
    [Serializable]
    public sealed class SpawnProjectilesEffect : IAugmentationEffect
    {
        [Tooltip("Tags of the spawned projectiles (PROJ is always added by the world). Ex. MELEE for the strike wave.")]
        public AugTag tags;
        public FanLayout layout;
        public string countKey = "count";
        public string angleKey = "angle";
        public string damageFactorKey = "damageFactor";
        [Tooltip("Flight distance in metres; empty key or 0 = the owner's spell range.")]
        public string rangeKey;
        [Tooltip("Size of what it makes relative to the subject (BUILDS.md: a child is 0.65 of its mother). Empty key = 1.")]
        public string scaleKey = "scale";
        [Tooltip("A card that is not tracked (global) does nothing when the subject is of a higher generation. A card of a carrier acts once per lineage instead.")]
        public int maxSourceGeneration;
        [Tooltip("Optional stat of the owner (read with the PROJ tag) used as base damage instead of the subject's Args.Amount: for triggers without a damage (Periodic, OnKill). Ex. SpellDamage = a base spell.")]
        public string baseDamageStat;
        [Tooltip("Ring only: the copies of a spell that does not fly (a line, a wall, a shadow, a whirl) are made all the same, one per direction (Division).")]
        public bool copyStandingSpells;

        public void Execute(EffectContext context)
        {
            if (context?.World == null) return;
            if (context.Blocked(maxSourceGeneration)) return;
            int count = Mathf.RoundToInt(context.GetValue(countKey));
            if (count < 1) return;
            float angle = context.GetValue(angleKey);
            float baseDamage = !string.IsNullOrEmpty(baseDamageStat) && context.OwnerStats != null ? context.OwnerStats.Get(baseDamageStat, AugTag.PROJ) : context.Args.Amount;
            float damage = baseDamage * context.GetValue(damageFactorKey, 1f);
            float range = string.IsNullOrEmpty(rangeKey) ? 0f : context.GetValue(rangeKey);
            string sourceId = context.Source?.Definition != null ? context.Source.Definition.id : null;
            Vector3 baseDirection = context.Args.Direction;
            float scale = context.SubjectScale * (string.IsNullOrEmpty(scaleKey) ? 1f : context.GetValue(scaleKey, 1f));
            ulong lineage = context.LineageAfter;
            for (int i = 0; i < count; i++)
            {
                float offset = layout == FanLayout.Side ? (context.Args.Chain % 2 == 1 ? 90f : -90f) : layout == FanLayout.AlternatingStep ? AlternatingOffset(i, angle) : layout == FanLayout.Ring ? RingOffset(i, count, angle) : EvenOffset(i, count, angle);
                var request = new SpawnRequest
                {
                    OwnerId = context.OwnerId,
                    SourceAugmentationId = sourceId,
                    Kind = OffensiveKind.Projectile,
                    Tags = tags,
                    Generation = context.Args.Generation + 1,
                    Position = context.Args.Position,
                    Direction = Quaternion.AngleAxis(offset, Vector3.up) * baseDirection,
                    Damage = damage,
                    Range = range,
                    CopyFactor = layout == FanLayout.Ring && !copyStandingSpells ? 0f : context.GetValue(damageFactorKey, 1f), Ring = layout == FanLayout.Ring,
                    CopyTurn = offset,
                    CopyStep = layout == FanLayout.AlternatingStep ? angle : count > 1 ? angle / (count - 1) : 0f,
                    Lineage = lineage, Scale = scale, ScaleToMother = scale / context.SubjectScale, LaunchId = context.Args.LaunchId,
                };
                context.World.Spawn(in request);
            }
        }

        /// <summary>0 -> +step, 1 -> -step, 2 -> +2 steps, 3 -> -2 steps...</summary>
        public static float AlternatingOffset(int index, float step) => ((index / 2) + 1) * step * (index % 2 == 0 ? 1f : -1f);

        public static float RingOffset(int index, int count, float total) => count <= 0 ? 0f : total * index / count;

        public static float EvenOffset(int index, int count, float total) => count <= 1 ? 0f : -total * 0.5f + total * index / (count - 1);
    }
}
