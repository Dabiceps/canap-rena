using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Tests only: the third set played without its rules. "collet+division+gros" = with the marks of these cards.</summary>
    public sealed partial class MagicView
    {
        readonly List<Vector3> _stageWay = new List<Vector3>();
        /// <summary>Tests: the marks to draw on the staged spell (card ids).</summary>
        public void StageCards(IEnumerable<string> cards) { _stageMarks = 0; foreach (string c in cards) _stageMarks |= BitOf(c); }
        int _stageMarks;
        /// <summary>Tests: size of the staged spell; 0.65 = a child.</summary>
        public float StageScale = 1f;

        void StageLot3(string what, Vector3 at, Vector3 d, float t, System.Func<float, bool> now)
        {
            float k = StageScale; int m = _stageMarks, id = 900 + (int)(k * 10f); var side = Side(d);
            switch (what)
            {
                case "collet": if (t < 1.4f) DrawSnare(id, at + d * 3f, 0.7f * k, Mathf.Clamp01(t / 0.6f), 9f, 0, m); if (now(1.4f)) SnareShuts(id, at + d * 3f, 0.7f * k); break;
                case "caillou":
                {
                    float x = t < 0.7f ? 0f : Mathf.Min(4.2f, (t - 0.7f) * 16f); if (now(0.7f)) SliderStruck(id, at + d * 1.6f, d, true);
                    if (t < 1.3f) DrawSlider(id, at + d * (1.6f + x), d, 0.6f * k, x > 0f && x < 4.2f ? 16f : 0f, 5f, 0, m); if (now(0.965f)) SliderHits(at + d * 5.8f, d, 0.6f * k); break;
                }
                case "vent": if (now(0.05f)) { WindShifts(at, d, 6f * k, 0, m); WindTakes(at + d * 2.4f + side * 1.3f, -side, d, 1f); } break;
                case "sosie": if (t < 1.3f) DrawDouble(id, at + d * 2f, d, 0.4f * k, 4f, 0, m); if (now(1.0f)) DoubleCasts(id, at + d * 2f, d); break;
                case "demenagement":
                {
                    var c = at + d * 2.4f; if (t < 0.25f) DrawChunk(id, c, d, k, 0f, at.y, 0, t / 0.25f, 0, m);
                    else if (t < 1.1f) DrawChunk(id, Up(c, 1.3f * Smooth(0.25f, 0.45f, t)), d, k, 1.3f, at.y, 1, (t - 0.25f) / 2f, 0, m);
                    else if (t < 1.5f) { float u = (t - 1.1f) / 0.4f; DrawChunk(id, Up(c + d * (3.4f * u), 1.3f * (1f - u) + 2.6f * u * (1f - u)), d, k, 1.3f, at.y, 2, u, 0, m); }
                    break; // it lands by itself when it is gone
                }
                case "glisse":
                {
                    float x = Mathf.Min(t, 0.62f) * 10f; var p = at + d * x + side * (0.9f * Mathf.Sin(x * 0.75f)); var w = (d + side * (0.675f * Mathf.Cos(x * 0.75f))).normalized;
                    if (t < 0.62f) DrawSurf(id, p, w, 0.9f * k, 1f, t > 0.35f ? 1 : 0, 0, m); break;
                }
                case "retardataire":
                {
                    if (_stageWay.Count == 0 || now(0f)) { _stageWay.Clear(); for (int i = 0; i <= 40; i++) _stageWay.Add(at + d * (i * 0.16f) + side * (0.9f * Mathf.Sin(i * 0.17f))); }
                    float u = Mathf.Clamp01(t / 1.6f); int n = Mathf.Min(39, (int)(u * 40f)); var q = Vector3.Lerp(_stageWay[n], _stageWay[n + 1], u * 40f - n);
                    if (t < 1.6f) DrawLate(id, q, _stageWay[n + 1] - _stageWay[n], 0.4f * k, _stageWay, n + 1, 0, m); if (now(0.8f)) LateStrikes(id, q, d, 1.8f); break;
                }
                case "roulis": if (t < 2.0f) DrawRoll(id, at, k < 1f ? at + d * 2f : at + d * 3.5f, d, Mathf.Clamp01(Mathf.Min(t / 0.4f, (2.0f - t) / 0.3f)), k < 1f ? 2f : 8f, k < 1f, 0, m); break;
            }
        }
    }
}
