using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Game feel tuning (GDD §10.1): local hit-stop, screen shake, see-through blocks. Presentation only.
    /// Loaded by <see cref="Load"/> from Resources/FeelTuning (optional asset), else the defaults of the code.
    /// </summary>
    [CreateAssetMenu(menuName = "CanapRena/Presentation/Feel Tuning", fileName = "FeelTuning")]
    public sealed class FeelTuning : ScriptableObject
    {
        [Header("Hit-stop (local, visual only)")]
        [Tooltip("Freeze duration (s) of a hit that deals a little damage.")]
        [Min(0f)] public float hitStopMin = 0.02f;
        [Tooltip("Freeze duration (s) at the damage cap. Also the cap of the cumulated freeze.")]
        [Min(0f)] public float hitStopMax = 0.08f;
        [Tooltip("Damage from which the hit-stop reaches its maximum.")]
        [Min(0.01f)] public float hitStopCapDamage = 26f;
        [Tooltip("Time (s) for the visual to catch up with the simulation after a freeze.")]
        [Min(0.001f)] public float hitStopCatchUp = 0.06f;

        [Header("Screen shake")]
        public bool shakeEnabled = true;
        [Tooltip("Hits below this damage do not shake.")]
        [Min(0f)] public float shakeMinDamage = 6f;
        [Tooltip("Amplitude (m) of the smallest shaking hit.")]
        [Min(0f)] public float shakeMin = 0.02f;
        [Tooltip("Amplitude (m) at the damage cap. Also the cap of the cumulated shake.")]
        [Min(0f)] public float shakeMax = 0.12f;
        [Tooltip("Damage from which the shake reaches its maximum.")]
        [Min(0.01f)] public float shakeCapDamage = 30f;
        [Tooltip("Seconds until the shake is over.")]
        [Min(0.01f)] public float shakeDuration = 0.2f;
        [Tooltip("Exponential damping per second of the amplitude.")]
        [Min(0f)] public float shakeDamping = 12f;

        [Header("Camera rotation (between rounds)")]
        [Tooltip("Turn the camera around the arena once per interlude (vote or draft). Off = fixed camera. -noRotate also turns it off.")]
        public bool cameraRotationEnabled = true;
        [Tooltip("Duration (s, unscaled time) of one rotation.")]
        [Min(0.01f)] public float cameraRotationSeconds = 1f;
        [Tooltip("Angle (degrees, clockwise seen from above) of one rotation.")]
        public float cameraRotationStepDegrees = 90f;

        [Header("Occluding blocks")]
        [Range(0f, 1f)] public float occluderAlpha = 0.3f;
        [Min(0.001f)] public float occluderFadeSeconds = 0.12f;

        static FeelTuning _cached;

        public static FeelTuning Load()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<FeelTuning>("FeelTuning");
            if (_cached == null) _cached = CreateInstance<FeelTuning>();
            return _cached;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => _cached = null;
    }
}
