using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Relaunches the base spell once more after a delay at a fraction of its damage (AUG_PRISM_ECHO: OnCast, 0.35 s, 60 %).
    /// Only the base spell (generation 0) echoes: the echo is generation 1 and is not echoed.
    /// </summary>
    [Serializable]
    public sealed class RecastSpellEffect : IAugmentationEffect
    {
        public string delayKey = "delay";
        public string damageFactorKey = "damageFactor";
        public int maxSourceGeneration = 0;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null || context.Blocked(maxSourceGeneration)) return;
            world.RecastSpell(context.OwnerId, context.Args.SubjectId, context.GetValue(delayKey), context.GetValue(damageFactorKey, 1f), context.LineageAfter);
        }
    }
}
