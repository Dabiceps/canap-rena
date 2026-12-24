using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Réacteur: a short jet of the same fire as the ball, that leaves the back of the one who flies and stops at the true reach of the damage.</summary>
    public sealed partial class MagicView
    {
        readonly float[] _jetOn = new float[8], _jetAge = new float[8], _jetLong = new float[8], _jetHalf = new float[8];
        readonly Vector3[] _jetWay = new Vector3[8], _jetFeet = new Vector3[8];

        void DrawJets()
        {
            for (int i = 0; i < _world.Players.Count; i++)
            {
                var p = _world.Players[i]; var j = _world.JetOf(p.Id);
                if (j == null) DrawJet(p.Id, p.Position, Vector3.forward, 0f, 0f, false);
                else DrawJet(p.Id, j.Position, j.Jet, j.Length, j.HalfWidth, !j.Ending || Mathf.Repeat(_time, 0.16f) > 0.07f); // it coughs before it dies
            }
        }

        /// <summary><paramref name="back"/> = the way the fire goes, away from the flight.</summary>
        void DrawJet(int id, Vector3 feet, Vector3 back, float reach, float half, bool on)
        {
            int i = id & 7;
            if (on) { _jetAge[i] = _jetOn[i] > 0f ? _jetAge[i] + _dt : 0f; _jetOn[i] = 1f; _jetWay[i] = Planar(back); _jetLong[i] = reach; _jetHalf[i] = half; _jetFeet[i] = feet; }
            else if ((_jetOn[i] -= _dt / 0.12f) <= 0f) { _jetOn[i] = 0f; return; }
            float strong = _jetOn[i], from = 0.28f, L = (_jetLong[i] - from) * strong, w = Mathf.Clamp(_jetHalf[i], 0.35f, 0.6f);
            if (L < 0.2f) return;
            var d = _jetWay[i]; var mouth = Up(_jetFeet[i], 0.72f) + d * from; var mid = mouth + d * (L * 0.5f);
            FireGlow(_jetFeet[i] + d * (from + L * 0.45f), 1.5f, 0.9f * strong);
            _pool.Lamp(mouth + d * 0.6f, FireLamp, 6f * strong, 3.5f);
            _pool.Draw(Look.Fire, mid, FacingFrom(mid, d), new Vector3(L + 0.1f, 2f * w + 0.7f, 1f), 4, new Vector4(7f, _time + i * 0.37f, _jetAge[i] + 0.02f, 1f), new Vector4(1f, L, w), Vector4.zero, new Vector4(d.x, 0f, d.z, 0f));
            if (_motes.Rand() < _dt * 24f * strong) _motes.Emit(Mote.FireDrop, mouth + d * (L * _motes.Rand(0.4f, 0.9f)) + _motes.Around(1f) * 0.15f, d * _motes.Rand(2f, 5f) + _motes.Around(1f) * 0.6f, 0.11f, _motes.Rand(0.14f, 0.28f), Ember, 2.1f, 0f, 2f);
        }
    }
}
