using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Pure maths of the camera rotation around the arena (testable). Angles in degrees, positive = clockwise seen from above.</summary>
    public static class CameraOrbitMath
    {
        /// <summary>Yaw of the target angle number <paramref name="index"/>: base + step x index, wrapped to [0, 360).</summary>
        public static float TargetYaw(float baseYaw, float stepDegrees, int index)
            => Mathf.Repeat(baseYaw + stepDegrees * index, 360f);

        /// <summary>Signed shortest rotation (-180..180] that does the same turn as <paramref name="stepDegrees"/>: never a full turn.</summary>
        public static float ShortestStep(float stepDegrees)
        {
            float d = Mathf.DeltaAngle(0f, stepDegrees);
            return d <= -180f ? 180f : d;
        }

        /// <summary>Smooth ease of t in [0, 1] (0 at 0, 1 at 1, monotone).</summary>
        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Camera position after turning <paramref name="offsetDegrees"/> around the vertical axis through the pivot: distance and pitch kept.</summary>
        public static Vector3 Position(Vector3 pivot, Vector3 basePosition, float offsetDegrees)
            => pivot + Quaternion.AngleAxis(offsetDegrees, Vector3.up) * (basePosition - pivot);

        /// <summary>Camera rotation after the same turn (pitch kept).</summary>
        public static Quaternion Rotation(Quaternion baseRotation, float offsetDegrees)
            => Quaternion.AngleAxis(offsetDegrees, Vector3.up) * baseRotation;

        /// <summary>Pivot: the camera ray cut at <paramref name="height"/>; falls back to <paramref name="fallbackDistance"/> ahead if it never gets there.</summary>
        public static Vector3 Pivot(Vector3 position, Vector3 forward, float height, float fallbackDistance)
        {
            if (forward.y < -1e-3f)
            {
                float t = (height - position.y) / forward.y;
                if (t > 0f) return position + forward * t;
            }
            return position + forward * fallbackDistance;
        }
    }
}
