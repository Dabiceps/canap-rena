using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>What a player is being asked right now.</summary>
    public enum DraftStep
    {
        /// <summary>Pick one of the offers: a card or a spell (between rounds).</summary>
        Card = 0,
        /// <summary>Start of the match: pick a weapon.</summary>
        Weapon = 1,
        /// <summary>Start of the match: pick the first spell.</summary>
        Spell = 2,
        /// <summary>The card is a transformation: which action takes it (RoundController.ChooseCarrier).</summary>
        Carrier = 3,
        /// <summary>A spell with the four slots full: which one it replaces (ChooseCarrier with a spell carrier).</summary>
        SpellSlot = 4,
        Done = 5,
    }

    /// <summary>One thing on offer: exactly one of the four is set.</summary>
    public readonly struct DraftOffer
    {
        public readonly AugmentationDefinition Card;
        public readonly SpellDefinition Spell;
        public readonly WeaponDefinition Weapon;
        /// <summary>A metamorphosis (rounds 1, 3 and 5): a form for the body, the weapon or a spell.</summary>
        public readonly MorphDefinition Morph;

        public DraftOffer(AugmentationDefinition card) { Card = card; Spell = null; Weapon = null; Morph = null; }
        public DraftOffer(SpellDefinition spell) { Card = null; Spell = spell; Weapon = null; Morph = null; }
        public DraftOffer(WeaponDefinition weapon) { Card = null; Spell = null; Weapon = weapon; Morph = null; }
        public DraftOffer(MorphDefinition morph) { Card = null; Spell = null; Weapon = null; Morph = morph; }

        public string Id => Card != null ? Card.id : Spell != null ? Spell.id : Weapon != null ? Weapon.id : Morph != null ? Morph.Id : null;
    }

    /// <summary>One player's choice during a draft phase. Read by the UI; only RoundController changes it.</summary>
    public sealed class PlayerDraft
    {
        readonly List<AugmentationDefinition> _cards = new List<AugmentationDefinition>(DraftService.CardCount);
        readonly List<DraftOffer> _offers = new List<DraftOffer>(DraftService.CardCount + 1);

        readonly List<CardChange> _changes = new List<CardChange>();

        public int PlayerId { get; internal set; }
        /// <summary>What the meta cards chosen in this draft took and gave, in order. Emptied when the next draft opens.</summary>
        public IReadOnlyList<CardChange> Changes => _changes;
        public DraftStep Step { get; internal set; }
        /// <summary>The offers of a Card, Weapon or Spell step, in screen order.</summary>
        public IReadOnlyList<DraftOffer> Offers => _offers;
        /// <summary>The augmentation of each offer of a Card step; null where the offer is a spell.</summary>
        public IReadOnlyList<AugmentationDefinition> Cards => _cards;
        /// <summary>-1 until chosen.</summary>
        public int ChosenIndex { get; internal set; } = -1;
        public bool HasChosen => ChosenIndex >= 0;
        /// <summary>True when the choice is left to the player (debug keys, UI); false = auto at once.</summary>
        public bool Manual { get; internal set; }
        public AugmentationDefinition Chosen => HasChosen && ChosenIndex < _cards.Count ? _cards[ChosenIndex] : null;

        /// <summary>BUILDS: picks still to make this round, this one included, and the rank of the current one (0 = the first, for a spell the player already has).</summary>
        public int PicksLeft { get; internal set; } = 1;
        public int Pick { get; internal set; }

        /// <summary>Phase time at which the current step began (for its own timeout).</summary>
        internal double StepStart;
        /// <summary>Nothing left to answer.</summary>
        public bool Finished => Step == DraftStep.Done || (Step != DraftStep.Carrier && Step != DraftStep.SpellSlot && _offers.Count == 0 && _cards.Count == 0);

        internal List<AugmentationDefinition> CardList => _cards;
        internal List<DraftOffer> OfferList => _offers;
        internal List<CardChange> ChangeList => _changes;

        internal void Reset(int playerId, bool manual)
        {
            PlayerId = playerId;
            Manual = manual;
            Step = DraftStep.Card;
            StepStart = 0;
            ChosenIndex = -1;
            PicksLeft = 1;
            Pick = 0;
            _cards.Clear();
            _offers.Clear();
            _changes.Clear();
        }
    }
}
