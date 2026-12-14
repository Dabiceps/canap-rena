using System;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Runs <see cref="inner"/> only when the strike that fired the trigger is the Nth of a chain (AUG_MELEE_THIRD: OnStrike, every 3rd).
    /// Stateless: the chain counter lives in the player simulation (IPlayerControlWorld.GetStrikeChain). Any effect can be gated this way.
    /// </summary>
    [Serializable]
    public sealed class StrikeChainEffect : IAugmentationEffect
    {
        public string everyKey = "chainEvery";
        [SerializeReference] public IAugmentationEffect inner;

        public void Execute(EffectContext context)
        {
            var world = context?.World as IPlayerControlWorld;
            if (world == null || inner == null) return;
            int every = Mathf.RoundToInt(context.GetValue(everyKey, 3f));
            int chain = world.GetStrikeChain(context.OwnerId);
            if (every < 1 || chain < every || chain % every != 0) return;
            inner.Execute(context);
        }
    }
}
