using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Saute de vent: almost nothing but five thin strokes. They come from everywhere and all bend the same way at the same instant; the leaves and the dust of the street go with them.</summary>
    public sealed partial class MagicView
    {
        static readonly Vector4 AirLight = new Vector4(0.34f, 0.40f, 0.36f, 0f);

        void WindShifts(Vector3 at, Vector3 aim, float radius, int owner, int marks)
        {
            var d = Planar(aim); float k = radius / 6f;
            ref var e = ref Add(Fx.WindTurn, at, d, 0.85f, radius); e.Subject = owner; e.Extra = marks;
            int n = Few(Mathf.CeilToInt(34f * k));
            for (int i = 0; i < n; i++)
            {   // what lay on the street within its reach
                float a = i * 2.39996f, r = radius * Mathf.Sqrt((i + 0.5f) / n); var p = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; float run = _motes.Rand(5f, 10f);
                if (i % 4 == 3) _motes.Emit(Mote.Billow, Up(p, 0.12f), d * (run * 0.8f) + Vector3.up * 0.4f, _motes.Rand(0.40f, 0.75f), _motes.Rand(0.45f, 0.8f), Billow(0.55f), 0f, 0f, 2.4f, -1000f, 1.8f);
                else _motes.Emit(Mote.Leaf, Up(p, 0.10f + 0.5f * _motes.Rand()), d * run + Vector3.up * _motes.Rand(0.6f, 2f) + _motes.Around(0f) * 0.8f, _motes.Rand(0.18f, 0.27f), _motes.Rand(0.6f, 1.1f), LeafColor(i), 0f, 1.6f, 1.5f);
            }
            Roll(at, 0.4f, 9, 4.2f * k + 1f, 0.70f, Billow(0.6f), 0.5f); Rubble(false, Up(at, 0.05f), d * 0.9f, 5, 3f, 0.11f, at.y); Sweep(at, Vector3.zero, AirLight, radius, 0.30f); Kick(d, 0.5f * Mathf.Min(1f, k + 0.2f));
        }

        void PlayWindTurn(ref Effect e)
        {
            float x = e.T / e.Life, k = e.Size / 6f; var side = Side(e.D);
            float ring = Mathf.Clamp01(e.T / 0.26f); // its reach, told once by the dust that runs to it
            if (ring < 1f) _pool.Draw(Look.Ground, Up(e.P, Floor), Quaternion.identity, Flat(e.Size * 2.2f), 1, new Vector4(5f, _time, 0.25f + 0.75f * (1f - (1f - ring) * (1f - ring)), 0.75f), new Vector4(e.Size, 0f, e.Seed % 31, ring * ring), _dust * 1.5f);
            for (int i = 0; i < 5; i++)
            {
                float a = (-128f + 64f * i + 16f * Mathf.Sin(e.Seed + i * 2.1f)) * Mathf.Deg2Rad, own = Mathf.Clamp01((x - 0.03f * (i * 2 % 5)) * 1.35f), high = 0.45f + 0.22f * (i * 3 % 5);
                var o = e.D * Mathf.Cos(a) + side * Mathf.Sin(a); // from there, across, then away
                Vector3 p0 = e.P + o * (e.Size * 0.62f), p1 = e.P + o * (e.Size * 0.16f) - side * (Mathf.Sin(a) * 0.5f * k) - e.D * (0.10f * e.Size), p2 = p1 + e.D * (e.Size * (0.95f + 0.12f * (i % 3))) + side * (Mathf.Sin(a) * e.Size * 0.22f);
                _strokes.Open();
                for (int s = 0; s <= 22; s++) { float u = s / 22f, v = 1f - u; _strokes.To(Up(p0 * (v * v) + p1 * (2f * u * v) + p2 * (u * u), high + 0.25f * Mathf.Sin(u * 3.1f)), 0.15f); }
                float all = _strokes.Length, head = all * (1f - (1f - own) * (1f - own)), tail = Mathf.Max(0f, head - all * Mathf.Lerp(0.55f, 0.18f, own));
                _strokes.Lay(tail, head, i % 2 == 0 ? 1f : 0.7f, WindLine + 0.95f * (1f - Smooth(0.72f, 1f, own)), (head - tail) * 0.75f, (head - tail) * 0.18f);
            }
            if (e.Extra > 0f && x < 0.7f) DrawMarks((int)e.Extra, AugTag.WIND, e.Seed, e.Subject, e.P + e.D * (e.Size * 0.5f * x), 0.8f, e.D, 0.8f + 0.5f * k, e.T);
        }

        /// <summary>One thing taken by the wind: it swerves. The hook is drawn from the way it came to the way it goes.</summary>
        void WindTakes(Vector3 at, Vector3 from, Vector3 to, float size)
        {
            ref var e = ref Add(Fx.WindHook, at, Planar(to), 0.42f, size); e.Data = Planar(from);
            Leaves(Up(at, 0.5f), Planar(to) * 6f, 4); Blow(Up(at, 0.25f), Planar(to) * 3f, 3, 0.55f, Billow(0.6f), 0.45f); Kick(Planar(to), 0.35f);
        }

        void PlayWindHook(ref Effect e)
        {
            float x = Mathf.Clamp01((e.T + 0.01f) / e.Life); var old = (Vector3)e.Data; var side = Side(e.D);
            for (int i = -1; i <= 1; i++)
            {
                var o = side * (0.24f * i * e.Size) + Vector3.up * (0.65f + 0.20f * i); Vector3 p0 = e.P - old * (1.5f * e.Size) + o, p1 = e.P + old * 0.25f + o, p2 = e.P + e.D * ((2.4f - 0.35f * Mathf.Abs(i)) * e.Size) + o;
                _strokes.Open(); for (int s = 0; s <= 16; s++) { float u = s / 16f, v = 1f - u; _strokes.To(p0 * (v * v) + p1 * (2f * u * v) + p2 * (u * u), 0.13f); }
                float all = _strokes.Length, head = all * (1f - (1f - x) * (1f - x)), tail = head * (0.15f + 0.8f * x * x);
                _strokes.Lay(tail, head, i == 0 ? 1.1f : 0.75f, WindLine + 0.95f * (1f - Smooth(0.7f, 1f, x)), (head - tail) * 0.7f, (head - tail) * 0.2f);
            }
        }
    }
}
