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

        /// <summary>Directions looked at around the feet.</summary>
        public const int Ways = 48;
        const float Slack = 0.05f; // from one direction to the next: no spike in the corner of a wall

        /// <summary>The outer edge of a ring in every direction, from +x toward +z. <paramref name="reach"/> has <see cref="Ways"/> places.</summary>
        public static void Fill(ITerrain terrain, Vector3 feet, float outer, float[] reach)
        {
            for (int i = 0; i < Ways; i++) { float a = Mathf.PI * 2f * i / Ways; reach[i] = Reach(terrain, feet, Mathf.Cos(a), Mathf.Sin(a), outer); }
            for (int i = 1; i < Ways * 2; i++) reach[i % Ways] = Mathf.Min(reach[i % Ways], reach[(i - 1) % Ways] + Slack);
            for (int i = Ways * 2 - 1; i > 0; i--) reach[(i - 1) % Ways] = Mathf.Min(reach[(i - 1) % Ways], reach[i % Ways] + Slack);
        }

        /// <summary>That edge at any angle (radians, positive).</summary>
        public static float At(float[] reach, float angle)
        {
            float at = angle / (Mathf.PI * 2f) * Ways; int i = (int)at;
            return Mathf.Lerp(reach[i % Ways], reach[(i + 1) % Ways], at - i);
        }

        /// <summary>How far a ring of this outer radius can go in a direction (x, z of length 1): the radius, or the foot of the wall.</summary>
        static float Reach(ITerrain terrain, Vector3 feet, float x, float z, float outer)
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
