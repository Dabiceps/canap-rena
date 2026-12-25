using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Glisse: a round roller that carries its caster on its back, its lip in front, low. Behind, a wake that bends with the turns. It stops dead: all of its water goes on, and the people with it.</summary>
    public sealed partial class MagicView
    {
        const float SurfHeight = 0.56f;

        void DrawSurf(int id, Vector3 at, Vector3 way, float half, float left, int riders, int owner, int marks)
        {
            var d = Planar(way); var t = Follow(Thing.Surf, id, at, d, out bool fresh); if (t == null) return;
            float k = half / 0.9f; var side = Side(d);
            if (fresh)
            {
                t.Owner = owner; t.Build.Marks = marks; ClearTrace(t); t.Extra = 0f; t.Build.Lag = d;
                for (int n = -1; n <= 1; n++) { var p = at + side * (n * half * 0.7f) - d * 0.2f; Splashes(p, 0.42f * k, 0.80f * k, 0.42f); Drops(Up(p, 0.25f), -d * 1.6f, 8, 3.8f, at.y); }
                Rubble(false, Up(at, 0.05f), -d * 0.5f, 5, 2.8f, 0.12f, at.y); Sweep(at, side, WaterLight * 1.3f, 2.2f * k, 0.24f, half); Kick(d, 0.35f);
            }
            var lag = Vector3.Slerp(t.Build.Lag, d, 1f - Mathf.Exp(-_dt * 16f)); t.Build.Lag = lag.sqrMagnitude > 0.01f ? lag : d; d = Planar(t.Build.Lag); side = Side(d);
            float turn = Mathf.Clamp(Vector3.Dot(Side(d), t.D) * 3f, -1f, 1f); t.Lean = Mathf.Lerp(t.Lean, turn, 1f - Mathf.Exp(-_dt * 10f)); // it digs in on the inside of a turn
            if (riders > t.Corners) { t.Corners = riders; } else if (fresh) t.Corners = riders;
            t.Radius = half; float step = (at - t.Drawn).magnitude; t.Drawn = at; float rise = Back((t.Age + 0.03f) / 0.18f), swell = 1f + 0.18f * Mathf.Min(2, riders);
            for (t.Extra += step; t.Extra > 0.62f * k && step < 3f; t.Extra -= 0.62f * k) Add(Fx.Wake, at - d * 0.55f, d, 0.85f, half);
            var lanes = new Vector4(1f, 1f, 1f, 1f); var front = at + d * (0.62f * k);
            var bank = Along(d) * Quaternion.Euler(0f, 0f, 9f * t.Lean);
            _pool.Draw(Look.Shade, Up(at, Floor), Along(d), new Vector3(half * 2.3f, 1f, 2.6f * k), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.8f), new Vector4(0f, 0f, 0f, 0.6f));
            _pool.Draw(Look.Light, Up(front, Floor), Along(side), new Vector3(3.0f * k, 1f, 3.0f * k + half), 0, WaterLight * 0.65f, new Vector4(1.5f * k, 0f));
            _pool.Draw(Look.Wave, Up(front, 0.02f), bank, Vector3.one, 5, new Vector4(half, SurfHeight * k * rise * swell, _time * 1.3f, 1f), lanes, new Vector4(1f, 0f, id % 37));
            Trace(t, at - d * 0.35f, 0.16f);
            for (int s = -1; s <= 1; s += 2) { LayTrace(t, FoamLine, 0.17f * k, 0.95f, s * half * 0.92f, 0.60f, 0.03f, 0.35f); LayTrace(t, FoamLine, 0.09f * k, 0.70f, s * half * 0.45f, 0.38f, 0.03f, 0.1f); }
            for (t.Carry += _dt * 62f; t.Carry >= 1f; t.Carry--)
            {   // foam off the lip, and a tail of spray on the outside of the turn
                float x = _motes.Rand(-1f, 1f); var lip = front + side * (x * half) + d * 0.12f + Vector3.up * (SurfHeight * k * rise * (0.95f - 0.3f * x * x));
                if (_motes.Rand() < 0.6f) _motes.Emit(Mote.WaterDrop, lip, d * _motes.Rand(7f, 11f) + side * (x * 1.6f) + Vector3.up * _motes.Rand(0.4f, 2f), _motes.Rand(0.09f, 0.18f), 0.42f, new Color(0.50f, 0.85f, 0.76f, 0.95f), 1.5f, 11f, 0f, at.y);
                else { float o = Mathf.Abs(t.Lean) > 0.15f ? -Mathf.Sign(t.Lean) : _motes.Rand() < 0.5f ? -1f : 1f; _motes.Emit(Mote.Billow, Up(at, 0.12f) + side * (o * half * 0.9f) - d * 0.3f, side * (o * _motes.Rand(1f, 3f)) + Vector3.up * _motes.Rand(0.5f, 1.4f), _motes.Rand(0.26f, 0.48f), 0.36f, Spray, 0f, 0f, 2f, -1000f, 1.6f); }
            }
            DrawMarks(t.Build.Marks, AugTag.WATER, id, owner, at, 0.35f, d, half, t.Age);
        }

        /// <summary>Someone is picked up by the lip.</summary>
        void SurfTakes(Vector3 feet, Vector3 way) { var d = Planar(way); Splashes(feet, 0.50f, 1.05f, 0.5f); Drops(Up(feet, 0.5f), d * 3f, 14, 3.8f, feet.y); Sweep(feet, Vector3.zero, WaterLight * 1.2f, 1.9f, 0.2f); Kick(d, 0.4f); }

        /// <summary>It stops: the wave leaves without its rider.</summary>
        void SurfStops(Vector3 at, Vector3 way, float half)
        {
            var d = Planar(way); var side = Side(d); float k = half / 0.9f; ref var e = ref Add(Fx.WaveEnd, at + d * (0.62f * k), d, 0.75f, half); e.Data = Vector4.one; e.Extra = 1f;
            for (int n = -2; n <= 2; n++)
            {   // a fan of water, high in the middle
                var o = (d + side * (0.42f * n)).normalized; var p = at + o * ((1.25f - 0.10f * Mathf.Abs(n)) * k);
                Splashes(p, (0.62f - 0.06f * Mathf.Abs(n)) * k, (1.45f - 0.28f * Mathf.Abs(n)) * k, 0.72f); Drops(Up(p, 0.4f), o * 4.6f, 11, 4.2f, at.y); Blow(Up(p, 0.2f), o * 5f + Vector3.up * 0.6f, 2, 0.70f * k, Spray, 0.55f);
            }
            Streaks(Up(at, 0.4f) + d * 0.6f, d * 1.5f, 10, 2.0f * k, 0.15f, new Color(0.70f, 0.98f, 0.90f, 0.95f), 0.25f); Sweep(at + d, side, WaterLight * 2.0f, 3.0f * k, 0.32f, half); Rubble(false, Up(at, 0.1f), d * 0.9f, 6, 3.4f, 0.13f, at.y); Kick(d, 0.75f * Mathf.Min(1f, k));
        }

        void SurfGone(Track t) { if (!t.Touched) SurfStops(t.P, t.D, t.Radius); }

        // One patch of its wake: wet stones and a lace of foam that opens, then dries.
        void PlayWake(ref Effect e)
        {
            float k = e.T / e.Life, wide = e.Size * (2.0f + 0.7f * (1f - Mathf.Exp(-e.T * 5f))); var look = Along(e.D); var size = new Vector3(wide, 1f, e.Size * 2.1f);
            _pool.Draw(Look.Shade, Up(e.P, Floor), look, size, 0, new Vector4(WetShade.x + 0.18f, WetShade.y + 0.15f, WetShade.z + 0.15f, 0.62f * (1f - k)), new Vector4(3f, 1f, e.Seed % 31, 0.6f));
            _pool.Draw(Look.Ground, Up(e.P, Floor + 0.004f), look, size, 1, new Vector4(2f, _time, 1f, 0.80f * (1f - k)), new Vector4(wide * 0.46f, e.Seed * 0.7f, e.Seed % 31, 0.25f + 0.7f * k));
        }
    }
}
