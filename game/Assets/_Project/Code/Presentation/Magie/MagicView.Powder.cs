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
        void DrawPowders()
        {
            var all = _world.PowderTrails;
            for (int i = 0; i < all.Count; i++) DrawPowder(all[i].Id, all[i].Points, !all[i].Laying, all[i].Lit, all[i].BurntFrom, all[i].BurntTo, all[i].CutFrom, all[i].CutTo);
        }

        void BlowPowder(int id)
        {
            var all = _world.PowderTrails;
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id && all[i].Loop != null) PowderLoop(all[i].Loop, 0, all[i].Loop.Count - 1);
        }

        /// <summary>What has burnt lies between <paramref name="from"/> and <paramref name="to"/> (metres along the line): a flame at each end, until it meets the end of the line or a cut.</summary>
        void DrawPowder(int id, List<Vector3> points, bool caught, bool lit, float from, float to, float cutFrom, float cutTo)
        {
            if (points == null || points.Count == 0) return;
            var t = Follow(Thing.Powder, id, points[0], Vector3.forward, out bool fresh);
            if (t == null) return;
            if (fresh) { t.Carry = -1f; t.Radius = 0f; }
            _strokes.Open();
            int n = points.Count, skip = 1 + n / 220;
            for (int i = 0; i < n; i++) if (i % skip == 0 || i == n - 1) _strokes.To(Up(points[i], 0.03f), 0.18f + 0.07f * Chance(id + i * 1.7f));
            float all = _strokes.Length;
            if (!caught) { _strokes.Lay(0f, all, 1f, 3f, 0.15f, 0.25f); return; }
            if (!lit) t.Radius += _dt; // what a cut has left fades away
            float left = 1f - Smooth(0.15f, 0.45f, t.Radius); from = Mathf.Clamp(from, 0f, all); to = Mathf.Clamp(to, from, all);
            if (left > 0f && from > 0.03f) _strokes.Lay(0f, from, 1f, 2f + left, 0.1f, 0.1f);
            if (left > 0f && all - to > 0.03f) _strokes.Lay(to, all, 1f, 2f + left, 0.1f, 0.1f);
            if (t.Carry < 0f) { t.Carry = t.Extra = Mathf.Clamp(from, 0f, all); Embers(points, t.Carry); Catches(AlongPath(points, t.Carry)); } // where it caught
            while (t.Carry - 1.3f >= from) { t.Carry -= 1.3f; Embers(points, t.Carry); }
            while (t.Extra + 1.3f <= to) { t.Extra += 1.3f; Embers(points, t.Extra); }
            if (!lit) return;
            if (from > Mathf.Max(0f, cutFrom) + 0.02f) PowderFlame(AlongPath(points, from), id * 7f);
            if (to < Mathf.Min(all, cutTo) - 0.02f) PowderFlame(AlongPath(points, to), id * 7f + 3f);
        }

        void Embers(List<Vector3> points, float at) => Add(Fx.FireHit, AlongPath(points, at), Vector3.zero, FireLife, 0.44f); // low flames stay a moment where it went by

        // One spark is enough: it spits, then it runs.
        void Catches(Vector3 p)
        {
            Streaks(Up(p, 0.2f), Vector3.up * 0.4f, 10, 0.9f, 0.13f, new Color(1f, 0.62f, 0.20f, 1f), 0.9f); Sweep(p, Vector3.zero, FireLight * 1.3f, 2.3f, 0.22f); Kick(Vector3.zero, 0.2f);
            for (int i = 0; i < 12; i++) _motes.Emit(Mote.FireDrop, Up(p, 0.15f), _motes.Around(1.6f) * 2.6f, _motes.Rand(0.10f, 0.17f), _motes.Rand(0.25f, 0.5f), Ember, 2.2f, 6f, 1f, p.y);
        }

        void PowderFlame(Vector3 head, float seed)
        {
            var foot = Up(head, Floor);
            FireGlow(head, 1.4f, 1f);
            _pool.Lamp(Up(head, 0.5f), FireLamp, 6f, 3f);
            _pool.Draw(Look.FireWall, foot, Quaternion.identity, Vector3.one, 3, new Vector4(2f, _time, 0.10f, 1f), new Vector4(0.24f, 0.16f, 0.85f, 6f), new Vector4(seed, 1f, 0f));
            _pool.Draw(Look.FireWall, foot, Quaternion.identity, Vector3.one, 7, new Vector4(2f, _time, 0.10f, 1f), new Vector4(0.26f, -0.10f, 0.7f, 8f), new Vector4(seed + 20f, -1f, 0.6f));
            for (float n = _dt * 95f; n > 0f; n--) if (_motes.Rand() < n) _motes.Emit(Mote.FireDrop, Up(head, 0.15f), _motes.Around(1f) * 2.2f + Vector3.up * _motes.Rand(1.5f, 4.2f), _motes.Rand(0.08f, 0.15f), _motes.Rand(0.25f, 0.5f), Ember, 2.6f, 9f, 0.5f, head.y); // a fountain of sparks
            if (_motes.Rand() < _dt * 26f) _motes.Emit(Mote.Billow, Up(head, 0.35f) + _motes.Around(0.2f) * 0.2f, Vector3.up * _motes.Rand(0.8f, 1.5f), _motes.Rand(0.28f, 0.45f), 0.6f, Soot, 0f, 0f, 1f, -1000f, 1.8f);
            if (_motes.Rand() < _dt * 12f) Throw(Look.Pebble, Up(head, 0.05f), _motes.Around(0f) * 1.6f + Vector3.up * _motes.Rand(1.5f, 3f), _motes.Rand(0.07f, 0.12f), head.y, 0.7f);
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
            float w = Mathf.Max(0.7f, r); // the matter around the fire: the fire itself is the one of the ball
            Crack(middle, w * 1.25f, 2.2f, FireLight * 1.6f, 0.7f); Rubble(false, Up(middle, 0.05f), Vector3.zero, 15, 5.4f, 0.20f, middle.y); Roll(middle, w * 0.85f, 14, 4.2f, 0.95f, Soot, 1.0f); Roll(middle, w * 0.6f, 9, 6.0f, 0.90f, Billow(), 0.65f);
            Streaks(Up(middle, 0.4f), Vector3.zero, 14, w * 1.5f, 0.19f, new Color(1f, 0.70f, 0.28f, 1f), 0.6f); Sweep(middle, Vector3.zero, FireLight * 2.2f, w + 3.2f, 0.34f); Kick(Vector3.zero, 0.85f);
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
