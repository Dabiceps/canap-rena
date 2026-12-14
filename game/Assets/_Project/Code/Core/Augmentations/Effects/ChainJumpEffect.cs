using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// On a trigger with a target (OnHit), rolls a chance and, on success, jumps to nearby targets (AUG_ELEM_SHOCK).
    /// Stateless. Every number comes from the level values through the keys; the status follows the same keys as
    /// ApplyStatusEffect (empty statusId = no status). The jump is generation + 1 of the subject.
    /// </summary>
    [Serializable]
    public sealed class ChainJumpEffect : IAugmentationEffect
    {
        public string chanceKey = "chance";
        public string targetsKey = "targets";
        public string radiusKey = "radius";
        public string damageKey = "damage";
        public AugTag tags = AugTag.SHOCK;

        public string statusId;
        public AugTag statusTags;
        public string durationKey = "duration";
        public string damagePerSecondKey;
        public string slowPerStackKey;
        public string maxStacksKey;
        public string lockDurationKey;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IChainWorld;
            if (world == null || context.Args.TargetId < 0 || context.Args.TargetId == context.OwnerId) return;
            if (context.Args.SubjectTags.HasAny(AugTag.REACTION)) return; // reaction-born hits never chain (no cascade)
            if (!world.Roll(Read(context, chanceKey))) return;
            var status = new StatusRequest();
            if (!string.IsNullOrEmpty(statusId))
            {
                status = new StatusRequest
                {
                    SourceId = context.OwnerId,
                    TargetId = -1,
                    StatusId = statusId,
                    Tags = statusTags,
                    Duration = Read(context, durationKey),
                    DamagePerSecond = Read(context, damagePerSecondKey),
                    SlowPerStack = Read(context, slowPerStackKey),
                    MaxStacks = (int)Math.Round(Read(context, maxStacksKey)),
                    LockDuration = Read(context, lockDurationKey),
                };
            }
            world.ChainHit(context.OwnerId, context.Args.TargetId, (int)Math.Round(Read(context, targetsKey)),
                Read(context, radiusKey), Read(context, damageKey), tags, context.Args.Generation + 1, in status);
        }

        static float Read(EffectContext context, string key) => string.IsNullOrEmpty(key) ? 0f : context.GetValue(key);
    }
}
