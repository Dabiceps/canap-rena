using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Retardataire: three seconds late, a shadow runs the way its caster took, along a thread of ink it winds up as it goes, and gives their blows again. It ends in their feet.</summary>
    public sealed partial class MagicView
    {
        /// <param name="way">Its way from where it is to its caster, and from which point on; null = none.</param>
        void DrawLate(int id, Vector3 at, Vector3 facing, float radius, IReadOnlyList<Vector3> way, int from, int owner, int marks)
        {
            var t = Follow(Thing.Late, id, at, Planar(facing), out bool fresh); if (t == null) return;
            float k = radius / 0.4f;
            if (fresh)
            {
                t.Owner = owner; t.Build.Marks = marks; ClearTrace(t);
                Splashes(at, 0.55f * k, 1.15f * k, 0.55f, true); InkBurst(Up(at, 0.3f), Vector3.up * 0.8f, 16, at.y); Blot(at, 0.95f * k, 1.9f); Sweep(at, Vector3.zero, InkLight * 1.1f, 2.2f * k, 0.25f); Kick(Vector3.zero, 0.25f);
            }
            var before = t.Drawn; t.Drawn = Vector3.Lerp(before, at, 1f - Mathf.Exp(-_dt * 34f)); t.Radius = radius;
            var v = _dt > 0f ? (t.Drawn - before) / _dt : Vector3.zero; float fast = Mathf.Clamp01(Planar2(v).magnitude / 14f);
            t.Lean = Mathf.Lerp(t.Lean, Mathf.Clamp(-Vector3.Dot(v, _cam.transform.right) * 0.10f, -0.9f, 0.9f), 1f - Mathf.Exp(-_dt * 11f)); t.Arm = Mathf.MoveTowards(t.Arm, 0f, _dt * 4.5f);
            float born = Smooth(0f, 0.20f, t.Age + 0.02f);
            if (way != null && way.Count - from > 1 && k > 0.6f)
            {   // the thread: the places not to stand in. Short strokes that run ahead of it
                _strokes.Open(); _strokes.To(Up(t.Drawn, Floor + 0.02f), 0.13f); float last = 0f; int skip = Mathf.Max(1, (way.Count - from) / 90);
                for (int i = from; i < way.Count; i += skip) { last = _strokes.Length; _strokes.To(Up(way[i], Floor + 0.02f), 0.13f); }
                float all = _strokes.Length, shift = Mathf.Repeat(_time * 1.6f, 0.62f), end = Mathf.Min(all, Mathf.Lerp(0f, all, Smooth(0f, 0.3f, t.Age)));
                for (float s = shift - 0.62f; s < end; s += 0.62f) _strokes.Lay(s, Mathf.Min(end, s + 0.44f), 1f, InkLine + 0.9f, 0.20f, 0.08f);
            }
            _pool.Draw(Look.Ground, Up(t.Drawn, Floor), Quaternion.Euler(0f, id * 40f, 0f), Flat(1.6f * k), 1, new Vector4(4f, _time, 0.5f + 0.5f * born, 0.95f), new Vector4(0.56f * k, 0f, id % 29));
            Trace(t, t.Drawn, 0.10f); LayTrace(t, InkLine, 0.62f * k, 0.55f, 0f, 0.42f, 0.04f); // its train, wide on the ground
            Vector3 link = t.P; t.Owner = -1; Gloom(t, 0.85f * k, born); t.Owner = owner; t.P = link; // no straight tie to its caster: the thread says it
            if (fast > 0.25f && k > 0.7f && t.Build.Count > 3) { var late = (Vector3)t.Build.Trace[(t.Build.Next - 3 + TraceLength) % TraceLength]; Figure(late, k * 0.95f, owner, t.Lean, 1f, 0.25f, 0.40f * fast, id + 3, 0f, 1f); }
            Figure(t.Drawn, k, owner, t.Lean, born, 0f, 1f, id, t.Arm, t.Side);
            if (_motes.Rand() < _dt * (8f + 30f * fast)) _motes.Emit(Mote.InkDrop, Up(t.Drawn, _motes.Rand(0.1f, 1.1f)), -v * 0.12f + Vector3.up * _motes.Rand(0.3f, 1.2f), _motes.Rand(0.10f, 0.19f), 0.42f, InkColor, 2f, 3f, 0f, at.y);
            DrawMarks(t.Build.Marks, AugTag.SHADOW, id, owner, t.Drawn, 0.75f * k, t.D, 0.60f * k, t.Age);
        }

        /// <summary>It gives one of the blows again.</summary>
        void LateStrikes(int id, Vector3 at, Vector3 way, float reach)
        {
            var d = Planar(way); var t = Find(Thing.Late, id); if (t != null) { t.Arm = 1f; t.Side = Vector3.Dot(d, _cam.transform.right) >= 0f ? 1f : -1f; }
            reach = Mathf.Max(0.5f, reach); Add(Fx.Stroke, at, d, 0.24f, reach); var far = at + d * (reach * 0.75f);
            Sweep(at, d, InkLight * 1.5f, reach + 0.5f, 0.24f); InkBurst(Up(far, 0.6f), d * 1.4f, 16, at.y); Streaks(Up(far, 0.7f), d, 7, 1.1f, 0.14f, InkFlash, 0.3f); Blot(far, 0.65f, 1.5f); Kick(d, 0.35f);
        }

        void LateGone(Track t)
        {
            if (t.Touched) return;
            float k = t.Radius / 0.4f; var p = t.Drawn; // it is back in the feet it came from
            Add(Fx.InkSink, p, t.D, 0.30f, k).Subject = t.Owner; Blot(p, 0.9f * k, 1.7f); Splashes(p, 0.75f * k, 0.55f * k, 0.5f, true); Sweep(p, Vector3.zero, InkLight * 1.4f, 2.4f * k, 0.28f); InkBurst(Up(p, 0.15f), Vector3.zero, 14, p.y); Kick(Vector3.zero, 0.3f);
        }
    }
}
