using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>Draft state of one player: the offered cards and the choice made (or not).</summary>
    public sealed class PlayerDraft
    {
        readonly List<AugmentationDefinition> _cards = new List<AugmentationDefinition>(DraftService.CardCount);

        public int PlayerId { get; internal set; }
        public IReadOnlyList<AugmentationDefinition> Cards => _cards;
        /// <summary>-1 until chosen.</summary>
        public int ChosenIndex { get; internal set; } = -1;
        public bool HasChosen => ChosenIndex >= 0;
        /// <summary>True when the choice is left to the player (debug keys, UI); false = auto at once.</summary>
        public bool Manual { get; internal set; }
        public AugmentationDefinition Chosen => HasChosen ? _cards[ChosenIndex] : null;

        internal List<AugmentationDefinition> CardList => _cards;

        internal void Reset(int playerId, bool manual)
        {
            PlayerId = playerId;
            Manual = manual;
            ChosenIndex = -1;
            _cards.Clear();
        }
    }
}
