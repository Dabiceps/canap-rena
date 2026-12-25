using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Tests only: plays an effect of the second set without the rules, to look at it closely.</summary>
    public sealed partial class MagicView
    {
        float _staged = -1f;

        /// <summary><paramref name="t"/> = seconds since it began. To be called from <see cref="Staged"/>, every image.</summary>
        public void Stage(string what, Vector3 at, Vector3 d, float t, List<Vector3> path)
        {
            bool Now(float when) => _staged < when && t >= when; // the first image after that instant
            if (t < _staged) _staged = -1f;
            switch (what)
            {
                case "miroir": case "miroir-face": if (t < 2.4f) DrawMirror(900, at, d, 3f, 2.4f - t, t < 0.6f ? 4 : t < 1f ? 3 : t < 1.4f ? 2 : 1, 4); break;
                case "reacteur": DrawJet(7, at + d * (Mathf.Min(t, 0.6f) * 6f), -d, 2.5f, 0.5f, t < 0.6f); if (Now(0.6f)) JetLands(at + d * 3.6f); break;
                case "retour":
                    if (Now(0f)) RecallPlanted(at);
                    if (t < 0.8f) DrawRecallSpark(900, at, 2f);
                    else if (t < 0.95f) { DrawRecallSpark(900, at, 2f); DrawRecallThread(900, at + d * 6f, at); }
                    if (Now(0.95f)) RecallStrikes(900, at + d * 6f, at);
                    break;
                case "poudre":
                    if (t < 1.6f) { float all = 0f; for (int i = 1; i < path.Count; i++) all += (path[i] - path[i - 1]).magnitude; DrawPowder(900, path, t > 0.5f, t > 0.5f && (t - 0.5f) * 18f < all, Mathf.Max(0f, all - (t - 0.5f) * 18f), all, 0f, all); }
                    if (Now(0.75f)) PowderLoop(path, 5, path.Count - 1);
                    break;
                default: StageLot3(what, at, d, t, Now); break;
            }
            _staged = t;
        }
    }
}
