using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Water: a low sheet that rolls over itself, with foam at its lip and wet paving behind it. Round, never pointed.</summary>
    public sealed partial class MagicView
    {
        const float WaveHeight = 0.92f, TrailLength = 4.2f;
        static readonly Color Spray = new Color(0.62f, 0.90f, 0.84f, 0.55f);
        static readonly Vector4 WaterLight = new Vector4(0.16f, 0.62f, 0.52f, 0f);
        static readonly Color DropColor = new Color(0.10f, 0.46f, 0.40f, 0.95f);
        static readonly Vector4 WetShade = new Vector4(0.44f, 0.55f, 0.56f, 0.8f);

        void Drops(Vector3 p, Vector3 v, int n, float force, float floor)
        {
            for (int i = 0; i < n; i++) _motes.Emit(Mote.WaterDrop, p + _motes.Around(0.5f) * 0.2f, v * _motes.Rand(0.4f, 1.1f) + new Vector3(_motes.Rand(-1f, 1f), _motes.Rand(0.5f, 1.4f), _motes.Rand(-1f, 1f)) * force * 0.7f, _motes.Rand(0.11f, 0.24f), _motes.Rand(0.4f, 0.8f), DropColor, 1.5f, 13f, 0f, floor);
        }

        void DrawWaves()
        {
            var waves = _world.Waves;
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i]; var at = w.Position + w.Direction * (w.Speed * _ahead);
                var t = Follow(Thing.Wave, w.Id, at, w.Direction, out bool fresh);
                if (t == null) continue;
                if (fresh) { t.Radius = w.HalfWidth; ReadCards(t, w.OwnerId, w.Carrier, w.Lineage, w.HalfWidth / Bare(w.OwnerId, w.Carrier, w.HalfWidth), w.Generation > 0); WaveRises(at, w.Direction, w.HalfWidth); }
                float step = _dt * 9f; var lanes = t.Lanes;
                for (int n = 0; n < WaveState.Lanes; n++)
                {
                    float now = n < 4 ? lanes[n] : t.Lane5, to = w.Open[n] ? 1f : 0f;
                    if (to == 0f && now >= 1f)
                    {   // this lane has met a wall: it bursts up against it
                        var p = w.LanePoint(n);
                        if (DryWave(p, -w.Direction)) { if (n < 4) lanes[n] = 0f; else t.Lane5 = 0f; continue; }
                        Add(Fx.Splash, p, -w.Direction, 0.7f, 0.65f); Splashes(p, 0.50f, 1.35f, 0.55f); Blow(Up(p, 0.5f), -w.Direction * 1.6f + Vector3.up, 4, 0.55f, Spray, 0.45f);
                        Drops(Up(p, 0.6f), -w.Direction * 1.6f, 16, 4.6f, at.y); Kick(w.Direction, 0.35f);
                    }
                    now = Mathf.MoveTowards(now, to, step);
                    if (n < 4) lanes[n] = now; else t.Lane5 = now;
                }
                t.Lanes = lanes; t.Drawn = at;
                float WaveHeight = Tall(w.HalfWidth), rise = Back((t.Age + 0.02f) / 0.22f), run = Vector3.Distance(t.Start, at), tail = Mathf.Min(run + 0.9f, TrailLength); var look = Along(w.Direction);
                float much = Taken(t, t.From); bool dry = much > 0.5f && t.Of != Stuff.Volt; // burning or frozen, it wets nothing
                if (!dry) WetTrail(at, w.Direction, w.HalfWidth, tail, run, 0f, t.Id);
                Made(t.Of, much); Sheet(t, at, w.Direction, w.Side, w.HalfWidth, WaveHeight * rise, lanes);
                if ((t.Build.Marks & Echoes) != 0 && run > 0.9f) _pool.Draw(Look.Wave, Up(at - w.Direction * 1.15f, 0.02f), look, Vector3.one, 4, new Vector4(w.HalfWidth * 0.92f, WaveHeight * 0.72f * rise, _time + 1.7f, 1f), lanes, new Vector4(t.Lane5, 0.38f, (t.Id + 9) % 37)); // its echo rolls behind, thinner
                Plain(); if (much > 0f) DressWave(t, at, w.Direction, w.Side, w.HalfWidth, WaveHeight * rise, w.Speed, w.Open, much);
                var f = new Form { T = t, Family = AugTag.WATER, P = at, D = w.Direction, X = w.Side, Half = w.HalfWidth, High = WaveHeight * rise, K = w.HalfWidth / Bare(w.OwnerId, w.Carrier, w.HalfWidth), Bounces = -1 }; Wear(ref f);
                for (t.Carry += _dt * (t.Build.Child || Crowded ? 16f : 70f); t.Carry >= 1f; t.Carry--)
                {   // foam thrown off the lip
                    float x = _motes.Rand(-1f, 1f); int lane = Mathf.Clamp((int)((x + 1f) * 2.5f), 0, 4);
                    if (!w.Open[lane]) continue;
                    var lip = at + w.Side * (x * w.HalfWidth) + w.Direction * 0.15f + Vector3.up * (WaveHeight * rise * (0.95f - 0.25f * x * x));
                    if (dry) { Fling(t.Of, lip, w.Direction, w.Speed, at.y); continue; }
                    if (_motes.Rand() < 0.65f) _motes.Emit(Mote.WaterDrop, lip, w.Direction * w.Speed * _motes.Rand(0.7f, 1.25f) + Vector3.up * _motes.Rand(0.4f, 2f), _motes.Rand(0.09f, 0.18f), 0.45f, new Color(0.50f, 0.85f, 0.76f, 0.95f), 1.5f, 11f, 0f, at.y);
                    else _motes.Emit(Mote.Billow, at + w.Side * (x * w.HalfWidth) + w.Direction * 0.32f + Vector3.up * 0.10f, w.Direction * w.Speed * 0.9f + Vector3.up * 0.4f, _motes.Rand(0.26f, 0.46f), 0.34f, Spray, 0f, 0f, 2f, -1000f, 1.6f);
                }
            }
        }

        /// <summary>The sheet itself. Cut in five (Division), its ends bent back (Boomerang) or its middle ahead like a beak (Tête chercheuse): the card changes the wave, not only what flies around it.</summary>
        void Sheet(Track t, Vector3 at, Vector3 d, Vector3 side, float half, float high, Vector4 lanes)
        {
            int m = t.Build.Marks; bool five = (m & Splits) != 0, bent = (m & Returns) != 0, beak = (m & Seeks) != 0, sunk = (m & Hollow) != 0; if ((m & Rolls) != 0) high *= 1f + Mathf.Min(0.7f, 0.13f * t.Build.Walked); // it gathers as it goes
            if (t.Build.Child || Crowded || !(five || bent || beak || sunk)) { _pool.Draw(Look.Wave, Up(at, 0.02f), Along(d), Vector3.one, 5, new Vector4(half, high, _time, 1f), lanes, new Vector4(t.Lane5, 0f, t.Id % 37)); return; }
            float part = half / 5f, pull = five ? 0.5f + 0.5f * Mathf.Sin(t.Age * 9f) : 0f;
            for (int n = 0; n < 5; n++)
            {
                float open = n < 4 ? lanes[n] : t.Lane5; if (open < 0.05f) continue;
                int k = n - 2, far = Mathf.Abs(k); float turn = bent ? k * 24f : beak ? k * 17f : 0f, back = bent ? 0.20f * far * far : beak ? 0.34f * far - 0.35f : 0f, tall = high * (five ? (n % 2 == 0 ? 1.30f + 0.20f * pull : 0.85f - 0.10f * pull) : beak ? 1.22f - 0.16f * far : 1.05f - 0.06f * far * far);
                if (sunk) { float beat = 0.5f + 0.5f * Mathf.Sin(t.Age * 15f + t.Age * t.Age * 9f); tall *= 0.45f + 0.45f * far + 0.25f * beat * (1f - 0.5f * far); back += 0.30f * (2 - far) - 0.35f; turn -= k * 14f; } // a pit in its middle that beats
                var look = Along(Quaternion.AngleAxis(turn, Vector3.up) * d); float wide = part * (five ? 0.70f : 1.22f);
                _pool.Draw(Look.Wave, Up(at + side * (k * part * 2f * (five ? 1.05f + 0.07f * pull : 1f)) - d * back, 0.02f), look, Vector3.one, 5, new Vector4(wide, tall * open, _time + (five ? n * 0.7f : 0f), 1f), Vector4.one, new Vector4(1f, 0f, (t.Id + (five ? n * 7 : 0)) % 37));
            }
        }

        static float Tall(float half) => WaveHeight * Mathf.Clamp(half / 1.5f, 0.55f, 1.35f);

        // The street opens, the water comes up in one go.
        void WaveRises(Vector3 p, Vector3 d, float half)
        {
            var s = Side(d);
            for (int n = -1; n <= 1; n++)
            {
                var at = p + s * (n * half * 0.62f) - d * 0.15f;
                Splashes(at, 0.42f, 0.80f, 0.42f); Drops(Up(at, 0.3f), d * 2.4f, 9, 4f, p.y); Blow(Up(at, 0.2f), d * 2.4f + Vector3.up * 0.8f, 3, 0.55f, Spray, 0.45f);
            }
            Rubble(false, Up(p, 0.05f), d * 0.5f, 6, 3f, 0.13f, p.y); Sweep(p, s, WaterLight * 1.2f, 2.1f, 0.22f, half); Kick(-d, 0.3f);
        }

        void WaveHits(Vector3 feet, Vector3 d)
        {
            if (DryWave(feet, d)) return;
            Splashes(feet, 0.55f, 1.25f, 0.55f); Drops(Up(feet, 0.6f), d * 3.8f, 20, 4.2f, feet.y); Blow(Up(feet, 0.5f), d * 3f + Vector3.up, 4, 0.6f, Spray, 0.45f);
            Add(Fx.Splash, feet, d, 0.6f, 0.75f); Kick(d, 0.45f);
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
            e.Data = t.Lanes; e.Extra = t.Lane5; e.Subject = t.Id; e.Tags = t.Of == Stuff.Fire ? AugTag.FIRE : t.Of == Stuff.Ice ? AugTag.FROST : t.Of == Stuff.Volt ? AugTag.SHOCK : AugTag.None;
            var s = Side(t.D); bool any = false;
            for (int n = 0; n < 5; n++) if ((n < 4 ? t.Lanes[n] : t.Lane5) > 0.5f) 
            {   // it crashes: a crown for each lane, one after the other would be a wave again; all at once is a blow
                var p = t.P + s * ((n - 2) * t.Radius * 0.4f) + t.D * (0.30f - 0.10f * Mathf.Abs(n - 2)); any = true;
                if (t.Of != Stuff.None && n % 2 == 0) SliderBursts(t.Of, p, t.D, 0.75f);
                if (t.Of == Stuff.Fire || t.Of == Stuff.Ice) continue;
                Drops(Up(p, 0.5f), t.D * 2.8f, 13, 4.4f, t.P.y); Splashes(p, 0.62f + 0.12f * _motes.Rand(), 1.35f - 0.16f * Mathf.Abs(n - 2) + 0.30f * _motes.Rand(), 0.72f);
                Blow(Up(p, 0.2f), t.D * 4.4f + Vector3.up * 0.5f, 3, 0.70f, Spray, 0.55f);
            }
            if (!any || t.Of == Stuff.Fire || t.Of == Stuff.Ice) return;
            Sweep(t.P, s, WaterLight * 1.6f, 2.8f, 0.30f, t.Radius); Rubble(false, Up(t.P, 0.1f), t.D * 0.9f, 6, 3.2f, 0.13f, t.P.y); Kick(t.D, 0.6f);
        }

        void PlayWaveEnd(ref Effect e)
        {
            float k = e.T / e.Life, fall = Smooth(0f, 0.30f, e.T), slide = 0.5f * (1f - Mathf.Exp(-e.T * 6f)); var at = e.P + e.D * slide;
            var of = (e.Tags & AugTag.FIRE) != 0 ? Stuff.Fire : (e.Tags & AugTag.FROST) != 0 ? Stuff.Ice : (e.Tags & AugTag.SHOCK) != 0 ? Stuff.Volt : Stuff.None;
            if (of == Stuff.None || of == Stuff.Volt) WetTrail(at, e.D, e.Size, Mathf.Lerp(TrailLength, 2.4f, k), 0f, k, e.Subject);
            Made(of, 1f); if (fall < 1f) _pool.Draw(Look.Wave, Up(at, 0.02f), Along(e.D), Vector3.one, 5, new Vector4(e.Size, Tall(e.Size), _time, 1f), e.Data, new Vector4(e.Extra, fall, e.Subject % 37));
            Plain();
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
