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
        [Tooltip("The effect does nothing when the subject is of a higher generation.")]
        public int maxSourceGeneration;

        public void Execute(EffectContext context)
        {
            if (context?.World == null) return;
            if (context.Args.Generation > maxSourceGeneration) return;
            int count = Mathf.RoundToInt(context.GetValue(countKey));
            if (count < 1) return;
            float angle = context.GetValue(angleKey);
            float damage = context.Args.Amount * context.GetValue(damageFactorKey, 1f);
            float range = string.IsNullOrEmpty(rangeKey) ? 0f : context.GetValue(rangeKey);
            string sourceId = context.Source?.Definition != null ? context.Source.Definition.id : null;
            Vector3 baseDirection = context.Args.Direction;
            for (int i = 0; i < count; i++)
            {
                float offset = layout == FanLayout.AlternatingStep ? AlternatingOffset(i, angle) : EvenOffset(i, count, angle);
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
                };
                context.World.Spawn(in request);
            }
        }

        /// <summary>0 -> +step, 1 -> -step, 2 -> +2 steps, 3 -> -2 steps...</summary>
        public static float AlternatingOffset(int index, float step) => ((index / 2) + 1) * step * (index % 2 == 0 ? 1f : -1f);

        public static float EvenOffset(int index, int count, float total) => count <= 1 ? 0f : -total * 0.5f + total * index / (count - 1);
    }
}
