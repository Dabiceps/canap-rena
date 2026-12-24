using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Traînée de poudre: a thin dark heap along the way, then a flame that runs on it and leaves low fire behind; a closed loop goes up inside.</summary>
    public sealed partial class MagicView
    {
        /// <summary><paramref name="fire"/> = metres burnt, negative while it is not lit; <paramref name="fromEnd"/> = the fire goes from the last point back to the first.</summary>
        void DrawPowder(int id, List<Vector3> points, float fire, bool fromEnd)
        {
            if (points == null || points.Count == 0) return;
            var t = Follow(Thing.Powder, id, points[0], Vector3.forward, out _);
            _strokes.Open();
            int n = points.Count, skip = 1 + n / 220;
            for (int i = 0; i < n; i++) if (i % skip == 0 || i == n - 1) _strokes.To(Up(points[i], 0.03f), 0.18f + 0.07f * Chance(id + i * 1.7f));
            float all = _strokes.Length;
            if (fire < 0f) { _strokes.Lay(0f, all, 1f, 3f, 0.15f, 0.25f); return; }
            float a = fromEnd ? 0f : fire, b = fromEnd ? all - fire : all;
            if (b - a > 0.03f) _strokes.Lay(a, b, 1f, 3f, 0.1f, 0.1f);
            if (t != null)
                for (; t.Carry <= Mathf.Min(fire, all); t.Carry += 1.3f) // low flames stay a moment where it went by
                    Add(Fx.FireHit, AlongPath(points, fromEnd ? all - t.Carry : t.Carry), Vector3.zero, FireLife, 0.44f);
            if (fire >= all) return;
            var head = AlongPath(points, fromEnd ? all - fire : fire); var foot = Up(head, Floor); float seed = id * 7f;
            FireGlow(head, 1.4f, 1f);
            _pool.Lamp(Up(head, 0.5f), FireLamp, 6f, 3f);
            _pool.Draw(Look.FireWall, foot, Quaternion.identity, Vector3.one, 3, new Vector4(2f, _time, 0.10f, 1f), new Vector4(0.24f, 0.16f, 0.85f, 6f), new Vector4(seed, 1f, 0f));
            _pool.Draw(Look.FireWall, foot, Quaternion.identity, Vector3.one, 7, new Vector4(2f, _time, 0.10f, 1f), new Vector4(0.26f, -0.10f, 0.7f, 8f), new Vector4(seed + 20f, -1f, 0.6f));
            if (_motes.Rand() < _dt * 40f) _motes.Emit(Mote.FireDrop, Up(head, 0.25f), _motes.Around(1f) * 1.5f + Vector3.up * 1.5f, 0.11f, 0.26f, Ember, 2f, -1f, 2f);
        }

        static Vector3 AlongPath(List<Vector3> points, float s)
        {
            for (int i = 1; i < points.Count; i++)
            {
                float l = (points[i] - points[i - 1]).magnitude;
                if (s <= l) return Vector3.Lerp(points[i - 1], points[i], l > 1e-4f ? Mathf.Max(0f, s) / l : 0f);
                s -= l;
            }
            return points[points.Count - 1];
        }

        /// <summary>What is inside the loop goes up: one blast in the middle, as wide as the loop allows, and flames up to its corners. Nothing outside.</summary>
        void PowderLoop(List<Vector3> loop, int from, int to)
        {
            from = Mathf.Max(0, from); to = Mathf.Min(loop.Count - 1, to);
            if (to - from < 2) return;
            Vector3 middle = Vector3.zero, min = loop[from], max = loop[from];
            for (int i = from; i <= to; i++) { middle += loop[i] / (to - from + 1); min = Vector3.Min(min, loop[i]); max = Vector3.Max(max, loop[i]); }
            float r = 0f;
            if (Within(loop, from, to, middle)) { r = 3.5f; for (int i = from; i <= to; i++) r = Mathf.Min(r, Planar2(loop[i] - middle).magnitude); }
            if (r > 0.45f) Add(Fx.FireBlast, middle, Vector3.zero, BlastLife, r);
            else r = 0f;
            float step = Mathf.Max(1.1f, Mathf.Sqrt((max.x - min.x) * (max.z - min.z) / 9f)); int n = 0;
            for (float x = min.x + step * 0.4f; x < max.x; x += step)
                for (float z = min.z + step * 0.4f; z < max.z && n < 7; z += step)
                {
                    var p = new Vector3(x, middle.y, z);
                    if (Planar2(p - middle).magnitude < r + 0.3f || !Within(loop, from, to, p)) continue;
                    Add(Fx.FireHit, p, Vector3.zero, FireLife, 0.62f); n++;
                }
        }

        static bool Within(List<Vector3> loop, int from, int to, Vector3 p)
        {
            bool inside = false;
            for (int i = from, j = to; i <= to; j = i++)
                if (loop[i].z > p.z != loop[j].z > p.z && p.x < (loop[j].x - loop[i].x) * (p.z - loop[i].z) / (loop[j].z - loop[i].z) + loop[i].x) inside = !inside;
            return inside;
        }
    }
}
