using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Roulis: the slope is told by water. A thin sheet runs down the whole street the way it leans, in low round folds, carries the leaves off, and pours over the edge.
    /// Neither the camera nor the scenery is tilted here: nothing in this file can make anyone sick.
    /// </summary>
    public sealed partial class MagicView
    {
        const int Folds = 7, Brooks = 9;

        /// <param name="down">Down the slope. <paramref name="reach"/> = half of what leans, around <paramref name="middle"/>.</param>
        void DrawRoll(int id, Vector3 feet, Vector3 middle, Vector3 down, float strength, float reach, bool small, int owner, int marks)
        {
            var d = Planar(down); var t = Follow(Thing.Roll, id, feet, d, out bool fresh); if (t == null) return;
            if (fresh)
            {
                t.Owner = owner; t.Build.Marks = marks; t.Build.Lag = d; t.Build.Walked = 0f; t.Build.Next = 0; t.Radius = small ? reach : 1.1f;
                Splashes(feet, 0.70f, 0.75f, 0.6f); Drops(Up(feet, 0.2f), Vector3.zero, 12, 3.2f, feet.y); Sweep(feet, Vector3.zero, WaterLight * 1.3f, 2.8f, 0.3f); Kick(d, 0.3f);
            }
            var lag = Vector3.Slerp(t.Build.Lag, d, 1f - Mathf.Exp(-_dt * 5f)); t.Build.Lag = lag.sqrMagnitude > 0.02f ? lag : d; d = Planar(t.Build.Lag); var side = Side(d);
            t.Lean = Mathf.Lerp(t.Lean, strength, 1f - Mathf.Exp(-_dt * 14f)); float s = t.Lean, y = feet.y; t.Build.Walked += _dt * (1.2f + 3.6f * s); float run = t.Build.Walked;
            // the caster, planted: the water parts around their feet
            var at = Up(feet, Floor);
            if (!small)
            {
                _pool.Draw(Look.Shade, at, Along(d), new Vector3(2.0f, 1f, 2.6f), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.8f), new Vector4(3f, 1f, id % 31, 0.4f));
                _pool.Draw(Look.Light, at, Quaternion.identity, Flat(4.4f), 0, WaterLight * (0.35f + 0.55f * s), new Vector4(2.2f, 0f));
                for (int i = -1; i <= 1; i += 2)
                {
                    _strokes.Open(); for (int n = 0; n <= 12; n++) { float u = n / 12f; _strokes.To(Up(feet - d * (0.62f - 2.5f * u) + side * (i * (0.10f + 0.62f * Mathf.Sqrt(u))), Floor + 0.02f), 0.16f); }
                    _strokes.Lay(0f, _strokes.Length * Mathf.Lerp(0.3f, 1f, s), 1f, FoamLine + 0.9f * Mathf.Lerp(0.5f, 1f, s), 0.12f, 1.1f);
                }
            }
            if (s < 0.02f) return;
            float span = reach * 2f, half = Mathf.Min(1.9f, reach * 0.62f);
            for (int i = 0; i < (small ? 2 : Folds); i++)
            {   // the folds
                float odd = Chance(i * 3.7f + id), along = Mathf.Repeat(run + span * (i * 0.618f % 1f), span) - reach, across = (small ? 0f : reach * 0.78f * (2f * Mathf.Repeat(i * 0.381f + 0.13f * id, 1f) - 1f)), seen = Mathf.Clamp01((reach - Mathf.Abs(along)) / (0.22f * span)) * s;
                if (seen < 0.04f) continue;
                var p = middle + d * along + side * across; if (!Dry(ref p, y)) continue;
                float own = half * (0.95f + 0.5f * odd), bow = own * 0.34f;
                _pool.Draw(Look.Shade, Up(p - d * 0.5f, Floor), Along(d), new Vector3(own * 2.1f, 1f, 2.3f), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.75f * seen), new Vector4(3f, 1f, (i * 5 + id) % 31, 0.4f));
                _pool.Draw(Look.Light, Up(p, Floor), Along(d), new Vector3(own * 2.2f, 1f, 1.9f), 0, WaterLight * (0.30f * seen), new Vector4(2.2f, 0f));
                Fold(p, d, side, own, bow, y, 0.34f, 0.95f * seen, i + id); Fold(p - d * 0.42f, d, side, own * 0.74f, bow * 0.8f, y, 0.15f, 0.62f * seen, i + id + 5); if (!small) Fold(p - d * 0.85f, d, side, own * 0.45f, bow * 0.6f, y, 0.10f, 0.40f * seen, i + id + 9);
            }
            for (int i = 0; i < (small ? 3 : Brooks); i++)
            {   // threads of foam running straight down: one reads the slope in them
                float along = Mathf.Repeat(run * 1.5f + span * (i * 0.755f % 1f), span) - reach, across = reach * 0.92f * (2f * Mathf.Repeat(i * 0.549f + 0.2f, 1f) - 1f), seen = Mathf.Clamp01((reach - Mathf.Abs(along)) / (0.25f * span)) * s;
                var p = middle + d * along + side * across; if (seen < 0.05f || !Dry(ref p, y)) continue;
                var q = p - d * (1.5f + 1.3f * s); if (!Dry(ref q, y)) continue;
                _strokes.Open(); for (int n = 0; n <= 8; n++) { float u = n / 8f; _strokes.To(Up(Vector3.Lerp(q, p, u), Floor + 0.03f) + side * (0.09f * Mathf.Sin(u * 5f + i + run)), 0.10f); }
                _strokes.Lay(0f, _strokes.Length, 1f, FoamLine + 0.75f * seen, _strokes.Length * 0.7f, 0.12f);
                if (i % 2 == 0) _motes.Put(Mote.Leaf, Up(p, 0.07f), d + side * Mathf.Sin(run * 2f + i), 0.24f * Mathf.Clamp01(seen * 3f), 1f, LeafColor(i), i * 0.1f);
            }
            if (s > 0.93f && !t.Falling)
            {   // as steep as it gets
                t.Falling = true; Sweep(middle - d * (0.3f * reach), side, WaterLight * 1.5f, Mathf.Min(6f, reach * 1.2f), 0.45f, small ? 0f : reach); Kick(d, small ? 0.2f : 0.55f); if (!small) { Splashes(feet - d * 0.2f, 0.80f, 0.95f, 0.6f); Drops(Up(feet, 0.3f), d * 2.6f, 14, 3.4f, y); }
            }
            if (s < 0.5f) t.Falling = false;
            if (!small) Pour(t, middle, d, side, reach, y, s);
            DrawMarks(t.Build.Marks, AugTag.WATER, id, owner, small ? middle : feet, 0.35f, d, small ? reach * 0.6f : 0.95f, t.Age);
        }

        // One crest lying on the street: a bow that leads in its middle, thin at both ends. It stops where the street stops.
        void Fold(Vector3 p, Vector3 d, Vector3 side, float own, float bow, float y, float wide, float strength, int seed)
        {
            const int N = 18; int kept = 0; _strokes.Open();
            for (int n = 0; n <= N; n++)
            {
                float x = 2f * n / N - 1f; var q = p + side * (own * x) + d * (bow * (0.5f - x * x) + 0.09f * Mathf.Sin(x * 6f + seed + _time * 2.2f)); bool dry = Dry(ref q, y);
                if (dry) { _strokes.To(Up(q, Floor + 0.03f), wide * (1f - 0.55f * x * x)); kept++; }
                if (dry && n < N) continue;
                if (kept > 2) _strokes.Lay(0f, _strokes.Length, 1f, FoamLine + strength, _strokes.Length * 0.4f, _strokes.Length * 0.4f);
                kept = 0; _strokes.Open();
            }
        }

        // Where the street ends, the water falls into the night. One place is looked for each image.
        void Pour(Track t, Vector3 middle, Vector3 d, Vector3 side, float reach, float y, float s)
        {
            const int N = 14; ref var b = ref t.Build; if (b.Trace == null) return;
            int at = b.Next = (b.Next + 1) % N; var from = middle + side * (reach * (2f * (at + 0.5f) / N - 1f)); float last = -99f;
            for (float r = -reach; r <= reach + 2f; r += 0.4f) { var p = from + d * r; if (_world.Terrain != null && _world.Terrain.TryGetGroundHeight(p.x, p.z, out float h) && Mathf.Abs(h - y) < 0.6f) last = r; }
            var edge = from + d * (last + 0.2f); b.Trace[at] = new Vector4(edge.x, y, edge.z, last > -50f && last < reach + 1.8f ? 1f : 0f);
            for (t.Carry += _dt * 90f * s; t.Carry >= 1f; t.Carry--)
            {
                var e = b.Trace[(int)(_motes.Rand() * (N - 0.01f))]; if (e.w <= 0f) continue;
                var p = (Vector3)e + side * _motes.Rand(-0.6f, 0.6f);
                if (_motes.Rand() < 0.7f) _motes.Emit(Mote.WaterDrop, Up(p, 0.05f), d * _motes.Rand(1.8f, 3.4f) + Vector3.up * _motes.Rand(0f, 0.7f), _motes.Rand(0.14f, 0.28f), 0.8f, _motes.Rand() < 0.5f ? new Color(0.50f, 0.85f, 0.76f, 0.95f) : DropColor, 2.2f, 11f);
                else _motes.Emit(Mote.Billow, Up(p, 0.02f), d * 2.2f, _motes.Rand(0.35f, 0.6f), 0.5f, Spray, 0f, 6f, 0f, -1000f, 1.5f);
            }
        }

        // Is there street there, at this height? Then p lies on it.
        bool Dry(ref Vector3 p, float y)
        {
            if (_world.Terrain == null) { p.y = y; return true; }
            if (!_world.Terrain.TryGetGroundHeight(p.x, p.z, out float h) || Mathf.Abs(h - y) > 0.6f) return false;
            p.y = h; return true;
        }

        void RollGone(Track t) { Splashes(t.P, 0.6f, 0.4f, 0.5f); Drops(Up(t.P, 0.15f), t.D, 6, 2f, t.P.y); Add(Fx.Splash, t.P, t.D, 0.8f, 1.0f); }
    }
}
