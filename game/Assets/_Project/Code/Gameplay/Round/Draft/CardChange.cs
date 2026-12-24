using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>One card lost or received because of a meta card. Listed, in order, in <see cref="PlayerDraft.Changes"/>.</summary>
    public readonly struct CardChange
    {
        /// <summary>True = received, false = lost.</summary>
        public readonly bool Gained;
        public readonly AugmentationDefinition Card;
        /// <summary>The action that lost or received it; None = a card of the whole player.</summary>
        public readonly Carrier Carrier;
        /// <summary>The meta card that did it.</summary>
        public readonly AugmentationDefinition Source;
        /// <summary>Which pick of the round (0 or 1).</summary>
        public readonly int Pick;
        /// <summary>Plagiat: the player whose card was copied, otherwise -1.</summary>
        public readonly int FromPlayerId;

        public CardChange(bool gained, AugmentationDefinition card, Carrier carrier, AugmentationDefinition source, int pick, int fromPlayerId = -1)
        {
            Gained = gained;
            Card = card;
            Carrier = carrier;
            Source = source;
            Pick = pick;
            FromPlayerId = fromPlayerId;
        }
    }
}
