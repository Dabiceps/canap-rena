using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A weapon as data (KIT §3): it changes the strike and nothing else. No weapon = PlayerTuning (light sword).</summary>
    [CreateAssetMenu(menuName = "CanapRena/Gameplay/Weapon", fileName = "Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public string id;
        public string nameKey;
        public string descKey;
        public float damage = 12f;
        public float arc = 120f;
        public float range = 1.6f;
        public float knockback = 7f;
        [Min(0f)] public float startup = 0.06f;
        [Min(0f)] public float active = 0.10f;
        [Min(0f)] public float recovery = 0.20f;
        [Tooltip("Share of the walking speed left to the stick during the blow. With a lunge, keep it small: the blow leads.")]
        [Range(0f, 1f)] public float moveSpeedFactor = 0.5f;
        [Header("Lunge")]
        [Tooltip("Metres the blow carries its wielder toward the aim, one value per blow of a chain (light sword: 0.4, 0.4, 0.9). Empty = none.")]
        public float[] lunge;
        [Tooltip("The lunge starts at this share of the startup (heavy sword: he winds up first) and ends with the blow.")]
        [Range(0f, 1f)] public float lungeFrom;
        [Header("Kind")]
        public WeaponKind kind;

        [Header("Ranged (crossbow, bow, disc)")]
        [Tooltip("Speed of the bolt, the arrow or the disc outward (m/s). Range, damage and knockback are the fields above.")]
        public float projectileSpeed = 18f;
        [Tooltip("Crossbow: damage beyond nearRange.")]
        public float farDamage;
        public float nearRange;
        [Tooltip("Crossbow: bolts before the reload, and the reload (a dash ends it at once).")]
        [Min(1)] public int ammo = 3;
        [Min(0f)] public float reloadSeconds = 1.24f;
        [Header("Bow: charge")]
        [Tooltip("Seconds of holding for the full charge, counted from the end of the startup. The damage, range, speed and knockback below are the full-charge values.")]
        [Min(0f)] public float chargeSeconds = 0.70f;
        [Tooltip("The perfect release: the arrow pierces everyone if let go within this time after the full charge.")]
        [Min(0f)] public float flashSeconds = 0.20f;
        public float fullDamage = 25f, fullRange = 11f, fullSpeed = 24f, fullKnockback = 5f;
        [Header("Disc")]
        public float discReturnSpeed = 18f;
        public float discReturnDamage = 18f;
        [Tooltip("Seconds planted before it comes back by itself.")]
        public float discAutoReturn = 4f;
        [Tooltip("Gravity (m/s²) of the disc dropping to the ground at the end of its flight: 30 = 0.26 s from 1 m, 0.45 s from 3 m.")]
        [Min(1f)] public float discFallGravity = 30f;

        [Header("Melee shape")]
        [Tooltip("0 = an arc. Above 0 = a straight line this wide (spear): the range is its length.")]
        [Min(0f)] public float lineWidth;
        [Tooltip("Spear: the last metres of the line hit harder, the shaft pulls the target toward the tip.")]
        [Min(0f)] public float tipLength;
        [Min(1f)] public float tipMultiplier = 2f;
        [Tooltip("Dagger: damage multiplier on a target turned away (the rear third).")]
        [Min(1f)] public float backMultiplier = 1f;
        [Tooltip("Light sword: the third blow of a chain pushes harder and carries the wielder forward.")]
        [Min(0f)] public float thirdKnockback;
        [Min(0f)] public float thirdAdvance;
        [Tooltip("Holding the button strikes again by itself (dagger).")]
        public bool autoRepeat;
        [Tooltip("The blow breaks destructible blocks in its arc (heavy sword).")]
        public bool breaksBlocks;

        [Header("Feel")]
        [Tooltip("Nobody can push the wielder during the startup and the blow (heavy sword); a dash cannot cancel the startup.")]
        public bool uninterruptible;
        [Tooltip("Seconds of recovery that must pass before a dash may cancel it (heavy sword: 0.22).")]
        [Min(0f)] public float dashCancelRecoveryFrom;
    }
}
