using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Lightning: a broken stroke, sharp and brief, that lights the ground. No solid mass.</summary>
    public sealed partial class MagicView
    {
        const float StrikeLife = 1.05f, StrikeShown = 0.30f, Warning = 0.25f; // Warning: the thread of SPELL_LIGHTNING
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
                var l = lines[i]; DressLine(l);
                float k = Mathf.Clamp01(1f - l.Left / Warning), w = l.HalfWidth;
                var mid = Up(l.From + l.Direction * (l.Length * 0.5f), Floor + 0.01f);
                _pool.Draw(Look.Light, mid, Along(l.Direction), new Vector3((w + 0.9f) * 2f, 1f, l.Length + (w + 0.9f) * 2f), 0, ShockLight * (0.20f + 0.45f * k), new Vector4(w + 0.9f, 0f));
                _pool.Draw(Look.Ground, mid, Along(l.Direction), new Vector3(w * 2f + 0.1f, 1f, l.Length + w * 2f), 2, new Vector4(1f, _time, k, 1f), new Vector4(w, 0f));
                for (int n = 0; n < 18; n++)
                {   // the loose stones feel it coming: they tremble, then lift
                    float u = (n + 0.5f) / 18f, x = Chance(n * 3.7f + l.Length) * 2f - 1f, own = Chance(n * 9.1f);
                    _motes.Put(Mote.Grit, Up(l.From + l.Direction * (u * l.Length) + Side(l.Direction) * (x * w), 0.05f + k * k * (0.12f + 0.40f * own) + 0.05f * k * Mathf.Abs(Mathf.Sin(_time * 50f + n * 2f))), _cam.transform.right, 0.10f + 0.10f * own, 1f, Dust(0.9f, 0.8f), own);
                }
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
            {
                f.Subject = LineAt(e.Position, f.D); var line = Find(Thing.Line, f.Subject); f.Data = new Vector4(line != null ? line.Build.Marks : 0, 0f, 0f, 0f);
                Vector3 d = f.D, side = Side(d); float w = f.Extra;
                for (float s = 0.7f; s < e.Amount; s += 1.35f)
                {   // the whole lane jumps
                    var p = e.Position + d * s;
                    Rubble(false, Up(p, 0.05f), side * _motes.Rand(-0.6f, 0.6f), 4, 4.2f, 0.16f, e.Position.y); Blow(Up(p, 0.12f) + side * (w * 0.6f), side * 2.2f + Vector3.up * 0.5f, 2, 0.65f, Billow(0.65f), 0.55f); Blow(Up(p, 0.12f) - side * (w * 0.6f), side * -2.2f + Vector3.up * 0.5f, 2, 0.65f, Billow(0.65f), 0.55f);
                }
                Crack(e.Position + d * (e.Amount * 0.36f) + side * (0.25f * w), 1.15f, 1.8f, HotCrack, 0.5f); Crack(e.Position + d * e.Amount, 1.5f, 2f, HotCrack, 0.6f);
                Sweep(e.Position + d * (e.Amount * 0.5f), d, LineLight * 2.0f, w + 2.8f, 0.28f, e.Amount); Kick(d, 0.8f);
                for (int i = 0; i < 14; i++) _motes.Emit(Mote.Spark, Up(e.Position + d * _motes.Rand(0.3f, e.Amount), 0.1f), _motes.Around(1.6f) * _motes.Rand(1.5f, 4f), 0.08f, _motes.Rand(0.14f, 0.36f), SparkViolet, 3.2f, 8f, 1f, e.Position.y);
            }
            return true;
        }

        void PlayStrike(ref Effect e)
        {
            float t = e.T, L = e.Size, w = e.Extra, quiet = FeelOptions.ReducedFlashes ? 0.35f : 1f, glow = Mathf.Exp(-t / 0.10f);
            Vector3 mid = Up(e.P + e.D * (L * 0.5f), Floor);
            var burn = new Vector3(w * 1.7f, 1f, L + w);
            _pool.Draw(Look.Shade, mid, Along(e.D), burn, 0, new Vector4(0.30f, 0.24f, 0.42f, 0.65f * (1f - Smooth(0.25f, 1f, t / e.Life))), new Vector4(3f, 1f, e.Seed, 0.5f));
            Chain(null, e.P, e.P + e.D * L, e.D, 1f, e.Seed * 1.7f, false); _strokes.Lay(0f, _strokes.Length, 0.9f, 2f + 0.62f * (1f - Smooth(0.45f, 1f, t / e.Life)), 0.4f, 0.6f, -0.02f); // the street stays split where it ran
            KeepLine(e.Subject, t);
            int marks = (int)e.Data.x; if (marks != 0) StrikeCards(in e, marks);
            if (t >= StrikeShown) return;
            int same = 0; for (int i = 0; i < MaxFx; i++) if (_fx[i].On && _fx[i].Kind == Fx.Strike && _fx[i].T < 0.2f && Planar2(_fx[i].P - e.P).sqrMagnitude < 9f) same++;
            float share = 1f / Mathf.Max(1, same); // several strokes from one place light the street like one
            _pool.Draw(Look.Light, mid, Along(e.D), new Vector3((w + 2.6f) * 2f, 1f, L + (w + 2.6f) * 2f), 0, ShockLight * (1.15f * glow * quiet * share), new Vector4(w + 2.6f, 0f));
            _pool.Lamp(Up(e.P + e.D * (L * 0.25f), 1.2f), ShockLamp, 8f * glow * share, 5f);
            _pool.Lamp(Up(e.P + e.D * (L * 0.75f), 1.2f), ShockLamp, 8f * glow * share, 5f);
            float seed = e.Seed + Beat(24f), strong = 1f - Smooth(0.10f, StrikeShown, t), heart = Mathf.Lerp(0.17f, 0.035f, Smooth(0f, 0.22f, t)) * ((marks & Heavies) != 0 ? 1.8f : (marks & (Splits | Fuse)) != 0 ? 0.35f : 1f);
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

        /// <summary>One broken stroke whose way is bent: <paramref name="side"/> gives its offset at each end and in the middle, <paramref name="hop"/> its jumps over the ground.</summary>
        void Bent(Vector3 a, Vector3 b, float atStart, float middle, float atEnd, float hop, int hops, float turns, float wide, float seed, float strong)
        {
            var way = b - a; float l = way.magnitude; if (l < 0.3f || strong <= 0.02f) return;
            var d = way / l; var side = Side(d); int n = Mathf.Clamp(Mathf.CeilToInt(l / 0.52f), 5, 24); _strokes.Open();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, off = Mathf.Lerp(atStart, atEnd, u) + middle * (turns > 0f ? Mathf.Sin(u * turns * 6.283f + seed) : 4f * u * (1f - u)) + (i == 0 || i == n ? 0f : (i % 2 == 0 ? 0.24f : -0.24f) * (0.25f + Chance(seed + i * 3f))); // broken, never a ripple
                _strokes.To(a + way * (i == 0 || i == n ? u : u + (Chance(seed + i * 11f) - 0.5f) * 0.6f / n) + side * off + Vector3.up * (0.12f + (hops > 0 ? hop * Mathf.Abs(Mathf.Sin(u * hops * Mathf.PI)) : hop * u)), wide * (0.8f + 1.1f * Chance(seed + i * 7f)));
            }
            _strokes.Lay(0f, _strokes.Length, strong, 1f, 0.3f, 0.3f);
        }

        // Éclair is over in an instant: a card is read in the stroke itself, that stays a little longer than the light.
        void StrikeCards(in Effect e, int m)
        {
            const float Shown = 0.46f; float t = e.T; if (t >= Shown) return;
            float L = e.Size, w = e.Extra, k = 1f - Smooth(0.20f, Shown, t), beat = e.Seed + Beat(18f); Vector3 a = e.P, b = e.P + e.D * L, side = Side(e.D);
            if ((m & Splits) != 0) for (int i = -2; i <= 2; i++) Bent(a, b, i * 0.05f, 0f, i * Mathf.Max(0.62f, w * 0.9f), 0f, 0, 0f, 0.20f, beat + i * 9f, k); // a hand of five
            if ((m & Fuse) != 0) for (int i = -1; i <= 1; i += 2) Bent(a, b, i * 1.15f, i * 0.2f, 0f, 0.3f, 0, 0f, 0.24f, beat + i * 9f, k); // two that end in one
            if ((m & Orbit) != 0) for (int i = 0; i < 2; i++) Bent(a, b, 0f, w * 0.9f + 0.35f, 0f, 0.35f, 0, 1.6f, 0.15f, i * Mathf.PI + _time * 9f, k); // two wound round it
            if ((m & Bounces_) != 0) Bent(a, b, 0f, 0f, 0f, 1.25f, 4, 0f, 0.20f, beat, k); // it hops
            if ((m & Returns) != 0) for (int i = -1; i <= 1; i += 2) Bent(b, a, 0f, i * (w + 0.85f), 0f, 0f, 0, 0f, 0.22f, beat + i * 5f, 1f - Smooth(0.30f, Shown, t)); // it comes back around
            if ((m & Echoes) != 0 && t > 0.13f) Bent(a, b, 0.55f, 0f, 0.55f, 0.5f, 0, 0f, 0.20f * Mathf.Exp(-(t - 0.13f) / 0.2f), beat, 0.9f); // a second one, a moment late
            if ((m & Sows) != 0) for (int i = 0; i < 6; i++) { float s = i % 2 == 0 ? 1f : -1f; var at = Up(a + e.D * (L * (i + 0.7f) / 6.2f) + side * (s * (w + 0.35f)), 0.05f); for (int n = -1; n <= 1; n++) Spike(at, (Vector3.up + side * (0.6f * n + 0.3f * s)).normalized, 0.75f * k, 0.18f * k, 1f); } // buds, one side then the other
            if ((m & Rain) != 0) for (int i = 0; i < 7; i++) { float own = t - i * 0.045f; if (own > 0f) FromSky(a + e.D * (L * (Chance(e.Seed + i) * 0.9f + 0.08f)) + side * ((Chance(e.Seed + i * 5f) - 0.5f) * (2f * w + 1.6f)), 4.2f, 0.24f, own, 0.17f, e.Seed + i * 11f); }
            if ((m & Hollow) != 0)
                for (int i = 0; i < 10; i++)
                {   // everything runs to the far end, where it goes off
                    float u = Mathf.Clamp01(t / 0.16f), r = Mathf.Lerp(2.2f, 0.4f, u); var o = Quaternion.Euler(0f, 36f * i + e.Seed * 30f, 0f) * e.D;
                    if (u < 1f) Spike(Up(b, 0.2f) + o * r, -o, 0.8f, 0.17f, 1f); else Spike(Up(b, 0.12f), (o + Vector3.up * 0.25f).normalized, (i % 2 == 0 ? 1.9f : 1.2f) * k, 0.30f * k, 1f);
                }
            if ((m & Rolls) != 0) for (int i = 0; i < 12; i++) { float u = Mathf.Clamp01(t / 0.24f + 0.05f) * (0.55f + 0.45f * i / 11f), up = 0.35f * Mathf.Abs(Mathf.Sin(t * 16f + i)); _pool.Draw(Look.StoneA + i % 3, Up(a + e.D * (L * u) + side * ((Chance(i * 3f) - 0.5f) * (2f * w + 0.5f)), up), Quaternion.Euler(i * 70f + t * 500f, i * 40f, 0f), Vector3.one * ((0.24f + 0.20f * Chance(i * 7f)) * Mathf.Min(1f, 4f * k)), 0, new Vector4(i % 23, 1f, 0f, 1f)); } // the paving runs with it
            if ((m & Leashed) != 0) { var owner = _world.GetPlayer(e.Subject == -1 ? -1 : OwnerOfLine(e.Subject)); if (owner != null) Bent(Up(owner.Position, 0.8f), Up(b, 0.1f), 0f, 0.5f, 0f, 0f, 0, 0f, 0.13f, beat, 1f - Smooth(0.36f, Shown, t)); } // held by the hand to the end
        }

        int OwnerOfLine(int id) { var t = Find(Thing.Line, id); return t != null ? t.Owner : -1; }

        void PlayArc(ref Effect e)
        {
            float k = e.T / e.Life, strong = 1f - Smooth(0.35f, 1f, k); Vector3 a = Up(e.P, 0.95f), b = Up(e.P + e.D * e.Size, 0.95f);
            Bolt(a, b, 0.075f * strong, 0.20f, e.Seed + Beat(26f), strong, 6, 0.7f, 0f, 0.35f);
            _pool.Draw(Look.Light, Up(e.P + e.D * (e.Size * 0.5f), Floor), Along(e.D), new Vector3(3.2f, 1f, e.Size + 3.2f), 0, ShockLight * (0.9f * strong * (FeelOptions.ReducedFlashes ? 0.35f : 1f)), new Vector4(1.6f, 0f));
        }

        // ---- Zigzag: one line, joined at every corner, that strikes the ground where it turns and breaks into pieces when it is over ----

        static readonly Vector4 LineLight = new Vector4(0.42f, 0.34f, 0.74f, 0f);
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
                _strokes.To(Up(a, i == 0 ? 0.12f : 0.035f), size * (i == 0 ? 0.12f : 0.25f)); // a corner touches the ground, and is the thickest place
                for (int j = 1; j < 40; j++)
                {
                    s += 0.34f + 0.26f * Chance(leg + j * 3.1f);
                    if (s > l - 0.16f) break;
                    float hold = Mathf.Clamp01(Mathf.Min(s, l - s) / 0.45f), off = (j % 2 == 0 ? 1f : -1f) * (0.07f + 0.11f * Chance(leg + j * 5.7f));
                    if (last && alive) off += 0.05f * (Chance(leg + j * 9.3f + beat) - 0.5f);
                    float wide = 0.075f + 0.075f * Chance(leg + j * 7.9f) + (last && alive ? 0.13f * Mathf.Clamp01(1f - (l - s) / 2.4f) : 0f); // the last metres carry the charge
                    _strokes.To(Up(Vector3.Lerp(a, b, s / l), 0.035f + 0.09f * hold) + side * (off * hold * Mathf.Sqrt(size)), size * wide);
                }
            }
            _strokes.To(Up(head, 0.13f), size * (alive ? 0.24f : 0.20f));
            if (alive) _strokes.To(Up(head + d * (0.75f * size), 0.10f), size * 0.01f); // its point: where it goes
        }

        static readonly Vector4 HotCrack = new Vector4(0.72f, 0.40f, 1.35f, 0f);

        void DrawZigzag(Track t)
        {
            int corners = t.Path != null ? t.Path.Count : 0; float size = BoltSize(t) * (1f + 0.14f * Mathf.Max(0, corners - 1)), run = Planar2(t.P - t.Start).magnitude;
            if (t.Age <= 0f && t.Path != null && !t.Copy) Fires(t.Start, t.D, size);
            if (corners > t.Corners && corners > 1)
            {   // it has just turned
                t.Corners = corners; t.Arm = 1f; var at = t.Path[corners - 1]; var came = Planar(at - t.Path[corners - 2]);
                ref var turn = ref Add(Fx.Turn, at, came, 0.95f, size); turn.Data = new Vector4(t.D.x, 0f, t.D.z, 0f); turn.Extra = t.Copy ? 0f : 1f;
            }
            if (t.Path == null && run < 0.05f && t.Age > 0.1f) { Still(t); return; }
            Chain(t.Path, t.Start, t.P, t.D, size, t.Id % 89 * 1.31f, true);
            float all = _strokes.Length, from = t.Path != null ? 0f : Mathf.Max(0f, all - 3f); // a splinter keeps only its last metres
            if (!t.Copy) _strokes.Lay(from, all, 0.75f, 2.55f, 0.5f, 0.6f, -0.02f); // what it burns on the stones
            _strokes.Lay(from, all, 1f + 1.25f * t.Arm * t.Arm, 1f, t.Path != null ? 0.12f : 0.9f, 0f); // at each turn the whole line swells: the blow runs back along it
            t.Arm = Mathf.MoveTowards(t.Arm, 0f, _dt / 0.13f);
            if (t.Path != null && !t.Copy)
                for (int i = 1; i < corners; i++)
                {   // every corner stays driven into the street, bristling, as long as the bolt lives
                    float held = Beat(12f) + i * 5f; var nail = Up(t.Path[i], 0.04f);
                    for (int n = 0; n < 4; n++) Spike(nail, (Quaternion.Euler(0f, 90f * n + 70f * Chance(held + n), 0f) * Vector3.forward + Vector3.up * (0.5f + 0.7f * Chance(held + n * 3f))).normalized, (0.34f + 0.26f * Chance(held + n * 7f)) * size, 0.12f * size, 1f);
                    _pool.Draw(Look.Light, Up(t.Path[i], Floor), Quaternion.identity, Flat(1.8f), 0, LineLight * 0.6f, new Vector4(0.9f, 0f));
                }
            Ground(t.Path, t.Path != null ? t.Start : t.P - t.D * Mathf.Min(run, 3f), t.P, 0.42f * size);
            _pool.Draw(Look.Light, Up(t.P, Floor), Quaternion.identity, Flat(2.6f * size), 0, LineLight * 0.8f, new Vector4(1.3f * size, 0f));
            if (t.Copy) return;
            _pool.Lamp(Up(t.P, 0.5f), ShockLamp, 4.5f, 3f);
            float beat = Beat(30f); var side = Side(t.D);
            for (int i = 0; i < 2; i++) // it bites the street on both sides of its head
                Spike(Up(t.P - t.D * (0.25f + 0.5f * Chance(beat + i)), 0.05f), (side * (i == 0 ? 1f : -1f) - t.D * (0.3f + 0.9f * Chance(beat + i * 5f))).normalized, (0.35f + 0.40f * Chance(beat + i * 3f)) * size, 0.10f * size, 1f);
            if (_motes.Rand() < _dt * 60f) _motes.Emit(Mote.Spark, Up(t.P, 0.08f), side * _motes.Rand(-3f, 3f) - t.D * _motes.Rand(0f, 2.5f) + Vector3.up * _motes.Rand(1f, 3.4f), 0.08f, _motes.Rand(0.2f, 0.4f), SparkViolet, 3f, 12f, 0f, t.P.y);
            if (_motes.Rand() < _dt * 22f) Throw(Look.Pebble, Up(t.P, 0.05f), side * _motes.Rand(-1.6f, 1.6f) + t.D * 0.8f + Vector3.up * _motes.Rand(1.6f, 3f), _motes.Rand(0.07f, 0.13f), t.P.y, 0.7f);
        }

        // It leaves: the ground cracks under the hand, the air is thrown back.
        void Fires(Vector3 foot, Vector3 d, float size)
        {
            ref var c = ref Add(Fx.Charge, foot, d, 0.24f, size);
            PlayCharge(ref c);
            Crack(foot + d * 0.5f, 0.95f, 0.9f, HotCrack, 0.22f);
            Sweep(foot + d * 0.4f, Vector3.zero, LineLight * 1.5f, 2.6f, 0.20f);
            Blow(Up(foot, 0.12f), -d * 3.2f, 4, 0.6f, Billow(0.5f), 0.42f);
            Rubble(false, Up(foot + d * 0.4f, 0.05f), -d * 0.3f, 5, 2.6f, 0.11f, foot.y);
            Kick(-d, 0.35f);
        }

        void PlayCharge(ref Effect e)
        {
            float gone = Smooth(0.05f, 0.20f, e.T), s = e.Size;
            if (gone >= 1f) return;
            for (int i = 0; i < 6; i++)
            {   // a fan opened forward, two splinters thrown back
                float a = i < 4 ? -48f + 32f * i + 10f * Chance(e.Seed + i) : i == 4 ? 150f : -146f, l = (i == 1 || i == 2 ? 1.15f : i < 4 ? 0.70f : 0.52f) * s; var d = Quaternion.Euler(0f, a, 0f) * e.D;
                Spike(Up(e.P, 0.10f) + d * (0.30f + 0.8f * gone * l), d, l * (1f - 0.7f * gone), 0.20f * s * (1f - gone), 1f);
            }
            _pool.Lamp(Up(e.P + e.D * 0.6f, 0.7f), ShockLamp, 9f * (1f - gone), 4.5f);
        }

        // A copy that does not move (made from a spell without speed): it crackles on its place, at its true size.
        void Still(Track t)
        {
            float beat = Beat(11f), r = Mathf.Max(0.25f, t.Radius);
            for (int i = 0; i < 3; i++) Spike(Up(t.P, 0.12f), Quaternion.Euler(0f, 120f * i + 70f * Chance(beat + i), 0f) * Vector3.forward, r * (0.8f + 0.2f * Chance(beat + i * 3f)), 0.14f, 1f);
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

        /// <summary>One cut splinter of light: straight, thick at its foot, a point at its end.</summary>
        void Spike(Vector3 p, Vector3 d, float length, float wide, float strong)
        {
            _strokes.Open(); _strokes.To(p, wide * 0.35f); _strokes.To(p + d * (length * 0.22f), wide); _strokes.To(p + d * length, wide * 0.02f);
            _strokes.Lay(0f, _strokes.Length, 1f, strong, 0f, 0f);
        }

        // The corner: the bolt drives into the street like a nail. Two images: a white star and a stroke straight up; then stones, cracks that cool, a front of light.
        void PlayTurn(ref Effect e)
        {
            float t = e.T, s = Mathf.Sqrt(e.Size), gone = Smooth(0.055f, 0.17f, t), quiet = FeelOptions.ReducedFlashes ? 0.4f : 1f; bool full = e.Extra > 0f;
            var out_ = e.D - (Vector3)e.Data; out_ = out_.sqrMagnitude > 0.05f ? out_.normalized : e.D;
            if (t == 0f)
            {
                for (int i = 0; i < (full ? 14 : 5); i++) _motes.Emit(Mote.Spark, Up(e.P, 0.08f), Planar(out_ + _motes.Around(0f) * 0.9f) * _motes.Rand(2f, 7f) + Vector3.up * _motes.Rand(0.8f, 4.5f), _motes.Rand(0.07f, 0.12f), _motes.Rand(0.2f, 0.45f), SparkViolet, 3.4f, 13f, 0f, e.P.y);
                if (full)
                {
                    Crack(e.P, 1.65f * s, 1.8f, HotCrack, 0.75f); Sweep(e.P, Vector3.zero, LineLight * 1.6f, 2.8f * s, 0.22f);
                    Rubble(false, Up(e.P, 0.05f), out_ * 0.7f, 8, 3.9f, 0.15f, e.P.y); Roll(e.P, 0.5f, 4, 4.2f, 0.45f, Billow(0.40f), 0.35f); // thrown clear of the star
                    Kick(out_, 0.6f);
                }
            }
            if (!full) Burn(e.P, 0.50f * s, t, e.Life, e.Seed);
            if (gone >= 1f) return;
            _pool.Draw(Look.Light, Up(e.P, Floor), Quaternion.identity, Flat(3.2f * s), 0, LineLight * (1.2f * (1f - gone) * quiet), new Vector4(1.6f * s, 0f));
            if (full) _pool.Lamp(Up(e.P, 0.6f), ShockLamp, 8f * (1f - gone), 3.6f);
            int n = full ? 7 : 3;
            for (int i = 0; i < n; i++)
            {   // the long ones on the far side of the turn
                float a = 360f * i / n + 22f * (Chance(e.Seed + i) - 0.5f); var d = Quaternion.Euler(0f, a, 0f) * out_; float ahead = 0.5f + 0.5f * Vector3.Dot(d, out_), l = (0.42f + 0.95f * ahead * (0.7f + 0.3f * Chance(e.Seed + i * 3f))) * s * (full ? 1f : 0.6f);
                Spike(Up(e.P, 0.06f) + d * ((0.05f + 0.75f * gone) * l), d, l * (1f - 0.75f * gone), (0.16f + 0.14f * ahead) * s * (1f - gone), 1f);
            }
            if (full) FromSky(e.P, 3.0f, 0.34f * s, t, 0.15f, e.Seed); // the whole street sees where it turned
        }

        /// <summary>A stroke that comes down from the sky on this place: broken, thick at its foot, gone in an instant.</summary>
        void FromSky(Vector3 p, float high, float wide, float t, float life, float seed)
        {
            if (t >= life) return;
            float k = 1f - Smooth(0.045f, life, t), jump = FeelOptions.ReducedFlashes ? 0f : Mathf.Floor(t * 30f) * 3.7f; int n = Mathf.Clamp(Mathf.CeilToInt(high / 0.45f), 4, 14); var right = _cam.transform.right;
            _strokes.Open(); _strokes.To(Up(p, 0.02f), wide * k);
            for (int i = 1; i <= n; i++) _strokes.To(Up(p, high * i / n) + right * ((0.13f + 0.16f * Chance(seed + i * 7f + jump)) * (i % 2 == 0 ? 1f : -1f) + 0.12f * i * (Chance(seed) - 0.5f)), wide * k * Mathf.Lerp(0.62f, 0.10f, i / (float)n) * (0.7f + 0.6f * Chance(seed + i * 3f)));
            _strokes.Lay(0f, _strokes.Length, 1f, 1f, 0f, 0.6f);
        }

        /// <summary>A copy is drawn at its own size; a bigger calibre thickens the line.</summary>
        float BoltSize(Track t) => t.Copy ? Mathf.Clamp(0.85f * t.Build.Base, 0.42f, 0.80f) : Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.1f, t.Build.Base)), 1f, 1.6f);

        void Burn(Vector3 p, float r, float t, float life, float seed)
            => _pool.Draw(Look.Shade, Up(p, Floor), Quaternion.identity, Flat(r * 2f), 0, new Vector4(0.38f, 0.32f, 0.48f, 0.55f * Smooth(0f, 0.04f, t) * (1f - Smooth(0.45f, 1f, t / life))), new Vector4(3f, 1f, seed % 31f, 0.5f));

        /// <summary>Where a bolt arrives: a last star on the ground.</summary>
        void Discharge(Vector3 p, Vector3 d, float size) { Slam(p, d, size); ref var e = ref Add(Fx.ZigzagEnd, p, d, 0.62f, size); e.Extra = 1f; }

        // The matter of the last blow: what the star tears out of the street.
        void Slam(Vector3 p, Vector3 d, float size)
        {
            if (size < 0.7f) { Crack(p, 0.7f, 1f, HotCrack, 0.25f); return; }
            Crack(p, 2.0f * size, 2.3f, HotCrack, 0.95f); Sweep(p, Vector3.zero, LineLight * 1.9f, 3.8f * size, 0.28f);
            Rubble(false, Up(p, 0.06f), d * 0.5f, 13, 4.8f, 0.18f, p.y); Roll(p, 0.7f, 6, 5.2f, 0.65f, Billow(0.5f), 0.5f);
            for (int i = 0; i < 18; i++) _motes.Emit(Mote.Spark, Up(p, 0.2f), _motes.Around(1f) * _motes.Rand(3f, 8f), _motes.Rand(0.08f, 0.13f), _motes.Rand(0.25f, 0.55f), SparkViolet, 3.6f, 13f, 0f, p.y);
            Kick(d, 0.75f);
        }

        void ZigzagGone(Track t)
        {
            float size = BoltSize(t) * (1f + 0.14f * Mathf.Max(0, (t.Path != null ? t.Path.Count : 0) - 1));
            ref var z = ref Add(Fx.ZigzagEnd, t.P, t.D, 0.75f, size); z.Path = t.Path; z.Data = new Vector4(t.Start.x, t.Start.y, t.Start.z, t.Id % 89 * 1.31f); z.Extra = t.Touched ? 2f : 0f; if (!t.Touched) Slam(t.P, t.D, size); // 1 star only, 2 line only
            Play(ref z); // at once: the line is never missing for an image
            if (!t.Touched) for (int i = 0; i < 6; i++) _motes.Emit(Mote.Spark, Up(t.P, 0.1f), t.D * _motes.Rand(0.5f, 2.5f) + _motes.Around(1.2f) * 1.8f, 0.07f, _motes.Rand(0.16f, 0.32f), SparkViolet, 3f, 8f, 0f, t.P.y);
        }

        // The end: the whole line swells once and the star strikes; then the line snaps into pieces, from its start to its end, that shrink and go out.
        void PlayZigzagEnd(ref Effect e)
        {
            float t = e.T;
            if (e.Extra < 1.5f)
            {   // it bursts: a star held two images, then what is left is matter: stones, dust, cracks that cool
                float s = e.Size, gone = Smooth(0.08f, 0.24f, t); 
                if (s >= 0.7f) { FromSky(e.P, 5.0f, 0.42f * s, t, 0.20f, e.Seed); if (t > 0.05f) FromSky(e.P + e.D * 0.5f, 3.4f, 0.20f * s, t - 0.05f, 0.14f, e.Seed + 31f); } // the last blow falls from the sky
                if (gone < 1f)
                {
                    _pool.Draw(Look.Light, Up(e.P, Floor), Quaternion.identity, Flat(5.4f * s), 0, LineLight * (1.0f * (1f - gone) * (FeelOptions.ReducedFlashes ? 0.4f : 1f)), new Vector4(2.7f * s, 0f));
                    _pool.Lamp(Up(e.P, 0.7f), ShockLamp, 10f * (1f - gone) * s, 6f);
                    for (int i = 0; i < 9; i++)
                    {
                        var d = Quaternion.Euler(0f, 40f * i + 20f * (Chance(e.Seed + i) - 0.5f), 0f) * e.D; float l = (i == 0 ? 1.7f : i % 2 == 0 ? 1.05f + 0.35f * Chance(e.Seed + i * 3f) : 0.55f) * s;
                        Spike(Up(e.P, 0.07f) + d * (0.8f * gone * l), d, l * (1f - 0.75f * gone), (i % 2 == 0 ? 0.30f : 0.18f) * s * (1f - gone), 1f);
                    }
                }
            }
            if (e.Extra > 0.5f && e.Extra < 1.5f) return;
            Chain(e.Path, e.Data, e.P, e.D, e.Size, e.Data.w, false);
            float all = _strokes.Length, first = e.Path != null || e.Extra > 2.5f ? 0f : Mathf.Max(0f, all - 3f), swell = 1f + 1.10f * (1f - Smooth(0.035f, 0.10f, t));
            if (e.Size >= 0.7f) { float cold = 1f - Smooth(0.35f, 1f, t / e.Life); _strokes.Lay(first, all, 0.75f, 2f + 0.55f * cold, 0.5f, 0.5f, -0.02f); }
            float light = 1f - Smooth(0.05f, 0.30f, t);
            if (light > 0f) Ground(e.Path, e.Path != null ? e.P : e.Extra > 2.5f ? (Vector3)e.Data : e.P - e.D * Mathf.Min(all, 3f), e.P, 0.5f * light * e.Size);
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
