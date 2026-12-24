using System;
using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Elemental reactions as data (GDD §4.3 rule 4). A reaction fires when a target carries a status with <c>tagA</c> and
    /// another status with <c>tagB</c>. The simulation knows no status id and no reaction id: a new reaction
    /// (e.g. Fire + Poison) is a new line here, zero code. Loaded from Resources/ReactionTable by the world host.
    /// </summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Reaction table", fileName = "ReactionTable")]
    public sealed class ReactionTable : ScriptableObject
    {
        public List<ReactionDefinition> reactions = new List<ReactionDefinition>();
    }

    /// <summary>One reaction. Outputs are all optional (0 = none): direct damage, one explosion, a ring of projectiles.</summary>
    [Serializable]
    public sealed class ReactionDefinition
    {
        public string id;
        [Tooltip("The target must carry a status with all these tags...")]
        public AugTag tagA;
        [Tooltip("...and ANOTHER status with all these tags.")]
        public AugTag tagB;
        [Tooltip("The target must be locked (frozen).")]
        public bool requireLock;
        public bool consumeA = true;
        public bool consumeB = true;
        [Tooltip("Damage to the target, without OnHit nor OnHurt.")]
        public float directDamage;
        public float explosionDamage;
        [Tooltip("Metres. 0 = no explosion.")]
        public float explosionRadius;
        [Tooltip("Projectiles spread evenly around the target. 0 = none.")]
        public int projectileCount;
        public float projectileDamage;
        [Tooltip("Metres flown by each projectile (0 = the owner's spell range).")]
        public float projectileRange;
        [Tooltip("Freezes the target at once for this long. Waits (nothing is consumed) while the target cannot be frozen again. 0 = none.")]
        public float lockSeconds;
        [Tooltip("Tags of the reaction event and of the objects it creates (presentation and OnHit filters).")]
        public AugTag outputTags;
    }
}
