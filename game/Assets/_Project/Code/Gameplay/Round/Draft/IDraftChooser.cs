using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>Auto-choice strategy of a draft (timeout, bots, demo mode). Returns an index in the offered cards.</summary>
    public interface IDraftChooser
    {
        int Choose(int playerId, IReadOnlyList<AugmentationDefinition> cards, int round);
    }

    /// <summary>Default strategy: the first card.</summary>
    public sealed class FirstCardChooser : IDraftChooser
    {
        public int Choose(int playerId, IReadOnlyList<AugmentationDefinition> cards, int round) => 0;
    }

    /// <summary>Seeded random pick, for the demo mode: same seed, same choices.</summary>
    public sealed class SeededRandomDraftChooser : IDraftChooser
    {
        readonly int _seed;

        public SeededRandomDraftChooser(int seed) { _seed = seed; }

        public int Choose(int playerId, IReadOnlyList<AugmentationDefinition> cards, int round)
        {
            if (cards == null || cards.Count == 0) return -1;
            var rng = new DraftRandom(DraftRandom.Derive(_seed ^ 0x5bd1e995, round, playerId));
            return rng.NextInt(cards.Count);
        }
    }
}
