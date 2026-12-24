using UnityEngine;

namespace CanapRena.Core
{
    /// <summary>
    /// A ring lying around somebody's feet, on the real ground: it follows a slope or a low step, and goes along a wall instead of into it, so it always stays whole.
    /// The relief of the drawing (stones, moss) is the business of the shader "GroundRing".
    /// </summary>
    public static class GroundRing
    {
        /// <summary>Higher than this over the feet is a wall; lower than this under them is a drop, over which the ring goes on flat.</summary>
        public const float Step = 0.6f;
        const float Least = 0.45f; // just outside the body (0.4 m)

        /// <summary>How far a ring of this outer radius can go in a direction (x, z of length 1): the radius, or the foot of the wall.</summary>
        public static float Reach(ITerrain terrain, Vector3 feet, float x, float z, float outer)
        {
            if (terrain == null) return outer;
            float free = Least;
            for (int i = 1; i <= 4; i++)
            {
                float r = Mathf.Lerp(Least, outer, i * 0.25f);
                if (!Wall(terrain, feet, x * r, z * r)) { free = r; continue; }
                float to = r;
                for (int k = 0; k < 5; k++) { float half = (free + to) * 0.5f; if (Wall(terrain, feet, x * half, z * half)) to = half; else free = half; }
                return free;
            }
            return outer;
        }

        /// <summary>Height of the ground there, seen from the feet: 0 over a drop.</summary>
        public static float Height(ITerrain terrain, Vector3 feet, float x, float z)
            => terrain != null && terrain.TryGetGroundHeight(feet.x + x, feet.z + z, out float y) && Mathf.Abs(y - feet.y) <= Step ? y - feet.y : 0f;

        static bool Wall(ITerrain terrain, Vector3 feet, float x, float z) => terrain.TryGetGroundHeight(feet.x + x, feet.z + z, out float y) && y > feet.y + Step;
    }
}
