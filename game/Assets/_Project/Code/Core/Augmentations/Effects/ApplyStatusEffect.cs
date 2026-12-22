using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Applies a status to the target of the trigger (OnHit: the player that was hit). Every number comes from
    /// the augmentation's level values through the keys; an empty key = 0 (not used).
    /// Burn: durationKey + damagePerSecondKey. Frost: durationKey + slowPerStackKey + maxStacksKey + lockDurationKey.
    /// </summary>
    [Serializable]
    public sealed class ApplyStatusEffect : IAugmentationEffect
    {
        public string statusId;
        public AugTag tags;
        public string durationKey = "duration";
        public string damagePerSecondKey;
        public string slowPerStackKey;
        public string maxStacksKey;
        public string lockDurationKey;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IStatusWorld;
            if (world == null || string.IsNullOrEmpty(statusId) || context.Args.TargetId < 0) return;
            if (context.Args.TargetId == context.OwnerId) return;
            if (context.Args.SubjectTags.HasAny(AugTag.REACTION)) return; // reaction-born hits apply no status (no cascade)
            // The effect follows the strength of the blow (ARMES §3): a 5-damage dagger stab applies less than a 12-damage sword cut.
            float strength = context.Args.Strength > 0f ? Math.Min(3f, context.Args.Strength) : 1f;
            var request = new StatusRequest
            {
                SourceId = context.OwnerId,
                TargetId = context.Args.TargetId,
                StatusId = statusId,
                Tags = tags,
                Duration = Read(context, durationKey) * strength,
                DamagePerSecond = Read(context, damagePerSecondKey) * strength,
                SlowPerStack = Read(context, slowPerStackKey),
                MaxStacks = (int)Math.Round(Read(context, maxStacksKey)),
                LockDuration = Read(context, lockDurationKey),
            };
            world.ApplyStatus(in request);
        }

        static float Read(EffectContext context, string key) => string.IsNullOrEmpty(key) ? 0f : context.GetValue(key);
    }
}
