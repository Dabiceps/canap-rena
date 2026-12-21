using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A base spell as data (KIT §5). The shape says what a cast does.</summary>
    [CreateAssetMenu(menuName = "CanapRena/Gameplay/Spell", fileName = "Spell")]
    public sealed class SpellDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string descKey;
        [Tooltip("FIRE, FROST, SHOCK or none (pure magic).")]
        public AugTag element;
        public float cooldown = 0.7f;
        public float damage = 15f;
        public float speed = 14f;
        public float range = 10f;
        public float radius = 0.25f;
        public float knockback = 3f;
        [SerializeReference] public SpellShape shape = new ProjectileShape();
    }
}
