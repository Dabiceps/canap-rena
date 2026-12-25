using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Gros caillou: a flat lump of the street that sits there and does nothing, until someone hits it. Then it scrapes along, spinning, and leaves two furrows.</summary>
    public sealed partial class MagicView
    {
        /// <param name="speed">m/s; 0 = it waits.</param>
        void DrawSlider(int id, Vector3 at, Vector3 way, float radius, float speed, float left, int owner, int marks)
        {
            var d = Planar(way); var t = Follow(Thing.Slider, id, at, d, out bool fresh); if (t == null) return;
            float k = radius / 0.6f;
            if (fresh)
            {
                t.Owner = owner; t.Build.Marks = marks; ClearTrace(t); t.Lean = id * 40f;
                Crack(at, 1.05f * k, 1.6f); Rubble(false, Up(at, 0.05f), Vector3.zero, 9, 3.6f, 0.17f * k, at.y); Roll(at, 0.4f * k, 9, 3f, 0.70f * k, Billow(), 0.6f); Grit(Up(at, 0.1f), Vector3.up * 1.5f, 6, 2.6f, at.y); Kick(Vector3.zero, 0.35f * Mathf.Min(1f, k));
            }
            t.Radius = radius; float step = (at - t.Drawn).magnitude; t.Drawn = at; if (step < 3f) t.Lean += step / Mathf.Max(0.2f, radius) * 24f * t.Side;
            t.Arm = Mathf.Max(0f, t.Arm - _dt * 3.6f);
            float up = Back((t.Age + 0.02f) / 0.20f), fast = Mathf.Clamp01(speed / 16f), shake = 7f * t.Arm * t.Arm * Mathf.Sin(t.Arm * 26f), last = left < 0.7f && speed <= 0.1f ? Mathf.Abs(Mathf.Sin(_time * 42f)) * 0.018f : 0f;
            var foot = Up(at, -0.05f - 0.5f * k * (1f - up) + last); var lean = Quaternion.AngleAxis(shake - 5f * fast, Side(d)); var turn = lean * Quaternion.Euler(0f, t.Lean, 0f);
            // one big stone, wider than high, with a second one grown into its flank: the turn is seen, the shape stays simple
            float r = radius * 2.15f, h = 0.74f * k;
            float much = Taken(t, t.From);
            _pool.Draw(Look.Shade, Up(at, Floor), Quaternion.identity, Flat(radius * 3.1f), 0, new Vector4(0.33f, 0.28f, 0.38f, 0.85f * Mathf.Clamp01(up)), new Vector4(0f, 0f, 0f, 0.55f));
            Made(t.Of, much);
            if (t.Of == Stuff.Volt && much > 0.05f) SplitStone(t, at, d, radius, turn, much, id);
            else
            {
            _pool.Draw(Look.Pebble, foot, turn, new Vector3(r, h, r * 0.90f), 0, new Vector4(id * 3 % 23, 1f, 0f, 0f));
            _pool.Draw(Look.Pebble, foot + turn * new Vector3(r * 0.22f, 0f, r * 0.19f), turn * Quaternion.Euler(12f, 130f, -8f), new Vector3(r * 0.66f, h * 0.72f, r * 0.60f), 0, new Vector4((id * 3 + 7) % 23, 1f, 0f, 0f));
            }
            Plain(); if (much > 0f) DressSlider(t, at, d, radius, fast, much);
            Trace(t, at, 0.28f);
            if (speed > 0.5f)
            {
                var side = Side(d);
                for (t.Carry += _dt * (22f + 30f * fast); t.Carry >= 1f; t.Carry--)
                {   // dust and grit thrown from under it, on both sides
                    float s = _motes.Rand() < 0.5f ? -1f : 1f; var from = Up(at, 0.08f) - d * (radius * 0.7f) + side * (s * radius * _motes.Rand(0.4f, 1f));
                    _motes.Emit(Mote.Billow, from, side * (s * _motes.Rand(0.8f, 2.4f)) - d * _motes.Rand(0f, 1.2f) + Vector3.up * _motes.Rand(0.2f, 0.8f), _motes.Rand(0.34f, 0.66f) * k, _motes.Rand(0.35f, 0.6f), Billow(0.62f), 0f, 0f, 3f, -1000f, 1.7f);
                    if (_motes.Rand() < 0.55f) _motes.Emit(Mote.Grit, from, side * (s * _motes.Rand(1.5f, 4f)) + Vector3.up * _motes.Rand(1.2f, 3.4f), _motes.Rand(0.08f, 0.18f), 0.5f, Dust(1f, 0.7f), 0f, 13f, 0f, at.y + 0.05f);
                }
            }
            LayTrace(t, Powder, 0.17f * k, 0.80f, radius * 0.52f, 1.1f, 0f); LayTrace(t, Powder, 0.13f * k, 0.65f, -radius * 0.46f, 1.0f, 0f);
            if (fast > 0.8f) { LayTrace(t, WindLine, 0.10f, 0.7f, radius * 0.95f, 0.26f, 0.40f); LayTrace(t, WindLine, 0.10f, 0.7f, -radius * 0.95f, 0.22f, 0.30f); }
            DrawMarks(t.Build.Marks, AugTag.STONE, id, owner, at, 0.35f * k, d, radius, t.Age);
        }

        /// <summary>A blow sends it off.</summary>
        void SliderStruck(int id, Vector3 at, Vector3 way, bool hard)
        {
            var d = Planar(way); var t = Find(Thing.Slider, id); float r = 0.6f; if (t != null) { t.Arm = 1f; t.Side = -t.Side; r = t.Radius; at = t.P; ClearTrace(t); }
            var from = Up(at, 0.25f) - d * r; float f = hard ? 1.35f : 1f;
            Streaks(from, d * 0.7f, 9, 1.1f * f, 0.15f, Dust(0.95f, 1.8f), 0.4f); Rubble(false, from, d * 0.5f, 6, 3.2f * f, 0.14f, at.y); Roll(at, r * 0.8f, 8, 3f * f, 0.60f, Billow(), 0.5f); Kick(d, hard ? 0.55f : 0.32f);
        }

        /// <summary>It runs into someone, or into something.</summary>
        void SliderHits(Vector3 at, Vector3 way, float radius)
        {
            var d = Planar(way); float k = radius / 0.6f; var mid = at + d * (radius * 0.6f);
            foreach (var t in _tracks) if (t.On && t.Kind == Thing.Slider && t.Of != Stuff.None && Planar2(t.P - at).sqrMagnitude < 0.25f) SliderBursts(t.Of, mid, d, k);
            Crack(mid, 1.55f * k, 2.0f); Rubble(false, Up(mid, 0.35f), d * 0.9f, 13, 4.6f, 0.21f * k, at.y); Grit(Up(mid, 0.35f), d * 2f, 14, 3.8f, at.y);
            Streaks(Up(mid, 0.45f), d * 0.9f, 13, 1.9f * k, 0.17f, Dust(0.95f, 1.9f), 0.3f); Roll(mid, 0.4f * k, 14, 5.2f, 0.90f * k, Billow(), 0.7f); Kick(d, 0.85f * Mathf.Min(1f, k));
        }

        void SliderGone(Track t)
        {
            float k = t.Radius / 0.6f; if (t.Of != Stuff.None) SliderBursts(t.Of, t.P, t.D, k);
            for (int i = 0; i < 4; i++) { float a = i * 1.571f + t.Lean * Mathf.Deg2Rad; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Throw(Look.Pebble, Up(t.P, 0.25f) + o * (0.3f * k), o * _motes.Rand(1f, 1.9f) + Vector3.up * _motes.Rand(1.2f, 2.4f), 0.55f * k, t.P.y, 1.2f); } // it falls apart in four
            Rubble(false, Up(t.P, 0.2f), Vector3.zero, 7, 2.6f, 0.16f * k, t.P.y); Roll(t.P, 0.4f * k, 9, 2.6f, 0.75f * k, Billow(), 0.65f); Crack(t.P, 0.9f * k, 1.2f);
        }
    }
}
