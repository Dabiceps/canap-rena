using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>An augmentation is pure data (GDD §4.5). A new augmentation = a new asset of this type, no code.</summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Augmentation", fileName = "AUG_")]
    public sealed class AugmentationDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string descKey;
        public RarityDefinition rarity;
        public FamilyDefinition family;
        public AugTag tags;
        [Tooltip("Posed on one carrier chosen by the player (KIT §4) instead of applying to the player.")]
        public bool transformation;
        [Tooltip("Transformation only: the kinds of carrier that can take it.")]
        public CarrierMask accepts = CarrierMask.All;
        [UnityEngine.Tooltip("On a spell: the forms of spell it works with (1 projectile, 2 area, 4 zone, 8 wall, 16 well, 32 double, 64 orb; 127 = all). Gameplay.SpellForm, kept as a number here because Core cannot see Gameplay.")]
        public int spellForms = 255;
        [UnityEngine.Tooltip("Element card: the family passive it lays on whoever its carrier touches (SORTS_V3 §4). On the weapon it goes through the gauge of the target, elsewhere it acts at each touch.")]
        public AugTag passive;

        /// <summary>Gameplay.SpellForm.Moment: a spell whose cards all act at its strong moment (SORTS_V3 §3). It refuses none.</summary>
        public const int MomentForm = 256;

        /// <summary>True when this card works with a spell of that form.</summary>
        public bool AcceptsForm(int form) => (form & (momentRefused ? spellForms : spellForms | MomentForm)) != 0;

        [UnityEngine.Tooltip("BUILDS: the card needs a shot that flies (a ball): it is refused by the spells of strong moments (Tornade, Muraille...), which accept the others whatever they say.")]
        public bool momentRefused;

        [UnityEngine.Tooltip("The card acts through a hit (element, lifesteal, kill). On a dash, a parry or a well, which hit no one by themselves, it makes them touch: the dash path, the parried attacker and its neighbours, the bodies inside the well take a light hit that carries the card.")]
        public bool contact;
        [UnityEngine.Tooltip("Weapon card (ARMES §7): taking it swaps the wielded weapon for this one (id of a WeaponDefinition). The card is not kept.")]
        public string grantsWeaponId;
        [UnityEngine.Tooltip("Weapon card: id of the silver transformation that comes with the new weapon.")]
        public string bonusCardId;
        [UnityEngine.Tooltip("Prismatic weapon variant: the weapon it was made for (its original effect). Takes no place and stays when the weapon changes.")]
        public string weaponId;
        [UnityEngine.Tooltip("Variant: other weapons (ids, comma separated) it also works with. Offered with those weapons too. Empty = only weaponId.")]
        public string alsoWeaponIds = "";

        /// <summary>A weapon variant is offered, and acts, with its own weapon and the ones of alsoWeaponIds.</summary>
        public bool WorksWithWeapon(string weapon)
        {
            if (string.IsNullOrEmpty(weaponId) || string.IsNullOrEmpty(weapon)) return false;
            if (weapon == weaponId) return true;
            return !string.IsNullOrEmpty(alsoWeaponIds) && ("," + alsoWeaponIds.Replace(" ", "") + ",").Contains("," + weapon + ",");
        }
        [UnityEngine.Tooltip("Card that plays with the player's other cards when it is chosen, then is gone (no carrier, no effect list).")]
        public MetaCardKind meta;
        [UnityEngine.TextArea]
        [UnityEngine.Tooltip("Why the card refuses the carriers or spell forms it does not accept (shown in docs/qa/COMBOS.md).")]
        public string refusalNote = "";
        [Min(1)] public int maxLevel = 3;
        [Tooltip("values[level-1]. Missing levels reuse the last defined one.")]
        public List<LevelValues> values = new List<LevelValues>();
        [Header("Presentation (ids only, resolved by the presentation layer)")]
        public string vfxId;
        public string sfxId;
        public string iconId;
        [Tooltip("Fusion only: both parents must be owned.")]
        public List<AugmentationDefinition> fusionParents = new List<AugmentationDefinition>();
        public List<EffectBinding> effects = new List<EffectBinding>();

        public int MaxLevel => rarity != null ? Mathf.Min(maxLevel, rarity.maxLevelCap) : maxLevel;

        /// <summary>Value of <paramref name="key"/> at <paramref name="level"/> (1-based).</summary>
        public bool TryGetValue(string key, int level, out float value)
        {
            value = 0f;
            if (values == null || values.Count == 0) return false;
            int index = Mathf.Clamp(level - 1, 0, values.Count - 1);
            for (int i = index; i >= 0; i--)
            {
                if (values[i] != null && values[i].TryGet(key, out value)) return true;
            }
            return false;
        }
    }
}
