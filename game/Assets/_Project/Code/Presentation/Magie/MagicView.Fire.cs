using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Fire: a round mass with licking tongues. The drawing is the one validated by the client (docs/art/magie/sorts/boule-animee.png), with softer edges.</summary>
    public sealed partial class MagicView
    {
        const float FireLife = 1.1f, BlastLife = 1.5f, Flames = 0.62f;
        /// <summary>Radius of the sheet on the ground in the drawing, before scaling.</summary>
        const float DrawnRadius = 1.30f;
        static readonly Vector4 FireLight = new Vector4(1f, 0.40f, 0.12f, 0f);
        static readonly Color Ember = new Color(1f, 0.22f, 0.012f, 1f), FireLamp = new Color(1f, 0.62f, 0.30f);

        // Light only adds: on a lilac street fire would light it pink. Less blue under it first, then the light.
        void FireGlow(Vector3 feet, float reach, float force)
        {
            var at = Up(feet, Floor);
            _pool.Draw(Look.Shade, at, Quaternion.identity, Flat(reach * 1.7f), 0, new Vector4(1f, 0.84f, 0.50f, Mathf.Clamp01(force * 0.7f)), new Vector4(0f, 0f, 0f, 1f));
            _pool.Draw(Look.Light, at, Quaternion.identity, Flat(reach * 2f), 1, FireLight * force, new Vector4(reach, 0f));
        }

        void DrawBall(Track t)
        {
            float size = Growth(t.Radius), age = t.Age + 0.02f, blink = 0.93f + 0.07f * Mathf.Sin(_time * 47f);
            var o = Up(t.P, ShotHeight);
            var look = Facing(o, t.D);
            var d = new Vector4(t.D.x, 0f, t.D.z, 0f);
            float force = Smooth(-0.02f, 0.08f, age) * blink;
            FireGlow(t.P, 2.6f * size, 1.2f * force);
            _pool.Lamp(o, FireLamp, 7f * force, 4f * size);
            var scale = new Vector3(4.2f, 2.0f, 1f) * size;
            _pool.Draw(Look.Fire, o, look, scale, 4, new Vector4(1f, _time, age, 1f), new Vector4(size, 0f), new Vector4(-1f, 0f), d);
            _pool.Draw(Look.Fire, o, look, scale, 5, new Vector4(0f, _time, age, 1f), new Vector4(size, 0f), Vector4.zero, d);
            _pool.Draw(Look.Fire, o, look, scale, 6, new Vector4(1f, _time, age, 1f), new Vector4(size, 0f), new Vector4(1f, 0f), d);
            for (t.Carry += _dt * 26f; t.Carry >= 1f; t.Carry--) // drops torn from the tail
                _motes.Emit(Mote.FireDrop, o - t.D * _motes.Rand(0.4f, 1.2f) * size + _motes.Around(1f) * 0.16f, -t.D * _motes.Rand(-3f, 1.5f) + _motes.Around(1f) * 0.7f, 0.13f * size, _motes.Rand(0.16f, 0.34f), Ember, 2.1f, -1.5f, 2f);
        }

        // One direct hit (small, no area) or an explosion (its sheet runs to the exact radius of the damage).
        void PlayFire(ref Effect e)
        {
            bool area = e.Kind == Fx.FireBlast;
            float x = e.T + 0.004f, s = area ? e.Size / DrawnRadius : e.Size, high = e.Extra;
            var foot = Up(e.P, Floor);
            float glow = Mathf.Exp(-x / 0.20f), flat = FeelOptions.ReducedFlashes ? 0.35f : 1f;
            FireGlow(e.P, 3.0f * s, 1.7f * glow * flat);
            _pool.Lamp(Up(e.P, 0.9f), FireLamp, 8f * glow, 4.5f * s);
            _pool.Draw(Look.Shade, foot, Quaternion.identity, Flat((area ? 2.1f : 1.5f) * s * DrawnRadius), 0, new Vector4(0.30f, 0.20f, 0.20f, 0.60f * Smooth(0f, 0.08f, x) * (1f - Smooth(0.4f, 1f, e.T / e.Life))), new Vector4(3f, 1f, e.Seed, 0.6f));
            if (e.T == 0f)
                for (int i = 0; i < (area ? 18 : 11); i++)
                {
                    float a = i * 2.4f + e.Seed; var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    _motes.Emit(Mote.FireDrop, Up(e.P, 0.45f + high * 0.5f) + out_ * 0.35f * s, out_ * _motes.Rand(1.6f, 4.2f) * s + Vector3.up * _motes.Rand(0.8f, 3f), _motes.Rand(0.10f, 0.18f), _motes.Rand(0.28f, 0.62f), Ember, 1.9f, -1.2f, 2.6f);
                }
            if (x >= Flames) return;
            float step = Mathf.Floor(x * 30f + 0.001f) / 30f, open = 1f - Mathf.Exp(-step / 0.06f), rise = Smooth(0f, 0.11f, step), seed = e.Seed * 1.3f;
            float wide = area ? s : 1f; var scale = area ? Vector3.one : Vector3.one * s; // a wide explosion has more flames, not bigger ones; its middle stays open
            if (high <= 0f || area)
            {
                _pool.Draw(Look.FireGround, foot, Quaternion.identity, Flat(2.3f * DrawnRadius * s), 1, new Vector4(3f, x, step, 1f), new Vector4(DrawnRadius * s, 0f));
                var turn = Quaternion.Euler(0f, e.Seed * 47f, 0f);
                _pool.Draw(Look.FireWall, foot, turn, scale, 3, new Vector4(2f, x, step, 1f), new Vector4((0.30f + 0.62f * open) * wide, 0.30f, 1.25f * rise, Mathf.Round(9f * Mathf.Max(0.8f, wide))), new Vector4(seed, 1f, 0f));
                _pool.Draw(Look.FireWall, foot, turn, scale, 4, new Vector4(2f, x, step + 0.03f, 1f), new Vector4((0.22f + 0.44f * open) * wide, 0.22f, 0.95f * rise, Mathf.Round(7f * Mathf.Max(0.8f, wide))), new Vector4(seed + 40f, 1f, 0f));
                _pool.Draw(Look.FireWall, foot, turn, scale, 7, new Vector4(2f, x, step + 0.04f, 1f), new Vector4((0.30f + 0.66f * open) * wide, -0.22f, 1.25f * rise, Mathf.Round(18f * Mathf.Max(0.8f, wide))), new Vector4(seed + 20f, -1f, 0.50f));
            }
            var heart = Up(e.P, high > 0f ? high : 0.82f);
            float ball = area ? Mathf.Clamp(s, 0.8f, 1.2f) : Mathf.Max(0.55f, s);
            if (x < 0.15f) _pool.Draw(Look.Fire, heart, FacingEye(heart), Vector3.one * (1.7f * ball), 6, new Vector4(4f, x, x, 0.95f * (1f - Smooth(0.085f, 0.15f, x))), new Vector4(ball, 0f), Vector4.zero, new Vector4(1f, 0f, 0f));
            if (x < 0.034f && !FeelOptions.ReducedFlashes) _pool.Draw(Look.Fire, heart, FacingEye(heart), Vector3.one * (2.4f * ball * 0.8f), 7, new Vector4(5f, x, x, 1f), new Vector4(ball * 0.8f, 0f), new Vector4(e.Seed, 0f), new Vector4(1f, 0f, 0f));
        }

        // A held blow: the area that will go off, filling up.
        void PlayFuse(ref Effect e)
        {
            float k = e.T / e.Life, r = e.Size; var at = Up(e.P, Floor + 0.004f);
            _pool.Draw(Look.Shade, at, Quaternion.identity, Flat(r * 2f), 0, new Vector4(0.45f, 0.36f, 0.42f, 0.55f * Mathf.Clamp01(k * 6f)), new Vector4(0f, 0f, 0f, 0.12f));
            if ((e.Tags & AugTag.FROST) != 0) _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(r * 2.1f), 1, new Vector4(0f, _time, 0.3f + 0.9f * k, 0.9f), new Vector4(r, 0f, e.Seed, 0f));
            else if ((e.Tags & AugTag.SHOCK) != 0) _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(r * 2.1f), 1, new Vector4(7f, _time, 1f, 0.5f + 0.5f * k), new Vector4(r, 0f));
            else if ((e.Tags & AugTag.SHADOW) != 0) _pool.Draw(Look.Ground, at, Quaternion.identity, Flat(r * 2.3f), 1, new Vector4(4f, _time, 0.4f + 0.6f * k, 0.9f), new Vector4(r, 0f, e.Seed));
            else
            {
                _pool.Draw(Look.FireGround, at, Quaternion.identity, Flat(r * 2f), 1, new Vector4(6f, _time * (1f + k), 0f, 0.5f + 0.5f * k), new Vector4(r, 0f), new Vector4(e.Seed, 0f));
                FireGlow(e.P, r * 1.5f, 0.3f + 0.9f * k * k);
            }
        }
    }
}
