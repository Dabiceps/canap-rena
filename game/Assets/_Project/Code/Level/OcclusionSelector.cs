using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Level
{
    /// <summary>
    /// Pure selection of the blocks that hide a player from the camera: the boxes crossed by the segment
    /// camera to player torso. Blocks whose top is not above the player's feet (floors) and blocks that contain the
    /// target are skipped. No allocation: the caller reuses the result list.
    /// </summary>
    public static class OcclusionSelector
    {
        public const float TorsoHeight = 0.8f;
        const float FeetMargin = 0.05f;
        const float Shrink = 0.05f;

        /// <summary>Adds to <paramref name="result"/> (cleared first) the indices of the occluding blocks, without duplicates.</summary>
        public static void Select(Vector3 camera, IReadOnlyList<Vector3> players, IReadOnlyList<Bounds> blocks, List<int> result)
        {
            result.Clear();
            if (players == null || blocks == null) return;
            for (int p = 0; p < players.Count; p++)
            {
                var feet = players[p];
                var target = feet + new Vector3(0f, TorsoHeight, 0f);
                var dir = target - camera;
                float len = dir.magnitude;
                if (len < 1e-4f) continue;
                var ray = new Ray(camera, dir / len);
                for (int b = 0; b < blocks.Count; b++)
                {
                    var box = blocks[b];
                    if (box.max.y <= feet.y + FeetMargin) continue;      // lower than the player
                    box.Expand(-Shrink * 2f);                            // tolerate grazing contact
                    if (box.Contains(target)) continue;                  // the player stands in it
                    if (!box.IntersectRay(ray, out float dist) || dist >= len) continue;
                    if (!result.Contains(b)) result.Add(b);
                }
            }
        }
    }
}
