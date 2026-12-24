using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The hollow charge (AUG_PROJ_EXPLODE), and every explosion of no family: a dry blow of powder, not a fire. A flash, a ball that swells and blackens in a quarter of a second,
    /// stones thrown around, and on the ground a star of soot with a rim of embers: the rim is the exact radius of the damage.
    /// </summary>
    public sealed partial class MagicView
    {
        const float HollowLife = 1.7f, HollowBall = 0.46f;
        static readonly Vector4 HollowLight = new Vector4(1.5f, 0.72f, 0.26f, 0f);

        void HollowBlast(Vector3 p, float r)
        {
            Add(Fx.HollowBlast, p, Vector3.zero, HollowLife, r);
            Sweep(p, Vector3.zero, HollowLight, r, 0.24f); // the light runs to the edge and stops there
            Rubble(false, Up(p, 0.3f), Vector3.zero, 10, 3.4f + 0.7f * r, 0.15f, p.y);
            Streaks(Up(p, 0.45f), Vector3.zero, 8, r * 0.95f, 0.10f, new Color(1.2f, 0.72f, 0.30f, 1f), 0.5f);
            Roll(p, r * 0.62f, 11, r * 1.3f, r * 0.34f, Billow(0.70f), 0.50f); // the dust is pushed as far as the edge, no further
            for (int i = Few(5); i > 0; i--) // the smoke goes up, away from the bodies
                _motes.Emit(Mote.Billow, Up(p, 0.75f) + _motes.Around(0.4f) * (0.22f * r), Vector3.up * _motes.Rand(1.8f, 3.2f) + _motes.Around(0f) * 0.7f, r * _motes.Rand(0.30f, 0.46f), _motes.Rand(0.55f, 0.95f), Soot, 0f, 0f, 1.8f, -1000f, 1.7f);
        }

        void PlayHollowBlast(ref Effect e)
        {
            if (e.Tags != Core.Augmentations.AugTag.None) { PlayHollowBurst(ref e); return; }
            float x = e.T + 0.004f, r = e.Size, open = 1f - Mathf.Exp(-x / 0.045f), gone = Smooth(0.45f, 1f, e.T / e.Life), quiet = FeelOptions.ReducedFlashes ? 0.35f : 1f;
            var foot = Up(e.P, Floor); var turn = Quaternion.Euler(0f, e.Seed * 53f % 360f, 0f);
            _pool.Lamp(Up(e.P, 0.9f), FireLamp, 10f * Mathf.Exp(-x / 0.09f), r * 2.4f);
            _pool.Draw(Look.Shade, foot, turn, Flat(r * 2f), 1, new Vector4(0.17f, 0.13f, 0.17f, 0.92f * (1f - gone)), new Vector4(6f, open, e.Seed % 41));
            float hot = 1f - Smooth(0.25f, 0.95f, e.T);
            if (hot > 0f) _pool.Draw(Look.Ground, Up(foot, 0.002f), turn, Flat(r * 2f), 2, new Vector4(10f, _time, open, hot), new Vector4(r, 0f, e.Seed % 41));
            if (x >= HollowBall) return;
            float size = r * 0.92f; var heart = Up(e.P, 0.55f + 0.18f * r + 0.9f * x);
            _pool.Draw(Look.Fire, heart, FacingEye(heart), Vector3.one * (1.6f * size), 6, new Vector4(8f, e.Seed * 0.37f, x, 1f), new Vector4(size, 0f), Vector4.zero, new Vector4(1f, 0f, 0f));
            if (x < 0.034f && quiet == 1f) _pool.Draw(Look.Fire, heart, FacingEye(heart), Vector3.one * (2.4f * r * 0.62f), 7, new Vector4(5f, x, x, 1f), new Vector4(r * 0.62f, 0f), new Vector4(e.Seed, 0f), new Vector4(1f, 0f, 0f));
        }
    }
}
