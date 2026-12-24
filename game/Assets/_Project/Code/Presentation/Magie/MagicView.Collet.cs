using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Collet: a flake of thick ice lying on the street, six arms with their barbs. It opens arm by arm, lies still, and shuts like a jaw on whoever steps on it.</summary>
    public sealed partial class MagicView
    {
        int _snares, _snaresNow;

        /// <param name="ready">0-1: how far it has opened. At 1 it bites.</param>
        void DrawSnare(int id, Vector3 at, float radius, float ready, float left, int owner, int marks)
        {
            var t = Follow(Thing.Snare, id, at, Vector3.forward, out bool fresh); if (t == null) return;
            float k = radius / 0.7f; _snaresNow++;
            if (fresh) { t.Owner = owner; t.Build.Marks = marks; t.Carry = 0f; Chips(Up(at, 0.25f), Vector3.zero, Few(8), 0.13f); Roll(at, 0.15f, 5, 2.2f * k, 0.45f * k, Rimy, 0.5f); Crack(at, 0.55f * k, 0.9f); }
            t.Radius = radius;
            if (ready >= 1f && !t.Falling)
            {   // it is set: one clear glint, once
                t.Falling = true; t.Carry = 1f; Sweep(at, Vector3.zero, IceLight * 1.1f, 1.7f * k, 0.22f); Chips(Up(at, 0.1f), Vector3.zero, 4, 0.10f);
            }
            t.Carry = Mathf.Max(0f, t.Carry - _dt * 5f);
            float set = t.Falling ? 1f : 0f, last = 1f - Smooth(0.05f, 0.7f, left), wake = 0.75f + 0.25f * Mathf.Sin(_time * 2.6f + id);
            _pool.Draw(Look.Shade, Up(at, Floor), Quaternion.identity, Flat(radius * 2.5f), 0, new Vector4(0.34f, 0.46f, 0.64f, 0.75f * Smooth(0f, 0.6f, ready)), new Vector4(0f, 0f, 0f, 0.45f));
            _pool.Draw(Look.Ground, Up(at, Floor + 0.002f), Quaternion.Euler(0f, id * 31f, 0f), Flat(radius * 2.4f), 1, new Vector4(0f, _time, 0.35f + 0.75f * ready, 0.80f), new Vector4(radius, 0f, id % 53, 0f));
            if (set > 0f && _snares < 9) _pool.Draw(Look.Light, Up(at, Floor), Quaternion.identity, Flat(radius * 4f), 0, IceLight * (0.42f * wake * (1f - last)), new Vector4(radius * 2f, 0f));
            bool barbs = k > 0.75f && _snares < 7;
            for (int i = 0; i < 6; i++)
            {
                float open = Back((ready * 0.6f - 0.055f * i) / 0.24f), a = (id * 23 % 60 + i * 60f) * Mathf.Deg2Rad; if (open <= 0.02f) continue;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = Side(d); float l = radius * (0.98f + 0.05f * (i % 2)) * open;
                var foot = Up(at, 0.05f); var tip = foot + d * l + Vector3.up * (0.05f + 0.10f * set + 0.05f * t.Carry) * k;
                Tusk(foot + d * (0.05f * k), tip, 0.24f * k, i, 0.85f * t.Carry, 0.75f * last);
                if (!barbs) continue;
                float b = Back((ready * 0.6f - 0.20f - 0.055f * i) / 0.16f); if (b <= 0.02f) continue;
                var root = Vector3.Lerp(foot, tip, 0.48f);
                for (int s = -1; s <= 1; s += 2) Tusk(root, root + (d * 0.62f + side * (0.80f * s) + Vector3.up * 0.10f) * (radius * 0.40f * b), 0.15f * k, i + 3 + s, 0.85f * t.Carry, 0.75f * last);
            }
            Tusk(Up(at, 0.02f), Up(at, (0.10f + 0.10f * ready) * k), 0.30f * k, id, 0.9f * t.Carry);
            if (_motes.Rand() < _dt * 3f) _motes.Emit(Mote.Dust, Up(at, 0.12f) + _motes.Around(0f) * (0.4f * radius), _motes.Around(0.2f) * 0.3f, 0.6f * k, 1.1f, Mist, 0f, 0f, 0f, -1000f, 1.6f);
            DrawMarks(t.Build.Marks, AugTag.FROST, id, owner, at, 0.22f * k, Vector3.forward, radius, t.Age);
        }

        void SnareGone(Track t)
        {
            if (t.Touched) return;
            float k = t.Radius / 0.7f; // nobody came: it gives way where it lies
            Rubble(true, Up(t.P, 0.05f), Vector3.zero, Mathf.CeilToInt(7f * k), 1.8f, 0.12f * k, t.P.y); Chips(Up(t.P, 0.1f), Vector3.zero, 6, 0.11f); Add(Fx.Frost, t.P, Vector3.zero, 0.9f, t.Radius);
        }

        /// <summary>Someone stepped on it.</summary>
        void SnareShuts(int id, Vector3 at, float radius)
        {
            var t = Find(Thing.Snare, id); if (t != null) { t.Touched = true; at = t.P; radius = t.Radius; }
            float k = radius / 0.7f; ref var e = ref Add(Fx.SnareShut, at, Vector3.zero, 0.95f, radius); e.Subject = id;
            Crack(at, 1.5f * k, 1.9f, IceLight * 1.6f, 0.35f); Add(Fx.Frost, at, Vector3.zero, 1.9f, 1.25f * k);
            Rubble(true, Up(at, 0.2f), Vector3.zero, 11, 4.4f * Mathf.Sqrt(k), 0.16f * k, at.y); Rubble(false, Up(at, 0.05f), Vector3.zero, 5, 3.4f, 0.13f * k, at.y);
            Roll(at, 0.5f * k, 10, 4.4f * k, 0.75f * k, Rimy, 0.6f); Streaks(Up(at, 0.35f), Vector3.up * 0.4f, 11, 1.5f * k, 0.15f, new Color(0.55f, 0.86f, 1f, 0.95f), 0.7f);
            Sweep(at, Vector3.zero, IceLight * 2.0f, 3.2f * k, 0.28f); Kick(Vector3.zero, 0.65f * Mathf.Min(1f, k));
        }

        // The six arms swing up on their outer end and close over the legs: low on the side of the eye, so that one sees who is caught.
        void PlaySnareShut(ref Effect e)
        {
            float shut = Back((e.T + 0.02f) / 0.10f), gone = Smooth(0.66f, 1f, e.T / e.Life), white = 0.95f * (1f - Smooth(0.03f, 0.14f, e.T)) * (CanapRena.Core.FeelOptions.ReducedFlashes ? 0.3f : 1f), k = e.Size / 0.7f;
            var toEye = Planar(_eye - e.P);
            for (int i = 0; i < 6; i++)
            {
                float a = (e.Subject * 23 % 60 + i * 60f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = Side(d);
                float near = Mathf.Clamp01(Vector3.Dot(d, toEye)), l = Mathf.Lerp(1.05f, 0.55f, near) * k, w = Mathf.Lerp(8f, 108f, shut) * Mathf.Deg2Rad;
                var foot = Up(e.P, -0.04f - 0.5f * gone * l) + d * (0.95f * e.Size); var tip = foot + (d * Mathf.Cos(w) + Vector3.up * Mathf.Sin(w)) * l;
                Tusk(foot, tip, 0.34f * k, i, white, 0.7f * gone);
                var root = Vector3.Lerp(foot, tip, 0.35f); for (int s = -1; s <= 1; s += 2) Tusk(root, root + (side * (0.75f * s) + Vector3.up * 0.55f - d * 0.15f) * (0.42f * l), 0.17f * k, i + 3 + s, white, 0.7f * gone);
            }
            if (e.T < 0.62f * e.Life && e.T + _dt >= 0.62f * e.Life) Rubble(true, Up(e.P, 0.4f), Vector3.zero, 7, 2.2f, 0.11f * k, e.P.y);
        }
    }
}
