using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Ice: cut points, see-through and matt, that stand up from the ground. No curve, no glow.</summary>
    public sealed partial class MagicView
    {
        static readonly Color ChipColor = new Color(0.30f, 0.66f, 0.84f, 0.95f), Mist = new Color(0.55f, 0.74f, 0.84f, 0.45f);

        /// <summary>One point: from <paramref name="foot"/> toward <paramref name="tip"/>.</summary>
        void Point(Vector3 foot, Vector3 tip, float wide, int seed, float opacity, float white, int order)
        {
            var up = tip - foot; float length = up.magnitude;
            if (length < 0.03f) return;
            var turn = Quaternion.FromToRotation(Vector3.up, up / length) * Quaternion.Euler(0f, seed * 67f, 0f);
            _pool.Draw(Look.IceA + seed % 3, foot, turn, new Vector3(wide, length, wide), order, new Vector4(opacity, seed * 1.3f, white, 0.75f));
        }

        /// <summary>One point of thick ice, the ice of the mirror: solid, rimed at its edges. <paramref name="white"/> = the blow, <paramref name="gone"/> = it crumbles.</summary>
        void Tusk(Vector3 foot, Vector3 tip, float wide, int seed, float white = 0f, float gone = 0f)
        {
            var up = tip - foot; float length = up.magnitude;
            if (length < 0.03f || gone >= 1f) return;
            _pool.Draw(Look.TuskA + Mathf.Abs(seed) % 3, foot, Quaternion.FromToRotation(Vector3.up, up / length) * Quaternion.Euler(0f, seed * 67f, 0f), new Vector3(wide, length, wide), 3, new Vector4(seed % 19, 0f, white, gone));
        }

        void Chips(Vector3 p, Vector3 v, int n, float size)
        {
            float floor = p.y - 0.6f;
            for (int i = 0; i < n; i++) _motes.Emit(Mote.IceChip, p + _motes.Around(0.4f) * 0.2f, v * _motes.Rand(0.3f, 1.3f) + _motes.Around(1.4f) * 2.4f, size * _motes.Rand(0.6f, 1.2f), _motes.Rand(0.3f, 0.65f), ChipColor, 0f, 11f, 0f, floor);
            for (int i = 0; i < n / 5; i++) _motes.Emit(Mote.Dust, p, v * 0.4f + _motes.Around(0.4f), 0.55f, 0.5f, Mist, 0f, 0f, 3f, -1000f, 1.7f);
        }

        /// <summary>Pic fendu: a sheaf of points leaning forward, its teeth left standing in the street behind it. A shard is one long point.</summary>
        void DrawSpike(Track t)
        {
            var side = Side(t.D); float k = Mathf.Sqrt(Mathf.Max(0.08f, t.Radius) / (t.Shard ? 0.20f : 0.35f)), grow = Smooth(0f, 0.06f, t.Age + 0.02f);
            var foot = Up(t.P, 0.02f);
            if (t.Shard)
            {
                Vector3 tail = Up(t.P - t.D * 0.55f * k, 0.30f), tip = Up(t.P + t.D * 0.50f * k * grow, 0.34f);
                Point(tail, tip, 0.36f * k, t.Id, 0.97f, 0f, 5);
                Point(tail + side * 0.10f, Up(t.P + t.D * 0.06f + side * 0.20f * k, 0.44f), 0.22f * k, t.Id + 1, 0.95f, 0.25f, 4);
                Point(tail - side * 0.10f, Up(t.P + t.D * 0.02f - side * 0.18f * k, 0.26f), 0.20f * k, t.Id + 2, 0.95f, 0.1f, 5);
                _pool.Draw(Look.Shade, Up(t.P - t.D * 0.1f, Floor), Along(t.D), new Vector3(0.5f * k, 1f, 1.3f * k), 0, new Vector4(0.36f, 0.48f, 0.62f, 0.75f), new Vector4(0f, 0f, 0f, 0.7f));
                if (_motes.Rand() < _dt * 26f) _motes.Emit(Mote.IceChip, tail, -t.D * 1.2f + _motes.Around(1f), 0.10f, 0.3f, ChipColor, 0f, 9f, 0f, t.P.y);
                return;
            }
            if (t.Age <= 0f && !t.Copy)
            {   // it bursts out of the street in front of the hand
                Crack(t.P, 0.95f, 1.2f); Rubble(false, Up(t.P, 0.05f), -t.D * 0.2f, 6, 3.2f, 0.14f, t.P.y); Rubble(true, Up(t.P, 0.05f), t.D * 0.4f, 4, 3f, 0.12f, t.P.y);
                Roll(t.P, 0.25f, 7, 3.2f, 0.60f, Rimy, 0.5f); Sweep(t.P, Vector3.zero, IceLight * 1.2f, 2.2f, 0.20f); Kick(-t.D, 0.30f);
            }
            float jitter = 0.03f * Mathf.Sin(_time * 60f), white = 0.8f * (1f - Smooth(0.03f, 0.12f, t.Age)); grow = Back((t.Age + 0.03f) / 0.12f);
            if ((t.Build.Marks & Echoes) != 0)
                for (int i = 0; i < 3; i++) { float x = (i - 1) * 0.30f * k; var ghost = foot - t.D * (1.75f * k); Point(ghost - t.D * 0.4f + side * (x * 0.5f), ghost + t.D * (0.55f * k * (i == 1 ? 1.4f : 0.8f)) + side * x + Vector3.up * (0.62f * k), 0.50f * k, i, 0.55f, 0.7f, 4); } // its echo, clear, a moment late
            if ((t.Build.Marks & Splits) != 0 && !(t.Copy && Crowded))
            {   // already in five: a hand of equal points instead of one heavy one
                float pull = 0.5f + 0.5f * Mathf.Sin(t.Age * 9f);
                for (int i = -2; i <= 2; i++) { var d = Quaternion.AngleAxis(i * (24f + 5f * pull), Vector3.up) * t.D; Tusk(foot - t.D * 0.5f + side * (0.10f * i), Up(t.P + d * (0.95f * k * grow), 0.58f + 0.10f * (2 - Mathf.Abs(i)) + jitter), 0.46f * k, i + 7, white); }
            }
            else
            // thick ice: one heavy point ahead, four around it, small ones at its foot that tear the stones
            Tusk(foot - t.D * 0.62f, Up(t.P + t.D * (0.72f * k * grow), 0.66f + jitter), 0.72f * k, 0, white);
            bool few = t.Copy && Crowded; if (few) { if (_motes.Rand() < _dt * 8f) _motes.Emit(Mote.IceChip, foot, Vector3.up * 2f, 0.11f, 0.35f, ChipColor, 0f, 11f, 0f, t.P.y); return; } // forty of them: one point each
            Tusk(foot - t.D * 0.62f + side * 0.16f, Up(t.P + t.D * (0.20f * k) + side * (0.50f * k * grow), 0.70f - jitter), 0.46f * k, 1, white);
            Tusk(foot - t.D * 0.64f - side * 0.16f, Up(t.P + t.D * (0.08f * k) - side * (0.48f * k * grow), 0.60f), 0.48f * k, 2, white);
            Tusk(foot - t.D * 0.85f, Up(t.P - t.D * 0.46f, 0.98f * k * grow), 0.44f * k, 4, white);
            Tusk(foot - t.D * 1.05f + side * 0.20f, Up(t.P - t.D * 0.85f + side * 0.34f, 0.60f * k * grow), 0.32f * k, 6, white);
            for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 1f : -1f; var low = foot + t.D * (0.05f - 0.22f * i) + side * (s * 0.20f * k); Tusk(low, low + (t.D * 0.7f + side * (s * 0.8f) + Vector3.up * 0.35f) * (0.34f * k * grow), 0.20f * k, i + 7, white); }
            _pool.Draw(Look.Shade, Up(t.P - t.D * 0.3f, Floor), Along(t.D), new Vector3(1.1f * k, 1f, 2.0f), 0, new Vector4(0.34f, 0.46f, 0.60f, 0.8f), new Vector4(0f, 0f, 0f, 0.6f));
            for (float left = Vector3.Distance(t.P, t.Drawn); left > 0f && left < 3f;)
            {   // the street breaks as it goes by
                float need = 0.52f - t.Carry;
                if (left < need) { t.Carry += left; break; }
                left -= need; t.Carry = 0f; t.Extra++;
                float s = (int)t.Extra % 2 == 0 ? 1f : -1f; var at = t.P - t.D * (left + 0.75f) + side * (s * _motes.Rand(0.06f, 0.22f));
                Add(Fx.IceTooth, at, (t.D * 0.75f + side * (s * 0.35f)).normalized, 0.78f, _motes.Rand(0.62f, 0.95f) * k);
                Add(Fx.Frost, at, t.D, 1.3f, 0.42f * k);
                Blow(Up(at, 0.12f), side * (s * 1.3f), 2, 0.45f, Rimy, 0.42f); Rubble((int)t.Extra % 2 == 0, Up(at, 0.05f), side * (s * 0.8f), 2, 2.8f, 0.12f, t.P.y);
            }
            if (_motes.Rand() < _dt * 36f) _motes.Emit(Mote.IceChip, foot - t.D * 0.4f, -t.D * 1.4f + side * _motes.Rand(-2f, 2f) + Vector3.up * _motes.Rand(1f, 3f), 0.13f, 0.4f, ChipColor, 0f, 11f, 0f, t.P.y);
        }

        void PlayTooth(ref Effect e)
        {
            float k = e.T / e.Life, up = Back((e.T + 0.02f) / 0.12f), gone = Smooth(0.70f, 1f, k), white = 0.7f * (1f - Smooth(0.03f, 0.10f, e.T)), s = e.Size * up;
            var foot = Up(e.P, -0.05f - 0.55f * e.Size * gone); var side = Side(e.D); // it goes back where it came from
            Tusk(foot, foot + (Vector3.up + e.D * 0.45f) * s, e.Size * 0.44f, e.Seed, white);
            Tusk(foot + side * 0.16f, foot + side * 0.30f + (Vector3.up + e.D * 0.3f) * (s * 0.60f), e.Size * 0.32f, e.Seed + 1, white);
            Tusk(foot - side * 0.12f - e.D * 0.10f, foot - side * 0.32f + (Vector3.up * 0.8f) * (s * 0.42f), e.Size * 0.26f, e.Seed + 2, white);
            if (e.T < 0.60f * e.Life && e.T + _dt >= 0.60f * e.Life) Rubble(true, Up(foot, 0.3f), Vector3.zero, 2, 1.8f, 0.10f, e.P.y);
        }

        void PlayFrost(ref Effect e)
        {
            float k = e.T / e.Life;
            _pool.Draw(Look.Ground, Up(e.P, Floor), Quaternion.Euler(0f, e.Seed * 31f, 0f), Flat(e.Size * 2.4f), 1, new Vector4(0f, _time, 0.35f + 0.75f * Smooth(0f, 0.12f, e.T), 1f - Smooth(0.55f, 1f, k)), new Vector4(e.Size, 0f, e.Seed % 53, 0f));
        }

        // The spike splits on the body: a fan of points stands up on the far side, where the shards leave from.
        void SpikeBreaks(in GameplayEvent e, Vector3 d)
        {
            ref var b = ref Add(Fx.IceBreak, e.Position, d, 0.85f, 1.34f); b.Extra = 5f;
            Add(Fx.Frost, e.Position, d, 1.7f, 1.25f); Crack(e.Position + d * 0.3f, 1.5f, 1.7f, IceLight * 1.4f, 0.30f);
            Chips(Up(e.Position, 0.6f), d * 2.6f, 14, 0.17f); Rubble(true, Up(e.Position, 0.5f), d * 0.8f, 12, 4.2f, 0.17f, e.Position.y); Rubble(false, Up(e.Position, 0.05f), d * 0.4f, 5, 3.4f, 0.14f, e.Position.y);
            Streaks(Up(e.Position, 0.6f), d * 0.9f, 11, 1.5f, 0.15f, new Color(0.55f, 0.86f, 1f, 0.95f), 0.5f); Roll(e.Position, 0.35f, 9, 4.4f, 0.80f, Rimy, 0.6f);
            Sweep(e.Position, Vector3.zero, IceLight * 1.7f, 3.3f, 0.26f); Kick(d, 0.6f);
        }

        // Points standing up out of the ground: a fan along D, or a crown when D is zero.
        void PlayIceBreak(ref Effect e)
        {
            float shatter = 0.62f * e.Life, gone = Smooth(shatter, e.Life, e.T), white = (1f - Smooth(0.035f, 0.13f, e.T)) * (FeelOptions.ReducedFlashes ? 0.3f : 0.95f), up = Back((e.T + 0.025f) / 0.12f); int n = Mathf.Max(3, (int)e.Extra); bool crown = e.D.sqrMagnitude < 0.01f; float wide = crown ? Mathf.Clamp(e.Size / 1.6f, 0.65f, 1.25f) : e.Size;
            bool breaks = e.T < shatter && e.T + _dt >= shatter; // the points crumble where they stand
            for (int row = 0; row < 2; row++)
            {
                int own = row == 0 ? n : crown ? n / 2 : n - 2;
                for (int i = 0; i < own; i++)
                {
                    float a = crown ? 360f * (i + 0.5f * row + 0.3f * Mathf.Sin(e.Seed + i * 4f)) / own : Mathf.Lerp(-66f, 66f, i / (own - 1f)) * (row == 0 ? 1f : 0.8f) + 7f * Mathf.Sin(e.Seed + i * 5f); var d = Quaternion.Euler(0f, a, 0f) * (crown ? Vector3.forward : e.D);
                    float s = wide * (crown ? 0.62f + 0.24f * Mathf.Sin(i * 2.3f + e.Seed) : 0.95f - 0.0050f * Mathf.Abs(a) + 0.16f * Mathf.Sin(i * 3f + e.Seed)) * (row == 0 ? 1f : 0.68f), lean = crown ? 0.60f : 1f;
                    // a crown: the points end on the true edge of the area
                    var foot = Up(e.P, -0.06f - 0.5f * s * gone) + d * (crown ? row == 0 ? Mathf.Max(0.2f, e.Size - lean * s) : e.Size * 0.42f : row == 0 ? 0.22f : 0.62f);
                    Tusk(foot, foot + (d * lean + Vector3.up * (crown ? 0.85f : 0.80f)) * (s * up * (1f - 0.35f * gone)), 0.50f * s, e.Seed + i + row * 5, white);
                    if (breaks && i % 2 == row) Rubble(true, Up(foot, 0.35f * s), d * 0.3f, 2, 2f, 0.12f, e.P.y);
                }
            }
        }

        /// <summary>Glaçon: the block bursts through the street around the caster.</summary>
        void BlockRises(Vector3 p)
        {
            Crack(p, 1.35f, 1.6f, IceLight * 1.2f, 0.25f); Rubble(false, Up(p, 0.05f), Vector3.zero, 7, 3.6f, 0.15f, p.y); Rubble(true, Up(p, 0.3f), Vector3.zero, 5, 3f, 0.13f, p.y);
            Roll(p, 0.55f, 9, 3.4f, 0.65f, Rimy, 0.55f); Add(Fx.Frost, p, Vector3.zero, 1.6f, 1.05f); Sweep(p, Vector3.zero, IceLight * 1.4f, 2.6f, 0.22f); Kick(Vector3.zero, 0.35f);
        }

        /// <summary>A blast of ice: a crown whose points stop on the edge of the area.</summary>
        void IceBlast(Vector3 p, float r)
        {
            bool big = r > 1.4f; float k = Mathf.Clamp(r / 2.2f, 0.5f, 1.3f);
            ref var b = ref Add(Fx.IceBreak, p, Vector3.zero, big ? 0.95f : 0.7f, r); b.Extra = Mathf.Clamp(Mathf.Round(r * 6.5f), 7f, 18f);
            Add(Fx.Frost, p, Vector3.zero, 1.8f, r); Crack(p, r, 1.9f, IceLight * 1.5f, 0.35f);
            Rubble(true, Up(p, 0.5f), Vector3.zero, big ? 20 : 8, 5.2f * k + 0.8f, 0.19f * Mathf.Max(0.7f, k), p.y); Rubble(false, Up(p, 0.05f), Vector3.zero, big ? 8 : 3, 4.4f * k + 0.6f, 0.15f, p.y);
            Roll(p, 0.5f * r, big ? 14 : 7, 5f * k + 0.8f, 0.95f * k + 0.1f, Rimy, 0.65f); Streaks(Up(p, 0.6f), Vector3.zero, big ? 14 : 7, r, 0.17f, new Color(0.55f, 0.86f, 1f, 0.95f), 0.35f);
            Sweep(p, Vector3.zero, IceLight * (big ? 2.1f : 1.3f), r + 1.8f, 0.30f); Kick(Vector3.zero, big ? 0.85f : 0.3f);
        }

        // The block gives way: the pieces it was cut into fall outward, land, stay an instant and go.
        void PlayShellBreak(ref Effect e)
        {
            var turn = BlockTurn(e.Subject, e.D);
            Pieces(ref e, turn, Look.Piece0, MagicMeshes.PieceAt, e.Extra > 0f ? e.Extra : 1f, false);
        }

        void Pieces(ref Effect e, Quaternion turn, Look first, Vector3[] middles, float force, bool slab)
        {
            float t = e.T, fade = 1f - Smooth(0.68f, 1f, t / e.Life);
            for (int i = 0; i < MagicMeshes.Pieces; i++)
            {
                var middle = middles[i]; var from = turn * middle; var out_ = Planar(slab ? turn * new Vector3(0.25f * middle.x, 0f, i % 2 == 0 ? 1f : -1f) : from + turn * new Vector3(0.05f * (i - 2.5f), 0f, 0f));
                float up = (1.1f + 0.5f * (i % 3)) * Mathf.Sqrt(force), low = 0.17f, high = Mathf.Max(0.01f, from.y - low), lands = (up + Mathf.Sqrt(up * up + 2f * 13f * high)) / 13f, fly = Mathf.Min(t, lands), after = Mathf.Max(0f, t - lands);
                float far = force * (1.5f + 0.35f * (i * 2 % 3)) * (fly + 0.10f * (1f - Mathf.Exp(-after * 9f)));
                var at = e.P + new Vector3(from.x, from.y + up * fly - 6.5f * fly * fly, from.z) + out_ * far;
                if (after > 0f) at.y = e.P.y + low + 0.06f * Mathf.Abs(Mathf.Sin(Mathf.Min(1f, after / 0.13f) * Mathf.PI));
                var spin = Quaternion.AngleAxis((150f + 45f * (i % 3)) * (fly + 0.25f * Mathf.Min(after, 0.13f)), Side(out_));
                _pool.Draw(first + i, at, spin * turn, Vector3.one * (0.94f - 0.12f * (1f - fade)), 5, new Vector4(fade, 0f, force > 1.1f ? Mathf.Max(0.10f, 1f - Smooth(0.03f, 0.12f, t)) : 0.10f, 0f));
            }
        }

        readonly int[] _row = new int[256];

        /// <summary>The frost a spike leaves behind it: what is inside slows. The simulation lays it in short pieces; they are drawn as one strip, exactly as wide as the rule says, that goes out from where the ice started.</summary>
        void DrawFrost()
        {
            var all = _world.FrostBands; int n = 0;
            for (int i = 0; i < all.Count && n < _row.Length; i++)
            {   // in the order they were laid, shot by shot
                if (!all[i].Active) continue;
                int at = n++;
                while (at > 0 && (all[_row[at - 1]].ShotId > all[i].ShotId || all[_row[at - 1]].ShotId == all[i].ShotId && all[_row[at - 1]].Index > all[i].Index)) { _row[at] = _row[at - 1]; at--; }
                _row[at] = i;
            }
            for (int i = 0; i < n;)
            {
                FrostBand first = all[_row[i]], last = first; var way = (first.To - first.From).normalized;
                for (i++; i < n; i++)
                {
                    var next = all[_row[i]];
                    if (next.ShotId != first.ShotId || next.Index != last.Index + 1 || (next.From - last.To).sqrMagnitude > 0.01f || (next.To - next.From).sqrMagnitude > 1e-4f && Vector3.Dot((next.To - next.From).normalized, way) < 0.995f) break;
                    last = next;
                }
                var line = last.To - first.From; float l = line.magnitude, half = first.Width * 0.5f;
                if (l < 0.02f) continue;
                var d = line / l; var mid = Up((first.From + last.To) * 0.5f, Floor - 0.003f);
                _pool.Draw(Look.Ground, mid, Quaternion.LookRotation(d, Vector3.up), new Vector3(first.Width + 0.06f, 1f, l + first.Width + 0.06f), 1, new Vector4(8f, first.Duration - first.Age, last.Duration - last.Age, 1f), new Vector4(half, Vector3.Dot(mid, d), first.ShotId % 97, 0f));
            }
        }
    }
}
