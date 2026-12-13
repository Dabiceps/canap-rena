using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Family = the verb an augmentation touches (projectile, melee, dash, element, map...). A new family is a new asset.</summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Family", fileName = "FAM_")]
    public sealed class FamilyDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string iconId;
        [Tooltip("Effect phase of this family's augmentations on a same trigger (used if the rarity sets none). Empty = default effect phase.")]
        public ResolutionPhase resolutionPhase;
    }
}
