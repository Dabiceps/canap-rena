using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Miroir: a slab of the same ice as the block, standing across the way. It whitens for an instant when it sends a shot back, and cracks a little more each time.</summary>
    public sealed partial class MagicView
    {
        void DrawMirror(int id, Vector3 foot, Vector3 normal, float width, float left, int shotsLeft, int shots)
        {
            var d = Planar(normal); var t = Follow(Thing.Mirror, id, foot, d, out bool fresh);
            if (t == null) return;
            if (fresh) { t.Extra = shotsLeft; t.Carry = 0f; Add(Fx.Frost, foot, d, 0.9f, 0.7f); Chips(Up(foot, 0.3f), Vector3.zero, 10, 0.13f); }
            if (shotsLeft < t.Extra) { t.Extra = shotsLeft; t.Carry = 1f; Chips(Up(foot, 0.95f), Vector3.zero, 9, 0.13f); }
            t.Radius = width;
            float up = Smooth(-0.02f, 0.10f, t.Age), settle = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01((t.Age - 0.06f) / 0.12f) * Mathf.PI), used = 1f - Mathf.Clamp01(shotsLeft / (float)Mathf.Max(1, shots));
            float crack = Mathf.Max(0.85f * used, 1f - Smooth(0.03f, 0.45f, left)), flash = t.Carry * (FeelOptions.ReducedFlashes ? 0.18f : 0.45f);
            var turn = Quaternion.LookRotation(d, Vector3.up); float s = width / MagicMeshes.MirrorWidth;
            _pool.Draw(Look.Shade, Up(foot, Floor), turn, new Vector3(width + 0.3f, 1f, 0.7f), 0, new Vector4(0.50f, 0.68f, 0.82f, 0.7f * up), new Vector4(0f, 0f, 0f, 0.6f));
            _pool.Draw(Look.Mirror, Up(foot, 0.01f), turn, new Vector3(s, up * settle, 1f), 5, new Vector4(1f, crack, 0.03f + flash, 0f));
            for (int i = 0; i < 6; i++)
            {   // small crystals where it stands, on both sides
                float x = (i / 5f - 0.5f) * (width - 0.3f) + 0.10f * Mathf.Sin(i * 2.7f + id), k = i % 2 == 0 ? 1f : -1f, grow = (0.20f + 0.10f * Mathf.Abs(Mathf.Sin(i * 1.9f + id))) * up; var at = Up(foot, -0.03f) + Side(d) * x + d * (0.17f * k);
                Point(at, at + (Vector3.up + d * (0.5f * k)) * grow, 0.13f + 0.10f * grow, i, 0.9f, 0.3f, 6);
            }
            t.Carry = Mathf.Max(0f, t.Carry - _dt / 0.16f);
        }

        void DrawMirrors()
        {
            var all = _world.Mirrors;
            for (int i = 0; i < all.Count; i++) DrawMirror(all[i].Id, all[i].Position, all[i].Normal, all[i].HalfWidth * 2f, all[i].Remaining, all[i].ShotsLeft, GameplayWorld.MirrorShots);
        }

        void MirrorGone(Track t)
        {
            ref var b = ref Add(Fx.MirrorBreak, t.P, t.D, 0.85f, t.Radius);
            Play(ref b); // at once: no image without ice
            Chips(Up(t.P, 0.9f), Vector3.zero, 10, 0.12f);
        }

        void PlayMirrorBreak(ref Effect e) => Pieces(ref e, Quaternion.LookRotation(e.D, Vector3.up), Look.Shard0, MagicMeshes.MirrorPieceAt, 0.6f, true);
    }
}
