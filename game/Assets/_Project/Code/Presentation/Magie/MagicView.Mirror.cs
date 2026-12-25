using CanapRena.Core;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Miroir: a thick slab of ice driven up through the street. Each shot sent back leaves its own star in it and pushes it on its foot; the last one brings it down in six large pieces.
    /// </summary>
    public sealed partial class MagicView
    {
        static readonly Vector4 IceLight = new Vector4(0.30f, 0.62f, 0.85f, 0f);
        static readonly Color IceLamp = new Color(0.62f, 0.86f, 1f);

        void DrawMirror(int id, Vector3 foot, Vector3 normal, float width, float left, int shotsLeft, int shots)
        {
            var d = Planar(normal); var side = Side(d); var t = Follow(Thing.Mirror, id, foot, d, out bool fresh);
            if (t == null) return;
            if (fresh) t.Radius = width;
            if (fresh)
            {   // it comes up through the stones
                t.Extra = shotsLeft; t.Carry = 0f; t.Side = 1f;
                for (int n = -1; n <= 1; n++)
                {
                    var at = foot + side * (n * width * 0.32f);
                    Crack(at, 0.85f, 1.3f); Rubble(false, Up(at, 0.05f), Vector3.zero, 3, 3.3f, 0.15f, foot.y); Rubble(true, Up(at, 0.10f), Vector3.zero, 3, 3.4f, 0.12f, foot.y);
                    Roll(at, 0.30f, 4, 2.4f, 0.50f, Rimy, 0.6f); Add(Fx.Frost, at, d, 1.6f, 0.75f);
                }
                Sweep(foot, side, IceLight * 1.3f, 2.4f, 0.24f, width); Kick(d, 0.35f);
            }
            if (shotsLeft < t.Extra)
            {   // a shot goes back: where Struck said, or somewhere on it
                t.Extra = shotsLeft; t.Carry = 1f; float at = t.Arm != 0f ? t.Lean : 0.8f * Mathf.Sin(shotsLeft * 2.7f + id); var hit = new Vector4(at, ShotHeight + 0.10f * Mathf.Sin(shotsLeft * 4f), 0f, 0.02f); t.Side = t.Arm != 0f ? t.Arm : 1f; t.Arm = 0f;
                if (t.HitA.w <= 0f) t.HitA = hit; else if (t.HitB.w <= 0f) t.HitB = hit; else t.HitC = hit;
                var p = Up(foot, hit.y) + side * at + d * (0.22f * t.Side); var out_ = d * t.Side;
                Streaks(p, out_ * 1.6f, 14, 1.5f, 0.16f, new Color(0.62f, 0.90f, 1f, 1f), 0.7f); Rubble(true, p, out_ * 1.2f, 10, 3.6f, 0.13f, foot.y); Chips(p, out_ * 3.4f, 12, 0.15f);
                Sweep(foot + side * at + out_ * 0.3f, Vector3.zero, IceLight * 2.4f, 3.2f, 0.24f); Crack(foot + side * at + out_ * 0.5f, 0.95f, 1.4f, IceLight * 1.3f, 0.35f); Add(Fx.Frost, foot + side * at + out_ * 0.7f, out_, 1.2f, 0.8f); Kick(-out_, 0.45f); // it answers: ice thrown the way the shot goes back
            }
            t.Radius = width;
            t.HitA.w = Mathf.MoveTowards(t.HitA.w, t.HitA.w > 0f ? 1f : 0f, _dt * 16f); t.HitB.w = Mathf.MoveTowards(t.HitB.w, t.HitB.w > 0f ? 1f : 0f, _dt * 16f); t.HitC.w = Mathf.MoveTowards(t.HitC.w, t.HitC.w > 0f ? 1f : 0f, _dt * 16f);
            float up = Back((t.Age + 0.03f) / 0.17f), quiet = FeelOptions.ReducedFlashes ? 0.35f : 1f, hold = t.Carry > 0.62f ? 1f : t.Carry / 0.62f;
            float crack = 1f - Smooth(0.03f, 0.40f, left), white = Mathf.Max(0.85f * (1f - Smooth(0.03f, 0.11f, t.Age)), hold * hold * hold * 0.42f) * quiet;
            var turn = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(-5.5f * t.Side * hold * Mathf.Cos((1f - t.Carry) * 9f), 0f, 0f); float s = width / MagicMeshes.MirrorWidth, tall = Mathf.Clamp(s, 0.55f, 1.25f); // it rocks on its foot
            _pool.Draw(Look.Shade, Up(foot, Floor), Quaternion.LookRotation(d, Vector3.up), new Vector3(width + 0.7f, 1f, 1.3f), 0, new Vector4(0.36f, 0.50f, 0.68f, 0.80f * Mathf.Clamp01(up)), new Vector4(0f, 0f, 0f, 0.55f));
            _pool.Draw(Look.Mirror, Up(foot, -1.7f * tall * (1f - Mathf.Min(up, 1.06f))), turn, new Vector3(s, tall, Mathf.Min(1f, tall)), 3, new Vector4(id % 13, crack, white, 0f), t.HitA, t.HitB, t.HitC);
            if ((t.Build.Marks & Echoes) != 0) { float late = Back((t.Age - 0.12f) / 0.17f); if (t.Age > 0.12f) _pool.Draw(Look.Mirror, Up(foot, -1.7f * tall * (1f - Mathf.Min(late, 1.06f))) - d * 0.55f, turn, new Vector3(s * 0.94f, tall * 0.94f, 0.6f), 2, new Vector4(id % 13 + 1f, 0f, 0.35f, 0.58f)); } // its echo stands behind it, half there
            int points = s < 0.75f || Crowded ? 4 : 12;
            for (int i = 0; i < points; i++)
            {   // the ice has caught in the ground: a row of points on both sides, tall ones at the ends
                float u = i / (points - 1f), x = (u - 0.5f) * (width + 0.05f) + 0.08f * Mathf.Sin(i * 2.7f + id), k = i % 2 == 0 ? 1f : -1f, pop = Back((t.Age - 0.035f - 0.006f * i) / 0.13f), end = Mathf.Abs(u - 0.5f) * 2f;
                float grow = (0.30f + 0.18f * Mathf.Abs(Mathf.Sin(i * 1.9f + id)) + 0.34f * end * end) * pop; var at = Up(foot, -0.06f) + side * x + d * (0.20f * k * (1f - 0.5f * end * end));
                Tusk(at, at + (Vector3.up + d * (0.62f * k) + side * (0.7f * (u - 0.5f))) * grow, 0.24f + 0.16f * grow, i + id, white * 0.7f);
            }
            if (_motes.Rand() < _dt * 5f) _motes.Emit(Mote.Dust, Up(foot, _motes.Rand(0.1f, 0.6f)) + side * _motes.Rand(-1.4f, 1.4f) + d * _motes.Rand(-0.3f, 0.3f), Vector3.down * 0.25f + d * _motes.Rand(-0.4f, 0.4f), 0.6f, 1f, Mist, 0f, 0f, 0f, -1000f, 1.6f); // cold air runs down it
            t.Carry = Mathf.Max(0f, t.Carry - _dt / 0.20f);
        }

        /// <summary>Where the shot met it, before the simulation says there is one less.</summary>
        void Struck(int id, Vector3 at, Vector3 way) { var t = Find(Thing.Mirror, id); if (t == null) return; t.Lean = Mathf.Clamp(Vector3.Dot(at - t.P, Side(t.D)), -1.2f, 1.2f); t.Arm = Vector3.Dot(way, t.D) >= 0f ? 1f : -1f; }

        void DrawMirrors()
        {
            var all = _world.Mirrors;
            for (int i = 0; i < all.Count; i++) { DrawMirror(all[i].Id, all[i].Position, all[i].Normal, all[i].HalfWidth * 2f, all[i].Remaining, all[i].ShotsLeft, GameplayWorld.MirrorShots); DressMirror(all[i]); }
        }

        void MirrorGone(Track t)
        {
            ref var b = ref Add(Fx.MirrorBreak, t.P, t.D, 1.35f, t.Radius);
            b.Subject = t.Id;
            PlayMirrorBreak(ref b); // at once: no image without ice
            var side = Side(t.D);
            for (int n = -1; n <= 1; n++)
            {
                var at = t.P + side * (n * t.Radius * 0.32f);
                Rubble(true, Up(at, 0.7f), Vector3.zero, 7, 3.4f, 0.17f, t.P.y); Roll(at, 0.30f, 6, 3.2f, 0.60f, Rimy, 0.7f); Chips(Up(at, 0.9f), Vector3.zero, 8, 0.14f); Add(Fx.Frost, at, t.D, 1.8f, 0.85f);
            }
            Streaks(Up(t.P, 0.8f), Vector3.zero, 14, 1.5f, 0.15f, new Color(0.55f, 0.86f, 1f, 0.95f), 0.8f);
            Sweep(t.P, side, IceLight * 1.9f, 3.4f, 0.28f, t.Radius); Kick(t.D, 0.6f);
        }

        // Two images whole, white, every crack lit; then the pieces go, heavy: they fall, bounce once, lie a moment, crumble.
        void PlayMirrorBreak(ref Effect e)
        {
            float t = Mathf.Max(0f, e.T - 0.045f), white = (1f - Smooth(0.03f, 0.13f, e.T)) * (FeelOptions.ReducedFlashes ? 0.3f : 0.9f), gone = Smooth(0.60f, 1f, e.T / e.Life); var turn = Quaternion.LookRotation(e.D, Vector3.up);
            _pool.Lamp(Up(e.P, 0.9f), IceLamp, 9f * (1f - Smooth(0.02f, 0.16f, e.T)), 4.5f);
            for (int i = 0; i < MagicMeshes.Pieces; i++)
            {
                float own = Mathf.Clamp(e.Size / MagicMeshes.MirrorWidth, 0.4f, 1.25f); var middle = MagicMeshes.MirrorPieceAt[i] * own; var from = turn * middle; float k = i % 2 == 0 ? 1f : -1f; var out_ = Planar(turn * new Vector3(0.45f * middle.x, 0f, k));
                const float G = 15f, Low = 0.20f; float rise = 1.5f + 0.7f * (i % 3), lands = (rise + Mathf.Sqrt(rise * rise + 2f * G * Mathf.Max(0.02f, from.y - Low))) / G, second = 0.17f + 0.03f * (i % 3), fly = Mathf.Min(t, lands), hop = Mathf.Clamp01((t - lands) / second), speed = 1.7f + 0.5f * (i * 2 % 3);
                var at = e.P + new Vector3(from.x, 0f, from.z) + out_ * (speed * (fly + 0.45f * second * hop));
                at.y = e.P.y + (t < lands ? from.y + rise * fly - 0.5f * G * fly * fly : Low + 0.16f * 4f * hop * (1f - hop));
                var spin = Quaternion.AngleAxis(k * 0f + 78f * Mathf.Clamp01(fly / lands) + 14f * hop * (i % 2) - 6f * Mathf.Sin(hop * 3.14f), Side(out_)); // it ends lying flat
                if (e.T - _dt - 0.045f < lands && t >= lands) { Roll(at, 0.15f, 5, 1.8f, 0.38f, Rimy, 0.45f); Rubble(true, at, Vector3.zero, 2, 2f, 0.09f, e.P.y); }
                _pool.Draw(Look.Shade, new Vector3(at.x, e.P.y + Floor, at.z), Quaternion.identity, Flat(1.0f), 0, new Vector4(0.40f, 0.52f, 0.70f, 0.65f * (1f - gone)), new Vector4(0f, 0f, 0f, 0.8f));
                _pool.Draw(Look.Shard0 + i, Up(at, -0.20f * gone), spin * turn, Vector3.one * (own * (t <= 0f ? 1.015f : 0.96f - 0.80f * gone)), 3, new Vector4(e.Subject % 13, 0f, white, 0f));
            }
        }
    }
}
