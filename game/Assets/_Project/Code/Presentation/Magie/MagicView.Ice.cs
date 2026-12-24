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
            float jitter = 0.03f * Mathf.Sin(_time * 60f);
            Point(foot - t.D * 0.55f, Up(t.P + t.D * (0.62f * k * grow), 0.62f + jitter), 0.58f * k, 0, 0.97f, 0f, 5);
            Point(foot - t.D * 0.60f + side * 0.14f, Up(t.P + t.D * 0.15f * k + side * 0.42f * k, 0.66f - jitter), 0.36f * k, 1, 0.95f, 0.1f, 5);
            Point(foot - t.D * 0.62f - side * 0.14f, Up(t.P + t.D * 0.05f * k - side * 0.40f * k, 0.58f), 0.38f * k, 2, 0.95f, 0.15f, 5);
            Point(foot - t.D * 0.80f, Up(t.P - t.D * 0.42f, 0.86f * k), 0.34f * k, 4, 0.93f, 0.25f, 4);
            _pool.Draw(Look.Shade, Up(t.P - t.D * 0.3f, Floor), Along(t.D), new Vector3(1.1f * k, 1f, 2.0f), 0, new Vector4(0.34f, 0.46f, 0.60f, 0.8f), new Vector4(0f, 0f, 0f, 0.6f));
            for (float left = Vector3.Distance(t.P, t.Drawn); left > 0f && left < 3f;)
            {   // the street breaks as it goes by
                float need = 0.52f - t.Carry;
                if (left < need) { t.Carry += left; break; }
                left -= need; t.Carry = 0f; t.Extra++;
                float s = (int)t.Extra % 2 == 0 ? 1f : -1f; var at = t.P - t.D * (left + 0.75f) + side * (s * _motes.Rand(0.06f, 0.22f));
                Add(Fx.IceTooth, at, (t.D * 0.75f + side * (s * 0.35f)).normalized, 0.62f, _motes.Rand(0.55f, 0.80f) * k);
                Add(Fx.Frost, at, t.D, 1.3f, 0.42f * k);
                Puffs(Up(at, 0.1f), Vector3.zero, 1, 0.5f, 0.3f);
            }
            if (_motes.Rand() < _dt * 36f) _motes.Emit(Mote.IceChip, foot - t.D * 0.4f, -t.D * 1.4f + side * _motes.Rand(-2f, 2f) + Vector3.up * _motes.Rand(1f, 3f), 0.13f, 0.4f, ChipColor, 0f, 11f, 0f, t.P.y);
        }

        void PlayTooth(ref Effect e)
        {
            float k = e.T / e.Life, up = Smooth(0f, 0.09f, e.T) * (1f - Smooth(0.72f, 1f, k)), s = e.Size;
            var foot = Up(e.P, -0.04f);
            Point(foot, foot + (Vector3.up + e.D * 0.45f) * (s * up), s * 0.40f, e.Seed, 0.94f, Smooth(0.45f, 0.9f, k), 4);
            Point(foot + Side(e.D) * 0.14f, foot + Side(e.D) * 0.24f + (Vector3.up + e.D * 0.3f) * (s * 0.62f * up), s * 0.30f, e.Seed + 1, 0.94f, Smooth(0.4f, 0.9f, k), 4);
        }

        void PlayFrost(ref Effect e)
        {
            float k = e.T / e.Life;
            _pool.Draw(Look.Ground, Up(e.P, Floor), Quaternion.Euler(0f, e.Seed * 31f, 0f), Flat(e.Size * 2.4f), 1, new Vector4(0f, _time, 0.35f + 0.75f * Smooth(0f, 0.12f, e.T), 1f - Smooth(0.55f, 1f, k)), new Vector4(e.Size, 0f, e.Seed % 53, 0f));
        }

        // The spike splits on the body: a fan of points stands up on the far side, where the shards leave from.
        void SpikeBreaks(in GameplayEvent e, Vector3 d)
        {
            ref var b = ref Add(Fx.IceBreak, e.Position, d, 0.6f, 1.0f); b.Extra = 5f;
            Add(Fx.Frost, e.Position, d, 1.4f, 0.95f);
            Chips(Up(e.Position, 0.6f), d * 2.6f, 20, 0.19f);
            _pool.Lamp(Up(e.Position, 0.7f), new Color(0.6f, 0.85f, 1f), 2f, 2.5f);
        }

        // Points standing up out of the ground: a fan along D, or a crown when D is zero.
        void PlayIceBreak(ref Effect e)
        {
            float k = e.T / e.Life, up = (1f - Mathf.Exp(-e.T / 0.035f)) * (1f - Smooth(0.78f, 1f, k)); int n = Mathf.Max(3, (int)e.Extra); bool crown = e.D.sqrMagnitude < 0.01f;
            for (int i = 0; i < n; i++)
            {
                float a = crown ? 360f * (i + 0.3f * Mathf.Sin(e.Seed + i * 4f)) / n : Mathf.Lerp(-62f, 62f, i / (n - 1f)); var d = Quaternion.Euler(0f, a, 0f) * (crown ? Vector3.forward : e.D);
                float s = crown ? 0.62f + 0.22f * Mathf.Sin(i * 2.3f + e.Seed) : 1f - 0.0055f * Mathf.Abs(a) + 0.12f * Mathf.Sin(i * 3f + e.Seed); var foot = Up(e.P, -0.05f) + d * (crown ? e.Size * 0.52f : 0.24f);
                Point(foot, foot + (d * (crown ? 0.55f : 0.95f) + Vector3.up * 0.75f) * (s * up * (crown ? Mathf.Min(1f, e.Size) : e.Size)), 0.40f * s, e.Seed + i, 0.95f, Smooth(0.4f, 0.85f, k), 5);
            }
        }

        // The block gives way: the pieces it was cut into fall outward, land, stay an instant and go.
        void PlayShellBreak(ref Effect e)
        {
            var turn = BlockTurn(e.Subject, e.D);
            Pieces(ref e, turn, Look.Piece0, MagicMeshes.PieceAt, 1f, false);
        }

        void Pieces(ref Effect e, Quaternion turn, Look first, Vector3[] middles, float force, bool slab)
        {
            float t = e.T, fade = 1f - Smooth(0.68f, 1f, t / e.Life);
            for (int i = 0; i < MagicMeshes.Pieces; i++)
            {
                var middle = middles[i]; var from = turn * middle; var out_ = Planar(slab ? turn * new Vector3(0.25f * middle.x, 0f, i % 2 == 0 ? 1f : -1f) : from + turn * new Vector3(0.05f * (i - 2.5f), 0f, 0f));
                float up = 1.1f + 0.5f * (i % 3), low = 0.17f, high = Mathf.Max(0.01f, from.y - low), lands = (up + Mathf.Sqrt(up * up + 2f * 13f * high)) / 13f, fly = Mathf.Min(t, lands), after = Mathf.Max(0f, t - lands);
                float far = force * (1.5f + 0.35f * (i * 2 % 3)) * (fly + 0.10f * (1f - Mathf.Exp(-after * 9f)));
                var at = e.P + new Vector3(from.x, from.y + up * fly - 6.5f * fly * fly, from.z) + out_ * far;
                if (after > 0f) at.y = e.P.y + low + 0.06f * Mathf.Abs(Mathf.Sin(Mathf.Min(1f, after / 0.13f) * Mathf.PI));
                var spin = Quaternion.AngleAxis((150f + 45f * (i % 3)) * (fly + 0.25f * Mathf.Min(after, 0.13f)), Side(out_));
                _pool.Draw(first + i, at, spin * turn, Vector3.one * (0.94f - 0.12f * (1f - fade)), 5, new Vector4(fade, 0f, 0.10f, 0f));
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
