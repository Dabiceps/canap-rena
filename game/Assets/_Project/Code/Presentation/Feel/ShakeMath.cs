using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Pure screen-shake maths (testable).</summary>
    public static class ShakeMath
    {
        /// <summary>Amplitude (m) of a hit: 0 if the shake is disabled or the hit is too weak, else shakeMin..shakeMax at the cap damage.</summary>
        public static float Amplitude(float damage, FeelTuning t) => Amplitude(damage, t, 1f);

        /// <summary><paramref name="scale"/>: the player's option, 0 / 0.5 / 1 (0 = nothing moves).</summary>
        public static float Amplitude(float damage, FeelTuning t, float scale)
        {
            if (t == null || !t.shakeEnabled || scale <= 0f || damage <= 0f || damage < t.shakeMinDamage) return 0f;
            float max = Mathf.Max(t.shakeMax, 0f);
            float min = Mathf.Min(Mathf.Max(t.shakeMin, 0f), max);
            float k = Mathf.Clamp01(damage / Mathf.Max(t.shakeCapDamage, 0.01f));
            return Mathf.Min(Mathf.Lerp(min, max, k), max) * Mathf.Clamp01(scale);
        }

        /// <summary>Cumulates a new shake on the current amplitude; the cap shakeMax is never exceeded.</summary>
        public static float Accumulate(float current, float add, FeelTuning t)
        {
            if (t == null || !t.shakeEnabled) return 0f;
            return Mathf.Min(Mathf.Max(current, 0f) + Mathf.Max(add, 0f), Mathf.Max(t.shakeMax, 0f));
        }

        /// <summary>Shake offset on the screen axes of the current camera (right and up of the possibly rotated camera).</summary>
        public static Vector3 Offset(Vector3 cameraRight, Vector3 cameraUp, Vector2 r) => cameraRight * r.x + cameraUp * r.y;

        /// <summary>Damped amplitude after dt seconds (exponential).</summary>
        public static float Damp(float amplitude, float dt, FeelTuning t)
            => t == null ? 0f : amplitude * Mathf.Exp(-Mathf.Max(t.shakeDamping, 0f) * Mathf.Max(dt, 0f));
    }
}
