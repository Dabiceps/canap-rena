using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Retour: a spark left on the ground, then one clean line that comes back to it, drawn as the Zigzag is.</summary>
    public sealed partial class MagicView
    {
        void DrawRecalls()
        {
            var all = _world.Recalls;
            for (int i = 0; i < all.Count; i++)
            {
                var r = all[i]; Follow(Thing.Recall, r.Id, r.Spark, Vector3.forward, out bool fresh); bool small = r.Generation > 0;
                if (fresh) { if (small) Add(Fx.Spark, Up(r.Spark, 0.15f), Vector3.forward, 0.18f, 0.6f); else RecallPlanted(r.Spark); }
                if (small) DrawRecallThread(r.Id, r.Position, r.Spark); // a copy: the way it is about to strike is shown at once
                DrawRecallSpark(r.Id, r.Spark, small ? 1f : r.Remaining); DressRecall(r, fresh);
            }
        }

        // The spark is driven into the street.
        void RecallPlanted(Vector3 p)
        {
            Crack(p, 0.85f, 1.2f, HotCrack, 0.4f); Rubble(false, Up(p, 0.05f), Vector3.zero, 5, 2.8f, 0.11f, p.y); Roll(p, 0.2f, 5, 2.6f, 0.45f, Billow(0.5f), 0.45f); Sweep(p, Vector3.zero, LineLight * 1.5f, 2.0f, 0.20f);
        }

        void DrawRecallSpark(int id, Vector3 at, float left)
        {
            float beat = Beat(9f) + id * 3f, last = left < 0.9f && !FeelOptions.ReducedFlashes && Mathf.Repeat(left * 7f, 1f) < 0.4f ? 0.45f : 1f;
            _pool.Draw(Look.Shade, Up(at, Floor), Quaternion.identity, Flat(0.9f), 0, new Vector4(0.38f, 0.32f, 0.48f, 0.5f), new Vector4(3f, 1f, id * 7f, 0.5f));
            _pool.Draw(Look.Light, Up(at, Floor), Quaternion.identity, Flat(1.3f), 0, LineLight * (0.7f * last), new Vector4(0.65f, 0f));
            for (int i = 0; i < 3; i++) // three low splinters that jump from place to place, and one that stands: it is read from far
                Spike(Up(at, 0.05f), Quaternion.Euler(0f, 120f * i + 60f * Chance(beat + i), 0f) * Vector3.forward, 0.24f + 0.14f * Chance(beat + i * 3f), 0.12f, last);
            Spike(Up(at, 0.04f), Vector3.up, 0.42f + 0.10f * Chance(beat + 5f), 0.15f, last);
            if (_motes.Rand() < _dt * 7f) _motes.Emit(Mote.Spark, Up(at, 0.1f), Vector3.up * _motes.Rand(0.8f, 1.8f) + _motes.Around(0.5f) * 0.5f, 0.06f, 0.22f, SparkViolet, 3f);
        }

        /// <summary>The way back, shown before it strikes: thin, already whole.</summary>
        void DrawRecallThread(int id, Vector3 from, Vector3 to)
        {
            if (Planar2(to - from).magnitude < 0.1f) return;
            Chain(null, from, to, Planar(to - from), 0.45f, id * 1.31f + 0.7f, false);
            _strokes.Lay(0f, _strokes.Length, 1f, 0.9f, 0.3f, 0.3f);
            Ground(null, from, to, 0.25f);
        }

        void RecallStrikes(int id, Vector3 from, Vector3 to)
        {
            var d = Planar(to - from); float long_ = Planar2(to - from).magnitude;
            Fires(from, d, 1.15f);
            Sweep((from + to) * 0.5f, d, LineLight * 1.9f, 2.4f, 0.26f, long_); // the whole lane lights the walls
            for (float s = 1.3f; s < long_ - 0.9f; s += 1.5f)
            {   // the street splits under it
                var p = from + d * s; Rubble(false, Up(p, 0.05f), d * 0.5f, 4, 3.2f, 0.12f, p.y); Blow(Up(p, 0.1f), Vector3.up * 0.5f, 2, 0.45f, Billow(0.5f), 0.4f);
            }
            ref var z = ref Add(Fx.ZigzagEnd, to, d, 0.70f, 1.45f); z.Data = new Vector4(from.x, from.y, from.z, id * 1.31f + 0.7f); z.Extra = 3f; // the whole line, without a star
            Play(ref z);
            Discharge(to, d, 1.05f);
        }
    }
}
