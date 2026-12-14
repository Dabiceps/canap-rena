using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Rarity tier as data (Silver, Gold, Prismatic, Fusion, Malus...). A new tier is a new asset.</summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Rarity", fileName = "RAR_")]
    public sealed class RarityDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        [Tooltip("Base weight in the offer draw. 0 = never offered by the normal draw.")]
        [Min(0f)] public float offerWeight = 1f;
        [Tooltip("Upper bound for maxLevel of augmentations of this rarity (1 = no levels).")]
        [Min(1)] public int maxLevelCap = 3;
        [Tooltip("Anti-snowball malus (GDD §5.5).")]
        public bool isMalus;
        [Tooltip("Only offered when all fusionParents are owned.")]
        public bool requiresFusionParents;
        public string frameStyleId;
        [Tooltip("Colour of the card frame (read by the UI, no switch on the rarity id).")]
        public Color frameColor = Color.white;
        [Tooltip("Animated frame (prismatic, fusion).")]
        public bool animatedFrame;
        [Tooltip("Effect phase of this rarity's augmentations on a same trigger (wins over the family's). Empty = family's, else default.")]
        public ResolutionPhase resolutionPhase;
    }
}
