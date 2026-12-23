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

        /// <summary>Zigzag: the broken line it has run stays behind it, its head spits in every direction.</summary>
        void DrawZigzag(Track t)
        {
            Trail(t.Path, t.P, 1f);
            int turns = t.Path.Count - 1; float strong = 1f + 0.22f * turns; var head = Up(t.P, 0.16f); float beat = Beat(28f);
            _pool.Draw(Look.Light, Up(t.P, Floor), Quaternion.identity, Flat(4.4f), 0, ShockLight * (0.9f * strong), new Vector4(2.2f, 0f));
            _pool.Lamp(Up(t.P, 0.6f), ShockLamp, 6f * strong, 3.4f);
            for (int i = 0; i < 4; i++)
            {
                float a = (beat + i * 97.3f) % 6.283f; var d = Quaternion.AngleAxis(-70f + 46f * i + Mathf.Sin(a) * 18f, Vector3.up) * t.D;
                Bolt(head, head + d * (t.Radius * (1.6f + 0.5f * Mathf.Sin(a * 3f)) * strong) + Vector3.up * (0.16f * Mathf.Sin(a * 5f) + 0.12f), 0.055f, 0.08f, beat + i * 31f, 1f, 6, 0f, 1f, 0.16f);
            }
            _motes.Put(Mote.Glow, head, Vector3.zero, 1.05f * strong, 1f, new Color(0.62f, 0.36f, 1.2f, 0.8f), 0f);
            _motes.Put(Mote.Spark, head + t.D * 0.08f, t.D, 0.30f * strong, 2f, new Color(1.2f, 1f, 1.4f, 1f), 0f); // the point: where it goes
            if (_motes.Rand() < _dt * 40f) _motes.Emit(Mote.Spark, head, _motes.Around(1.5f) * 2.4f - t.D * 1.5f, 0.07f, 0.22f, SparkViolet, 3f, 7f, 0f, t.P.y);
        }

        void Trail(System.Collections.Generic.List<Vector3> path, Vector3 head, float strong)
        {
            for (int i = 0; i < path.Count; i++)
            {
                bool last = i + 1 == path.Count; Vector3 a = path[i], b = last ? head : path[i + 1]; var d = b - a; d.y = 0f; float l = d.magnitude;
                if (l < 0.05f) continue;
                var mid = (a + b) * 0.5f;
                _pool.Draw(Look.Shade, Up(mid, Floor), Along(d / l), new Vector3(0.55f, 1f, l + 0.3f), 0, new Vector4(0.36f, 0.28f, 0.52f, 0.6f * strong), new Vector4(3f, 1f, i * 3f, 0.7f));
                _pool.Draw(Look.Light, Up(mid, Floor), Along(d / l), new Vector3(1.8f, 1f, l + 1.8f), 0, ShockLight * (0.5f * strong), new Vector4(0.9f, 0f));
                Bolt(Up(a, 0.12f), Up(b, 0.12f), last ? 0.085f : 0.055f, last ? 0.16f : 0.11f, i * 41f + (last ? Beat(20f) : Beat(9f)), strong * (last ? 1f : 0.85f), 5, last ? 0.8f : 0.35f, 0f, 0.42f);
            }
        }

        void PlayZigzagEnd(ref Effect e) { if (e.Path != null) Trail(e.Path, e.P, 1f - Smooth(0.1f, 1f, e.T / e.Life)); }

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

        void DrawSparkBall(Track t)
        {
            var o = Up(t.P, ShotHeight); float beat = Beat(24f), r = Mathf.Max(0.25f, t.Radius);
            _motes.Put(Mote.Glow, o, Vector3.zero, r * 4f, 1f, new Color(0.6f, 0.34f, 1.2f, 1f), 0f);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + beat; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a * 1.7f), Mathf.Sin(a)); Bolt(o - d * r, o + d * r, 0.05f, r * 0.4f, beat + i * 17f, 1f, 6, 0f, 0f, 0.2f); }
            _pool.Draw(Look.Light, Up(t.P, Floor), Quaternion.identity, Flat(r * 10f), 0, ShockLight * 0.9f, new Vector4(r * 5f, 0f));
        }
    }
}
