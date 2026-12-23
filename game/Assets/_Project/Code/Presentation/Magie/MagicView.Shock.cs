using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Lightning: a broken stroke, sharp and brief, that lights the ground. No solid mass.</summary>
    public sealed partial class MagicView
    {
        const float StrikeLife = 0.62f, StrikeShown = 0.30f, Warning = 0.25f; // Warning: the thread of SPELL_LIGHTNING
        static readonly Vector4 ShockLight = new Vector4(0.62f, 0.34f, 1.30f, 0f);
        static readonly Color ShockLamp = new Color(0.74f, 0.58f, 1f), SparkViolet = new Color(0.62f, 0.30f, 1.2f, 1f);

        // Reduced flashes: the stroke keeps one shape instead of jumping.
        float Beat(float rate) => FeelOptions.ReducedFlashes ? 0f : Mathf.Floor(_time * rate) * 7.31f % 613f;

        void Bolt(Vector3 a, Vector3 b, float heart, float swing, float seed, float strength, int order, float branches = 1f, float taper = 0f, float break_ = 0.5f, float part = 1f)
        {
            var along = b - a; float length = along.magnitude;
            if (length < 0.05f || strength <= 0.01f) return;
            var mid = (a + b) * 0.5f;
            _pool.Draw(Look.Bolt, mid, FacingFrom(mid, along / length), new Vector3(length, Mathf.Max(0.5f, swing * 3f + heart * 8f + branches * 0.7f), 1f), order,
                new Vector4(seed, heart, swing, strength), new Vector4(part, branches, taper, break_));
        }

        // Unlike Facing, never turned over: the far end stays the far end.
        Quaternion FacingFrom(Vector3 at, Vector3 x)
        {
            var f = at - _eye;
            f -= x * Vector3.Dot(f, x);
            f = f.sqrMagnitude < 1e-6f ? Vector3.Cross(x, Vector3.up).normalized : f.normalized;
            return Quaternion.LookRotation(f, Vector3.Cross(f, x));
        }

        /// <summary>Éclair on its way: the lane that will be struck, at its true width, and the thread running in it.</summary>
        void DrawThreads()
        {
            var lines = _world.Lines;
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                float k = Mathf.Clamp01(1f - l.Left / Warning), w = l.HalfWidth;
                var mid = Up(l.From + l.Direction * (l.Length * 0.5f), Floor + 0.01f);
                _pool.Draw(Look.Light, mid, Along(l.Direction), new Vector3((w + 0.9f) * 2f, 1f, l.Length + (w + 0.9f) * 2f), 0, ShockLight * (0.20f + 0.45f * k), new Vector4(w + 0.9f, 0f));
                _pool.Draw(Look.Ground, mid, Along(l.Direction), new Vector3(w * 2f + 0.1f, 1f, l.Length + w * 2f), 2, new Vector4(1f, _time, k, 1f), new Vector4(w, 0f));
                if (_motes.Rand() < _dt * 30f) _motes.Emit(Mote.Spark, Up(l.From + l.Direction * _motes.Rand(0f, l.Length), 0.1f), Vector3.up * _motes.Rand(1f, 2.5f), 0.07f, 0.16f, SparkViolet, 3f);
            }
        }

        bool Line(in GameplayEvent e)
        {
            var family = e.Tags & GameplayWorld.Families;
            if (family != AugTag.None && (family & AugTag.SHOCK) == 0) return false;
            bool jump = e.SubjectId <= 15; // the arc of the passive or of a card, from body to body
            ref var f = ref Add(jump ? Fx.Arc : Fx.Strike, e.Position, Planar(e.Direction), jump ? 0.24f : StrikeLife, e.Amount);
            f.Extra = e.SubjectId * 0.01f;
            if (!jump)
                for (int i = 0; i < 14; i++) _motes.Emit(Mote.Spark, Up(e.Position + f.D * _motes.Rand(0.3f, e.Amount), 0.1f), _motes.Around(1.6f) * _motes.Rand(1.5f, 4f), 0.08f, _motes.Rand(0.14f, 0.36f), SparkViolet, 3.2f, 8f, 1f, e.Position.y);
            return true;
        }

        void PlayStrike(ref Effect e)
        {
            float t = e.T, L = e.Size, w = e.Extra, quiet = FeelOptions.ReducedFlashes ? 0.35f : 1f, glow = Mathf.Exp(-t / 0.10f);
            Vector3 mid = Up(e.P + e.D * (L * 0.5f), Floor);
            var burn = new Vector3(w * 1.7f, 1f, L + w);
            _pool.Draw(Look.Shade, mid, Along(e.D), burn, 0, new Vector4(0.30f, 0.24f, 0.42f, 0.65f * (1f - Smooth(0.25f, 1f, t / e.Life))), new Vector4(3f, 1f, e.Seed, 0.5f));
            if (t >= StrikeShown) return;
            _pool.Draw(Look.Light, mid, Along(e.D), new Vector3((w + 2.6f) * 2f, 1f, L + (w + 2.6f) * 2f), 0, ShockLight * (1.7f * glow * quiet), new Vector4(w + 2.6f, 0f));
            _pool.Lamp(Up(e.P + e.D * (L * 0.25f), 1.2f), ShockLamp, 12f * glow, 5.5f);
            _pool.Lamp(Up(e.P + e.D * (L * 0.75f), 1.2f), ShockLamp, 12f * glow, 5.5f);
            float seed = e.Seed + Beat(24f), strong = 1f - Smooth(0.10f, StrikeShown, t), heart = Mathf.Lerp(0.17f, 0.035f, Smooth(0f, 0.22f, t));
            Vector3 a = Up(e.P, 0.45f), b = Up(e.P + e.D * L, 0.25f);
            Bolt(a, b, heart, Mathf.Min(w * 0.55f, 0.30f), seed, strong, 6, 1f, 0f, 0.62f);
            Bolt(Up(e.P, 0.08f), Up(e.P + e.D * L, 0.08f), heart * 0.42f, w * 0.75f, seed + 211f, strong * 0.9f, 5, 0.6f, 0f, 0.40f);
            for (int i = 0; i < 4; i++)
            {   // it comes down from above, one stroke after the other along the lane
                float own = t - i * 0.014f;
                if (own < 0f || own > 0.11f) continue;
                var foot = Up(e.P + e.D * (L * (i + 0.6f) / 4.2f), 0.1f);
                Bolt(foot + Vector3.up * 3.4f - e.D * 0.5f, foot, 0.085f * (1f - own / 0.13f), 0.22f, seed + i * 37f, 1f - Smooth(0.05f, 0.11f, own), 6, 0.8f, 0f, 0.5f);
            }
        }

        void PlayArc(ref Effect e)
        {
            float k = e.T / e.Life, strong = 1f - Smooth(0.35f, 1f, k); Vector3 a = Up(e.P, 0.95f), b = Up(e.P + e.D * e.Size, 0.95f);
            Bolt(a, b, 0.075f * strong, 0.20f, e.Seed + Beat(26f), strong, 6, 0.7f, 0f, 0.35f);
            _pool.Draw(Look.Light, Up(e.P + e.D * (e.Size * 0.5f), Floor), Along(e.D), new Vector3(3.2f, 1f, e.Size + 3.2f), 0, ShockLight * (0.9f * strong * (FeelOptions.ReducedFlashes ? 0.35f : 1f)), new Vector4(1.6f, 0f));
        }

        // ---- Zigzag: one line, joined at every corner, that strikes the ground where it turns and breaks into pieces when it is over ----

        static readonly Vector4 LineLight = new Vector4(0.50f, 0.32f, 0.95f, 0f);
        static float Chance(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 3.3f) * 43758.547f, 1f);

        /// <summary>The whole line in the open chain. <paramref name="path"/> null = straight from <paramref name="from"/>. The same seed gives the same line: only its last leg moves a little.</summary>
        void Chain(System.Collections.Generic.List<Vector3> path, Vector3 from, Vector3 head, Vector3 d, float size, float seed, bool alive)
        {
            _strokes.Open();
            int legs = path != null ? path.Count : 1; float beat = alive ? Beat(13f) : 0f;
            for (int i = 0; i < legs; i++)
            {
                bool last = i + 1 == legs; Vector3 a = path != null ? path[i] : from, b = last ? head : path[i + 1], way = b - a; float l = Planar2(way).magnitude;
                var side = l > 0.01f ? Side(Planar2(way) / l) : Vector3.zero; float s = 0f, leg = seed + i * 17f;
                _strokes.To(Up(a, i == 0 ? 0.12f : 0.035f), size * (i == 0 ? 0.10f : 0.21f)); // a corner touches the ground, and is the thickest place
                for (int j = 1; j < 40; j++)
                {
                    s += 0.34f + 0.26f * Chance(leg + j * 3.1f);
                    if (s > l - 0.16f) break;
                    float hold = Mathf.Clamp01(Mathf.Min(s, l - s) / 0.45f), off = (j % 2 == 0 ? 1f : -1f) * (0.07f + 0.11f * Chance(leg + j * 5.7f));
                    if (last && alive) off += 0.05f * (Chance(leg + j * 9.3f + beat) - 0.5f);
                    float wide = 0.055f + 0.065f * Chance(leg + j * 7.9f) + (last && alive ? 0.045f * Mathf.Clamp01(1f - (l - s) / 1.6f) : 0f);
                    _strokes.To(Up(Vector3.Lerp(a, b, s / l), 0.035f + 0.09f * hold) + side * (off * hold * Mathf.Sqrt(size)), size * wide);
                }
            }
            _strokes.To(Up(head, 0.13f), size * 0.16f);
            if (alive) _strokes.To(Up(head + d * (0.34f * size), 0.10f), size * 0.01f); // its point: where it goes
        }

        void DrawZigzag(Track t)
        {
            int corners = t.Path != null ? t.Path.Count : 0; float size = (t.Copy ? 0.62f : 1f) * (1f + 0.10f * Mathf.Max(0, corners - 1)), run = Planar2(t.P - t.Start).magnitude;
            if (corners > t.Corners && corners > 1)
            {   // it has just turned
                t.Corners = corners; var at = t.Path[corners - 1]; var came = Planar(at - t.Path[corners - 2]);
                ref var turn = ref Add(Fx.Turn, at, came, 0.60f, size); turn.Data = new Vector4(t.D.x, 0f, t.D.z, 0f);
            }
            if (t.Path == null && run < 0.05f && t.Age > 0.1f) { Still(t); return; }
            Chain(t.Path, t.Start, t.P, t.D, size, t.Id % 89 * 1.31f, true);
            float all = _strokes.Length, from = t.Path != null ? 0f : Mathf.Max(0f, all - 3f); // a splinter keeps only its last metres
            _strokes.Lay(from, all, 1f, 1f, t.Path != null ? 0.12f : 0.9f, 0f);
            Ground(t.Path, t.Path != null ? t.Start : t.P - t.D * Mathf.Min(run, 3f), t.P, 0.34f * size);
            _pool.Draw(Look.Light, Up(t.P, Floor), Quaternion.identity, Flat(2.6f * size), 0, LineLight * 0.75f, new Vector4(1.3f * size, 0f));
            if (!t.Copy) _pool.Lamp(Up(t.P, 0.5f), ShockLamp, 4f, 2.6f);
        }

        // A copy that does not move (made from a spell without speed): it crackles on its place, at its true size.
        void Still(Track t)
        {
            float beat = Beat(11f), r = Mathf.Max(0.25f, t.Radius);
            for (int i = 0; i < 3; i++) Spike(Up(t.P, 0.12f), Quaternion.Euler(0f, 120f * i + 70f * Chance(beat + i), 0f) * Vector3.forward, r * (0.8f + 0.2f * Chance(beat + i * 3f)), 0.10f, beat + i, 1f);
            _pool.Draw(Look.Light, Up(t.P, Floor), Quaternion.identity, Flat(r * 4f), 0, LineLight * 0.6f, new Vector4(r * 2f, 0f));
        }

        // The stones along the line take its light: a narrow band, not a cloud.
        void Ground(System.Collections.Generic.List<Vector3> path, Vector3 from, Vector3 head, float strong)
        {
            for (int i = 0, legs = path != null ? path.Count : 1; i < legs; i++)
            {
                Vector3 a = path != null ? path[i] : from, b = i + 1 == legs ? head : path[i + 1], d = Planar2(b - a); float l = d.magnitude;
                if (l > 0.05f) _pool.Draw(Look.Light, Up((a + b) * 0.5f, Floor), Along(d / l), new Vector3(1.1f, 1f, l + 1.1f), 0, LineLight * strong, new Vector4(0.55f, 0f));
            }
        }

        /// <summary>One cut stroke from a centre: thick at its foot, one bend, a point.</summary>
        void Spike(Vector3 p, Vector3 d, float length, float wide, float seed, float strong)
        {
            var side = Side(d) * (length * 0.13f * (Chance(seed) > 0.5f ? 1f : -1f));
            _strokes.Open(); _strokes.To(p, wide); _strokes.To(p + d * (length * 0.45f) + side, wide * 0.62f); _strokes.To(p + d * (length * 0.62f) - side * 0.5f, wide * 0.45f); _strokes.To(p + d * length, wide * 0.02f);
            _strokes.Lay(0f, _strokes.Length, 1f, strong, 0f, 0f);
        }

        // The corner: it hits the ground, three cut strokes fly out on the far side of the turn, a small burn stays a moment.
        void PlayTurn(ref Effect e)
        {
            float t = e.T, s = Mathf.Sqrt(e.Size), open = Smooth(-0.02f, 0.03f, t), gone = Smooth(0.07f, 0.17f, t), quiet = FeelOptions.ReducedFlashes ? 0.4f : 1f;
            Burn(e.P, 0.50f * s, t, e.Life, e.Seed);
            if (t == 0f) for (int i = 0; i < 5; i++) _motes.Emit(Mote.Spark, Up(e.P, 0.08f), Planar(e.D - (Vector3)e.Data + _motes.Around(0f) * 0.7f) * _motes.Rand(2f, 4f) + Vector3.up * _motes.Rand(0.8f, 2.2f), 0.07f, _motes.Rand(0.14f, 0.28f), SparkViolet, 3f, 9f, 0f, e.P.y);
            if (gone >= 1f) return;
            _pool.Draw(Look.Light, Up(e.P, Floor), Quaternion.identity, Flat(2.8f * s), 0, LineLight * (1.6f * (1f - gone) * quiet), new Vector4(1.4f * s, 0f));
            var out_ = e.D - (Vector3)e.Data; out_ = out_.sqrMagnitude > 0.05f ? out_.normalized : e.D;
            for (int i = 0; i < 3; i++)
            {
                float a = (i - 1) * 44f + 14f * (Chance(e.Seed + i) - 0.5f), l = (i == 1 ? 0.80f : 0.50f + 0.12f * Chance(e.Seed + i * 3f)) * s * open;
                var d = Quaternion.Euler(0f, a, 0f) * out_;
                Spike(Up(e.P, 0.05f) + d * (0.35f * gone * l), d, l * (1f - 0.5f * gone), 0.13f * s * (1f - gone), e.Seed + i, 1f);
            }
        }

        void Burn(Vector3 p, float r, float t, float life, float seed)
            => _pool.Draw(Look.Shade, Up(p, Floor), Quaternion.identity, Flat(r * 2f), 0, new Vector4(0.38f, 0.32f, 0.48f, 0.55f * Smooth(0f, 0.04f, t) * (1f - Smooth(0.45f, 1f, t / life))), new Vector4(3f, 1f, seed % 31f, 0.5f));

        /// <summary>Where a bolt arrives: a last star on the ground.</summary>
        void Discharge(Vector3 p, Vector3 d, float size) { ref var e = ref Add(Fx.ZigzagEnd, p, d, 0.55f, size); e.Extra = 1f; }

        void ZigzagGone(Track t)
        {
            float size = (t.Copy ? 0.62f : 1f) * (1f + 0.10f * Mathf.Max(0, (t.Path != null ? t.Path.Count : 0) - 1));
            ref var z = ref Add(Fx.ZigzagEnd, t.P, t.D, 0.55f, size); z.Path = t.Path; z.Data = new Vector4(t.Start.x, t.Start.y, t.Start.z, t.Id % 89 * 1.31f); z.Extra = t.Touched ? 2f : 0f; // 1 star only, 2 line only
            if (!t.Touched) for (int i = 0; i < 6; i++) _motes.Emit(Mote.Spark, Up(t.P, 0.1f), t.D * _motes.Rand(0.5f, 2.5f) + _motes.Around(1.2f) * 1.8f, 0.07f, _motes.Rand(0.16f, 0.32f), SparkViolet, 3f, 8f, 0f, t.P.y);
        }

        // The end: the whole line swells once and the star strikes; then the line snaps into pieces, from its start to its end, that shrink and go out.
        void PlayZigzagEnd(ref Effect e)
        {
            float t = e.T;
            if (e.Extra < 1.5f)
            {
                float s = e.Size, open = Smooth(-0.02f, 0.035f, t), gone = Smooth(0.10f, 0.22f, t);
                Burn(e.P, 0.55f * s, t, e.Life, e.Seed);
                if (gone < 1f)
                {
                    _pool.Draw(Look.Light, Up(e.P, Floor), Quaternion.identity, Flat(3.2f * s), 0, LineLight * (1.7f * (1f - gone) * (FeelOptions.ReducedFlashes ? 0.4f : 1f)), new Vector4(1.6f * s, 0f));
                    _pool.Lamp(Up(e.P, 0.4f), ShockLamp, 6f * (1f - gone) * s, 2.8f);
                    for (int i = 0; i < 5; i++)
                    {
                        var d = Quaternion.Euler(0f, 72f * i + 26f * (Chance(e.Seed + i) - 0.5f), 0f) * e.D; float l = (i == 0 ? 0.95f : 0.55f + 0.25f * Chance(e.Seed + i * 3f)) * s * open;
                        Spike(Up(e.P, 0.05f) + d * (0.4f * gone * l), d, l * (1f - 0.5f * gone), 0.15f * s * (1f - gone), e.Seed + i, 1f);
                    }
                }
            }
            if (e.Extra > 0.5f && e.Extra < 1.5f) return;
            Chain(e.Path, e.Data, e.P, e.D, e.Size, e.Data.w, false);
            float all = _strokes.Length, first = e.Path != null ? 0f : Mathf.Max(0f, all - 3f), swell = 1f + 0.35f * (1f - Smooth(0.02f, 0.08f, t));
            float light = 1f - Smooth(0.05f, 0.30f, t);
            if (light > 0f) Ground(e.Path, e.Path != null ? e.P : e.P - e.D * Mathf.Min(all, 3f), e.P, 0.5f * light * e.Size);
            int n = 0;
            for (float s = first; s < all - 0.05f; n++)
            {
                float next = Mathf.Min(all, s + 0.45f + 0.55f * Chance(e.Seed + n * 2.3f)); if (all - next < 0.25f) next = all;
                float k = Mathf.Clamp01((t - 0.07f - 0.20f * (s - first) / Mathf.Max(0.1f, all - first)) / 0.24f), mid = (s + next) * 0.5f, half = (next - s) * 0.5f * (1f - 0.85f * k * k), tip = 0.22f * Mathf.Clamp01(k * 6f);
                if (k < 1f) _strokes.Lay(mid - half, mid + half, swell * (1f - 0.75f * k), 1f, tip, tip, 0.10f * k);
                s = next;
            }
        }

        // A burst of short strokes: a turn, a landing, or (Extra > 0) an area of that radius.
        void PlaySpark(ref Effect e)
        {
            float k = e.T / e.Life, strong = 1f - Smooth(0.3f, 1f, k), reach = e.Extra > 0f ? e.Extra : 0.62f * e.Size; int n = e.Extra > 0f ? 9 : 5; float beat = Beat(22f);
            if (e.T == 0f) for (int i = 0; i < 6; i++) _motes.Emit(Mote.Spark, e.P, _motes.Around(1.2f) * 3.6f, 0.08f, _motes.Rand(0.12f, 0.3f), SparkViolet, 3.2f, 7f);
            var ground = _world != null && e.Extra > 0f ? Up(e.P, -0.25f) : Up(e.P, -0.10f);
            _pool.Draw(Look.Light, ground, Quaternion.identity, Flat(reach * 5f), 0, ShockLight * (1.3f * strong * (FeelOptions.ReducedFlashes ? 0.35f : 1f)), new Vector4(reach * 2.5f, 0f));
            _pool.Lamp(e.P, ShockLamp, 8f * strong, 3f + reach);
            if (e.Extra > 0f) _pool.Draw(Look.Ground, ground, Quaternion.identity, Flat(reach * 2.1f), 1, new Vector4(7f, _time, 1f, strong), new Vector4(reach, 0f));
            for (int i = 0; i < n; i++)
            {
                float a = 6.283f * (i + 0.35f * Mathf.Sin(e.Seed + i * 5f + beat)) / n; var d = new Vector3(Mathf.Cos(a), e.Extra > 0f ? 0.04f : 0.55f * Mathf.Sin(i * 2.4f + e.Seed) + 0.25f, Mathf.Sin(a));
                Bolt(e.P + d * (0.10f * reach), e.P + d * reach * (0.8f + 0.2f * Mathf.Sin(i * 3f + e.Seed)), 0.07f * strong * Mathf.Min(1.4f, e.Size + 0.2f), 0.12f * reach, e.Seed + i * 23f + beat, strong, 6, 0.4f, 0.9f, 0.24f);
            }
        }
    }
}
