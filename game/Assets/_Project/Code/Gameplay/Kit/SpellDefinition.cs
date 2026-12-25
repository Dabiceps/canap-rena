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
        [Tooltip("Offered by the draft.")]
        public bool draftable;
        [Tooltip("FIRE, FROST, SHOCK or none (pure magic).")]
        public AugTag element;
        public SpellForm form = SpellForm.Projectile;
        public float cooldown = 0.7f;
        public float damage = 15f;
        public float speed = 14f;
        public float range = 10f;
        public float radius = 0.25f;
        public float knockback = 3f;
        [Tooltip("Bodies a projectile goes through before it stops.")]
        [Min(0)] public int pierce;
        [Tooltip("Seconds a zone, a wall, a pole, a well or a double lasts.")]
        public float duration = 4f;
        [Tooltip("Full opening of a cone, in degrees.")]
        public float arc = 90f;
        /// <summary>The card works with this spell: its form accepts it (a spell the cards can copy has a strong moment, whatever its form), or the shape takes this card of the ball on its own object (SpellShape.AcceptsBuildCard).</summary>
        public bool Takes(AugmentationDefinition card) => card.AcceptsForm((int)form | (shape != null && shape.MakesChildren ? (int)SpellForm.Moment : 0)) || (shape != null && shape.AcceptsBuildCard(card.id));

        [SerializeReference] public SpellShape shape = new ProjectileShape();
    }
}
