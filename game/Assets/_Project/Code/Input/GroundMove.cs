using UnityEngine;

namespace CanapRena.Input
{
    /// <summary>Pure input maths (testable): screen-relative stick to ground-plane direction.</summary>
    public static class GroundMove
    {
        /// <summary>Stick up = screen up (the ground component of the camera forward), stick right = screen right. Norm kept.</summary>
        public static Vector2 FromCamera(Vector2 stick, Vector3 cameraForward, Vector3 cameraUp)
        {
            if (stick.sqrMagnitude <= 0f) return stick;
            var forward = cameraForward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) forward = cameraUp;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-12f) return stick;
            forward.Normalize();
            var right = new Vector3(forward.z, 0f, -forward.x);
            var world = right * stick.x + forward * stick.y;
            return new Vector2(world.x, world.z);
        }
    }
}
