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
        [Range(0f, 1f)] public float moveSpeedFactor = 0.5f;
        [Tooltip("Nobody can push the wielder during the startup and the blow (heavy sword); a dash cannot cancel the startup.")]
        public bool uninterruptible;
        [Tooltip("Seconds of recovery that must pass before a dash may cancel it (heavy sword: 0.22).")]
        [Min(0f)] public float dashCancelRecoveryFrom;
    }
}
