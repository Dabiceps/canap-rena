using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Sosie: the caster leaves their shadow where they stood. It lies on the ground as long as they are on it, stands up when they walk off, waits, does the next spell, and is spent with it.</summary>
    public sealed partial class MagicView
    {
        void DrawDouble(int id, Vector3 at, Vector3 facing, float radius, float left, int owner, int marks)
        {
            var t = Follow(Thing.Double, id, at, Planar(facing), out bool fresh); if (t == null) return;
            float k = radius / 0.4f; var caster = _world.GetPlayer(owner);
            if (fresh)
            {
                t.Owner = owner; t.Build.Marks = marks; t.Extra = 0f;
                Blot(at, 0.85f * k, 1.6f); InkBurst(Up(at, 0.15f), Vector3.up * 0.5f, 10, at.y); Sweep(at, Vector3.zero, InkLight * 0.9f, 1.9f * k, 0.25f); Kick(Vector3.zero, 0.2f);
            }
            t.Radius = radius; t.Drawn = at;
            float away = caster != null && caster.State == PlayerLifeState.Alive ? Planar2(caster.Position - at).magnitude : 9f, want = Smooth(0.35f, 0.95f, away); // never over its own caster
            if (want > 0.5f && !t.Falling) { t.Falling = true; Splashes(at, 0.50f * k, 0.95f * k, 0.5f, true); InkBurst(Up(at, 0.3f), Vector3.up * 0.8f, 10, at.y); }
            t.Extra = Mathf.MoveTowards(t.Extra, want, _dt * 6f); t.Arm = Mathf.MoveTowards(t.Arm, 0f, _dt * 4f);
            float up = t.Extra, going = left < 0.7f ? 0.55f + 0.45f * Mathf.Cos(_time * 18f) : 1f;
            _pool.Draw(Look.Ground, Up(at, Floor), Quaternion.Euler(0f, id * 40f, 0f), Flat(2.1f * k), 1, new Vector4(4f, _time, Mathf.Lerp(0.35f, 1f, Smooth(0f, 0.2f, t.Age + 0.03f)), 0.95f), new Vector4(0.72f * k, 0f, id % 29));
            Gloom(t, k, 0.45f + 0.55f * up);
            if (up > 0.03f)
            {   // cut out twice, the second sheet a little behind the first: it is there to do things a second time
                float sway = 0.13f + 0.03f * Mathf.Sin(_time * 1.9f + id); var right = _cam.transform.right;
                if (k > 0.7f) Figure(at + right * (sway * k) + Planar(_cam.transform.forward) * 0.12f, k * 0.98f, owner, 0f, up, 0f, 0.42f * going, id + 5, 0f, 1f);
                Figure(at, k, owner, 0f, up, 0f, Mathf.Lerp(0.6f, 1f, going), id, t.Arm, t.Side);
            }
            DrawMarks(t.Build.Marks, AugTag.SHADOW, id, owner, at, 0.75f * k, t.D, 0.60f * k, t.Age);
        }

        /// <summary>It does the spell again.</summary>
        void DoubleCasts(int id, Vector3 at, Vector3 way)
        {
            var d = Planar(way); var t = Find(Thing.Double, id); float k = 1f; if (t != null) { at = t.P; k = t.Radius / 0.4f; t.Arm = 1f; t.Extra = 1f; t.Side = Vector3.Dot(d, _cam.transform.right) >= 0f ? 1f : -1f; }
            Add(Fx.Stroke, at, d, 0.24f, 1.5f * k); InkBurst(Up(at + d * 0.4f, ShotHeight), d * 1.9f, 22, at.y); Splashes(at, 0.65f * k, 1.15f * k, 0.55f, true);
            Streaks(Up(at + d * 0.4f, ShotHeight), d * 1.4f, 11, 1.7f, 0.16f, InkFlash, 0.3f); Blot(at + d * 0.5f, 0.9f * k, 1.8f); Sweep(at, d, InkLight * 1.7f, 2.7f * k, 0.28f); Kick(d, 0.45f);
        }

        void DoubleGone(Track t)
        {
            if (t.Touched) return;
            float k = t.Radius / 0.4f; Blot(t.P, 0.8f * k, 1.5f); if (t.Extra > 0.2f) Add(Fx.InkSink, t.P, t.D, 0.35f, k).Subject = t.Owner;
        }

        /// <summary>A blow tears a shadow of this lot. False: it is not one of them.</summary>
        bool ShadowTorn(int id, Vector3 way)
        {
            var t = Find(Thing.Double, id) ?? Find(Thing.Late, id); if (t == null) return false;
            var d = Planar(way); float k = t.Radius / 0.4f; t.Touched = true; Add(Fx.InkTear, t.Drawn, d, 0.42f, k).Subject = t.Owner;
            InkBurst(Up(t.Drawn, 0.7f), d * 0.6f, 26, t.P.y); Splashes(t.Drawn, 0.60f * k, 1.10f * k, 0.55f, true); Blot(t.Drawn + d * 0.3f, 1.1f * k, 2.2f); Streaks(Up(t.Drawn, 0.8f), d * 0.5f, 10, 1.3f, 0.15f, InkFlash, 0.5f); Kick(d, 0.5f);
            return true;
        }
    }
}
