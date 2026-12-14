using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;

namespace CanapRena.Match.Demo
{
    /// <summary>
    /// Draft chooser of the -demo mode: among the offered cards, prefers one that nobody has picked yet in this match
    /// (so all augmentations get a chance to trigger); otherwise falls back to the seeded random pick. Deterministic.
    /// </summary>
    public sealed class DemoDraftChooser : IDraftChooser
    {
        readonly SeededRandomDraftChooser _fallback;
        readonly HashSet<string> _picked = new HashSet<string>();

        public DemoDraftChooser(int seed) { _fallback = new SeededRandomDraftChooser(seed); }

        public int Choose(int playerId, IReadOnlyList<AugmentationDefinition> cards, int round)
        {
            if (cards == null || cards.Count == 0) return -1;
            int fresh = -1;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] == null || _picked.Contains(cards[i].id)) continue;
                fresh = i;
                break;
            }
            int index = fresh >= 0 ? fresh : _fallback.Choose(playerId, cards, round);
            if (index >= 0 && index < cards.Count && cards[index] != null) _picked.Add(cards[index].id);
            return index;
        }
    }
}
