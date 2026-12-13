using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Synergy as data (GDD §4.2-4.3): "if the player owns at least N augmentations tagged X,
    /// augmentations tagged Y are W times more likely in the offer". Never a test on a specific augmentation.
    /// </summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Synergy Rule", fileName = "SYN_")]
    public sealed class SynergyRule : ScriptableObject
    {
        public string id;
        public AugTag ownedTags;
        [Min(1)] public int minOwnedCount = 1;
        public AugTag boostedTags;
        [Min(0f)] public float weightMultiplier = 1.5f;
    }
}
