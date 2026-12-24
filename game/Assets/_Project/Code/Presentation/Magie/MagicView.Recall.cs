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
            for (int i = 0; i < all.Count; i++) { Follow(Thing.Recall, all[i].Id, all[i].Spark, Vector3.forward, out _); DrawRecallSpark(all[i].Id, all[i].Spark, all[i].Remaining); }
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
            var d = Planar(to - from);
            ref var z = ref Add(Fx.ZigzagEnd, to, d, 0.55f, 1.25f); z.Data = new Vector4(from.x, from.y, from.z, id * 1.31f + 0.7f); z.Extra = 3f; // the whole line, without a star
            Play(ref z);
            Discharge(to, d, 1f);
        }
    }
}
