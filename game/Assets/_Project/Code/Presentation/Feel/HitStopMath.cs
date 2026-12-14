using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Pure hit-stop maths (testable, no engine state).</summary>
    public static class HitStopMath
    {
        /// <summary>Freeze duration (s) for a hit: 0 for no damage, hitStopMin..hitStopMax up to the cap damage, never above hitStopMax.</summary>
        public static float Duration(float damage, FeelTuning t)
        {
            if (t == null || damage <= 0f) return 0f;
            float max = Mathf.Max(t.hitStopMax, 0f);
            float min = Mathf.Min(Mathf.Max(t.hitStopMin, 0f), max);
            float k = Mathf.Clamp01(damage / Mathf.Max(t.hitStopCapDamage, 0.01f));
            return Mathf.Min(Mathf.Lerp(min, max, k), max);
        }

        /// <summary>New remaining freeze when a hit adds <paramref name="add"/> to <paramref name="remaining"/>; never above hitStopMax.</summary>
        public static float Extend(float remaining, float add, FeelTuning t)
        {
            if (t == null) return 0f;
            return CanapRena.Core.FreezeMath.Extend(remaining, add, t.hitStopMax); // same function PlayerAgent calls
        }
    }
}
