using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Circle-vs-grid movement against an <see cref="ITerrain"/>. Pure, stateless, no allocation.
    /// Rules: the move is cut into sub-steps of at most <see cref="MaxSubStep"/> (no tunnelling at dash speed);
    /// the centre may only enter ground at most stepHeight above the feet (ramps and low blocks are climbed, a mound
    /// edge is a wall); a blocked axis is dropped (slide); then the circle is pushed out of every solid cell along the
    /// normal of its nearest point (slide along walls). Corners shared with another solid cell are ignored (no
    /// snagging on the seams of a wall). Void never blocks: you walk off the edge and fall.
    /// </summary>
    internal static class TerrainCollision
    {
        public const float MaxSubStep = 0.2f;
        /// <summary>Tolerance on the step rule: lets a 45 degree ramp reach a mound whose edge touches the body circle.</summary>
        public const float StepSlack = 0.05f;
        const int MaxSubSteps = 64;
        const int MaxPushIterations = 4;
        const float Inset = 0.02f;

        /// <summary>
        /// Moves the circle (x, z) by (dx, dz) at feet height y; y rises to the ground it ends on (never falls here).
        /// </summary>
        public static void Move(ITerrain terrain, ref float x, ref float z, ref float y, float dx, float dz,
            float radius, float stepHeight, float bodyHeight)
        {
            // Standing over higher ground (spawn, teleport): feet up to it first, or the mound would push the player out.
            if (terrain.TryGetGroundHeight(x, z, out float under) && under > y) y = under;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            int n = Mathf.Clamp(Mathf.CeilToInt(length / MaxSubStep), 1, MaxSubSteps);
            float sx = dx / n, sz = dz / n;
            for (int i = 0; i < n; i++) SubStep(terrain, ref x, ref z, ref y, sx, sz, radius, stepHeight, bodyHeight);
        }

        static void SubStep(ITerrain terrain, ref float x, ref float z, ref float y, float sx, float sz,
            float radius, float step, float body)
        {
            float nx = x + sx, nz = z + sz;
            if (!CentreOk(terrain, nx, nz, y, step))
            {
                // Slide: keep the dominant axis first, then the other, else stay.
                bool xFirst = Mathf.Abs(sx) >= Mathf.Abs(sz);
                float ax = xFirst ? nx : x, az = xFirst ? z : nz;
                float bx = xFirst ? x : nx, bz = xFirst ? nz : z;
                if (CentreOk(terrain, ax, az, y, step)) { nx = ax; nz = az; }
                else if (CentreOk(terrain, bx, bz, y, step)) { nx = bx; nz = bz; }
                else { nx = x; nz = z; }
            }

            float px = nx, pz = nz;
            Resolve(terrain, ref px, ref pz, y, radius, step, body);
            if (!CentreOk(terrain, px, pz, y, step)) { px = x; pz = z; }
            x = px;
            z = pz;
            if (terrain.TryGetGroundHeight(x, z, out float g) && g > y) y = g;
        }

        /// <summary>The centre may stand there: void, or ground at most a step above the feet.</summary>
        static bool CentreOk(ITerrain terrain, float x, float z, float feetY, float step)
            => !terrain.TryGetGroundHeight(x, z, out float g) || g <= feetY + step + StepSlack;

        static void Resolve(ITerrain terrain, ref float px, ref float pz, float y, float r, float step, float body)
        {
            for (int iteration = 0; iteration < MaxPushIterations; iteration++)
            {
                bool moved = false;
                int minX = Mathf.FloorToInt(px - r), maxX = Mathf.FloorToInt(px + r);
                int minZ = Mathf.FloorToInt(pz - r), maxZ = Mathf.FloorToInt(pz + r);
                for (int cz = minZ; cz <= maxZ; cz++)
                {
                    for (int cx = minX; cx <= maxX; cx++)
                    {
                        float nearX = Mathf.Clamp(px, cx, cx + 1), nearZ = Mathf.Clamp(pz, cz, cz + 1);
                        float ddx = px - nearX, ddz = pz - nearZ;
                        float d2 = ddx * ddx + ddz * ddz;
                        if (d2 >= r * r - 1e-6f) continue;
                        if (!IsSolid(terrain, cx, cz, y, step, body)) continue;

                        // Corner of a cell whose neighbour is solid too: an internal seam, not a real corner.
                        int ox = px < cx ? -1 : (px > cx + 1 ? 1 : 0);
                        int oz = pz < cz ? -1 : (pz > cz + 1 ? 1 : 0);
                        if (ox != 0 && oz != 0
                            && (IsSolid(terrain, cx + ox, cz, y, step, body) || IsSolid(terrain, cx, cz + oz, y, step, body)))
                            continue;

                        if (d2 > 1e-8f)
                        {
                            float d = Mathf.Sqrt(d2);
                            float k = (r - d) / d;
                            px += ddx * k;
                            pz += ddz * k;
                        }
                        else
                        {
                            // Centre inside the cell: leave by the nearest face.
                            float toLeft = px - cx, toRight = cx + 1 - px, toBack = pz - cz, toFront = cz + 1 - pz;
                            float best = Mathf.Min(Mathf.Min(toLeft, toRight), Mathf.Min(toBack, toFront));
                            if (best == toLeft) px = cx - r;
                            else if (best == toRight) px = cx + 1 + r;
                            else if (best == toBack) pz = cz - r;
                            else pz = cz + 1 + r;
                        }
                        moved = true;
                    }
                }
                if (!moved) break;
            }
        }

        /// <summary>
        /// A cell the body cannot overlap at these feet: a block whose volume crosses [feet + step, feet + body], or
        /// ground whose lowest point is more than a step above the feet (side of a mound). Void is never solid.
        /// </summary>
        public static bool IsSolid(ITerrain terrain, int cx, int cz, float feetY, float step, float body)
        {
            if (terrain.IsBlocked(cx, cz, feetY + step, feetY + body, out _)) return true;
            float lowest = float.MaxValue;
            if (!Sample(terrain, cx + 0.5f, cz + Inset, ref lowest)) return false;
            if (!Sample(terrain, cx + 0.5f, cz + 1f - Inset, ref lowest)) return false;
            if (!Sample(terrain, cx + Inset, cz + 0.5f, ref lowest)) return false;
            if (!Sample(terrain, cx + 1f - Inset, cz + 0.5f, ref lowest)) return false;
            return lowest > feetY + step + StepSlack;
        }

        static bool Sample(ITerrain terrain, float x, float z, ref float lowest)
        {
            if (!terrain.TryGetGroundHeight(x, z, out float g)) return false;
            if (g < lowest) lowest = g;
            return true;
        }
    }
}
