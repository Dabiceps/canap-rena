using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>Pure maths shared by the visual hit-stop (PlayerAgent in Gameplay, HitStopMath in Presentation).</summary>
    public static class FreezeMath
    {
        /// <summary>New remaining freeze when <paramref name="add"/> seconds are added to <paramref name="remaining"/>; never above <paramref name="cap"/>.</summary>
        public static float Extend(float remaining, float add, float cap)
            => Mathf.Min(Mathf.Max(remaining, 0f) + Mathf.Max(add, 0f), Mathf.Max(cap, 0f));
    }
}
