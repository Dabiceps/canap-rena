using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Water: a low sheet that rolls over itself, with foam at its lip and wet paving behind it. Round, never pointed.</summary>
    public sealed partial class MagicView
    {
        const float WaveHeight = 0.78f, TrailLength = 4.2f;
        static readonly Color DropColor = new Color(0.10f, 0.46f, 0.40f, 0.95f);
        static readonly Vector4 WetShade = new Vector4(0.44f, 0.55f, 0.56f, 0.8f);

        void Drops(Vector3 p, Vector3 v, int n, float force, float floor)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.WaterDrop, p + _motes.Around(0.5f) * 0.2f, v * _motes.Rand(0.4f, 1.1f) + new Vector3(_motes.Rand(-1f, 1f), _motes.Rand(0.5f, 1.4f), _motes.Rand(-1f, 1f)) * force * 0.7f, _motes.Rand(0.09f, 0.19f), _motes.Rand(0.4f, 0.8f), DropColor, 1.6f, 13f, 0f, floor);
        }

        void DrawWaves()
        {
            var waves = _world.Waves;
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i]; var at = w.Position + w.Direction * (w.Speed * _ahead);
                var t = Follow(Thing.Wave, w.Id, at, w.Direction, out bool fresh);
                if (t == null) continue;
                if (fresh) { t.Radius = w.HalfWidth; Drops(Up(at, 0.2f), w.Direction * 2f, 14, 3f, at.y); }
                float step = _dt * 9f; var lanes = t.Lanes;
                for (int n = 0; n < WaveState.Lanes; n++)
                {
                    float now = n < 4 ? lanes[n] : t.Lane5, to = w.Open[n] ? 1f : 0f;
                    if (to == 0f && now >= 1f)
                    {   // this lane has met a wall: it bursts up against it
                        var p = w.LanePoint(n);
                        Add(Fx.Splash, p, -w.Direction, 0.6f, 0.55f);
                        Drops(Up(p, 0.5f), -w.Direction * 1.2f, 9, 3.6f, at.y);
                    }
                    now = Mathf.MoveTowards(now, to, step);
                    if (n < 4) lanes[n] = now; else t.Lane5 = now;
                }
                t.Lanes = lanes; t.Drawn = at;
                float rise = Smooth(0f, 0.16f, t.Age + 0.02f), run = Vector3.Distance(t.Start, at), tail = Mathf.Min(run + 0.9f, TrailLength); var look = Along(w.Direction);
                WetTrail(at, w.Direction, w.HalfWidth, tail, run, 0f, t.Id);
                _pool.Draw(Look.Wave, Up(at, 0.02f), look, Vector3.one, 5, new Vector4(w.HalfWidth, WaveHeight * rise, _time, 1f), lanes, new Vector4(t.Lane5, 0f, t.Id % 37));
                for (t.Carry += _dt * 46f; t.Carry >= 1f; t.Carry--)
                {   // foam thrown off the lip
                    float x = _motes.Rand(-1f, 1f); int lane = Mathf.Clamp((int)((x + 1f) * 2.5f), 0, 4);
                    if (!w.Open[lane]) continue;
                    var lip = at + w.Side * (x * w.HalfWidth) + w.Direction * 0.15f + Vector3.up * (WaveHeight * rise * (0.95f - 0.25f * x * x));
                    if (_motes.Rand() < 0.65f) _motes.Emit(Mote.WaterDrop, lip, w.Direction * w.Speed * _motes.Rand(0.7f, 1.25f) + Vector3.up * _motes.Rand(0.4f, 2f), _motes.Rand(0.07f, 0.14f), 0.45f, new Color(0.50f, 0.85f, 0.76f, 0.95f), 1.5f, 11f, 0f, at.y);
                    else _motes.Emit(Mote.Dust, at + w.Side * (x * w.HalfWidth) + w.Direction * 0.3f + Vector3.up * 0.12f, w.Direction * w.Speed * 0.7f, 0.42f, 0.35f, new Color(0.66f, 0.86f, 0.82f, 0.55f), 0f, 0f, 2f, -1000f, 1.6f);
                }
            }
        }

        // Darkened paving, then the lace of foam on it. The pattern stays on the ground while the wave goes on.
        void WetTrail(Vector3 front, Vector3 d, float half, float length, float run, float fade, int seed)
        {
            var mid = front + d * (0.25f - length * 0.5f); var size = new Vector3(half * 2f + 0.3f, 1f, length + 0.4f); var look = Along(d);
            _pool.Draw(Look.Shade, Up(mid, Floor), look, size, 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, WetShade.w * (1f - fade)), new Vector4(4f, 1f, seed % 31, 0.3f));
            _pool.Draw(Look.Ground, Up(mid, Floor + 0.004f), look, size, 1, new Vector4(2f, _time, 1f, 1f), new Vector4(half + 0.05f, run - length * 0.5f, seed % 31, fade));
        }

        void WaveGone(Track t)
        {
            ref var e = ref Add(Fx.WaveEnd, t.P, t.D, 0.85f, t.Radius);
            e.Data = t.Lanes; e.Extra = t.Lane5; e.Subject = t.Id;
            var s = Side(t.D);
            for (int n = 0; n < 5; n++) if ((n < 4 ? t.Lanes[n] : t.Lane5) > 0.5f) Drops(Up(t.P + s * ((n - 2) * t.Radius * 0.4f), 0.35f), t.D * 2.6f, 6, 2.8f, t.P.y);
        }

        void PlayWaveEnd(ref Effect e)
        {
            float k = e.T / e.Life, fall = Smooth(0f, 0.30f, e.T), slide = 0.5f * (1f - Mathf.Exp(-e.T * 6f)); var at = e.P + e.D * slide;
            WetTrail(at, e.D, e.Size, Mathf.Lerp(TrailLength, 2.4f, k), 0f, k, e.Subject);
            if (fall < 1f) _pool.Draw(Look.Wave, Up(at, 0.02f), Along(e.D), Vector3.one, 5, new Vector4(e.Size, WaveHeight, _time, 1f), e.Data, new Vector4(e.Extra, fall, e.Subject % 37));
        }

        // A crown of drops and a round puddle.
        void PlaySplash(ref Effect e)
        {
            float k = e.T / e.Life;
            if (e.T == 0f)
            {
                Drops(Up(e.P, 0.3f), Vector3.zero, (int)(12f * Mathf.Clamp(e.Size, 0.6f, 2f)), 3f + e.Size, e.P.y);
                for (int i = 0; i < 4; i++) _motes.Emit(Mote.Dust, Up(e.P, 0.4f) + _motes.Around(0.5f) * e.Size * 0.4f, _motes.Around(1.4f), 0.6f * e.Size + 0.2f, 0.4f, new Color(0.66f, 0.88f, 0.84f, 0.6f), 0f, 0f, 3f, -1000f, 1.6f);
            }
            float r = e.Size * (0.45f + 0.55f * (1f - Mathf.Exp(-e.T / 0.09f))); var at = Up(e.P, Floor + 0.006f);
            _pool.Draw(Look.Shade, at, Quaternion.identity, Flat(r * 2f), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.75f * (1f - k)), new Vector4(3f, 1f, e.Seed % 31, 0.4f));
            _pool.Draw(Look.Ground, at, Quaternion.Euler(0f, e.Seed * 40f, 0f), Flat(r * 2.1f), 1, new Vector4(2f, _time, 1f, 1f), new Vector4(r, 0f, e.Seed % 31, Mathf.Max(0.15f, k)));
        }

        void DrawWaterShot(Track t)
        {
            var o = Up(t.P, ShotHeight); float r = Mathf.Max(0.2f, t.Radius);
            if (r > 0.7f)
            {   // a copy as wide as the wave: a low row of drops along its true width, not one huge ball
                var side = Side(t.D); int n = Mathf.CeilToInt(r * 2f / 0.42f);
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(-r, r, i / (float)n), bend = 0.35f * (x / r) * (x / r); var at = Up(t.P, 0.30f + 0.08f * Mathf.Sin(_time * 11f + i * 1.9f)) + side * x - t.D * bend;
                    _motes.Put(Mote.WaterDrop, at, t.D, 0.46f, 1.5f, new Color(0.30f, 0.68f, 0.60f, 0.95f), i * 0.13f); _motes.Put(Mote.WaterDrop, at - t.D * 0.34f, t.D, 0.30f, 1.6f, DropColor, i * 0.17f);
                }
                _pool.Draw(Look.Shade, Up(t.P - t.D * 0.2f, Floor), Along(t.D), new Vector3(r * 2f, 1f, 0.9f), 0, new Vector4(WetShade.x, WetShade.y, WetShade.z, 0.6f), new Vector4(0f, 0f, 0f, 0.6f));
                return;
            }
            for (int i = 0; i < 7; i++) _motes.Put(Mote.WaterDrop, o - t.D * (r * 0.45f * i) + Vector3.up * (0.06f * Mathf.Sin(_time * 14f + i * 1.7f)), t.D, r * (2.3f - 0.26f * i), 1.3f, i == 0 ? new Color(0.30f, 0.68f, 0.60f, 0.95f) : DropColor, i * 0.13f);
            if (_motes.Rand() < _dt * 30f) Drops(o, t.D, 1, 1f, t.P.y);
        }
    }
}
