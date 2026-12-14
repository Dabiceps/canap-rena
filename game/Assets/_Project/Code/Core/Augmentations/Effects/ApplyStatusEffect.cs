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
            var request = new StatusRequest
            {
                SourceId = context.OwnerId,
                TargetId = context.Args.TargetId,
                StatusId = statusId,
                Tags = tags,
                Duration = Read(context, durationKey),
                DamagePerSecond = Read(context, damagePerSecondKey),
                SlowPerStack = Read(context, slowPerStackKey),
                MaxStacks = (int)Math.Round(Read(context, maxStacksKey)),
                LockDuration = Read(context, lockDurationKey),
            };
            world.ApplyStatus(in request);
        }

        static float Read(EffectContext context, string key) => string.IsNullOrEmpty(key) ? 0f : context.GetValue(key);
    }
}
