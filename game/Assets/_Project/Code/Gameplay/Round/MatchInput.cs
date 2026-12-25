namespace CanapRena.Gameplay
{
    /// <summary>What a player answers on a choice screen. A new screen adds a value here, never a network message. Never renumber.</summary>
    public enum ChoiceKind : byte
    {
        None = 0,
        /// <summary>Index = the offer (weapon, spell, card).</summary>
        Offer = 1,
        /// <summary>Index = (int)Carrier that takes the card or the spell.</summary>
        Carrier = 2,
        /// <summary>Back from the carrier question to the offers.</summary>
        Cancel = 3,
        Reroll = 4,
        /// <summary>Index = the card voted for.</summary>
        Vote = 5,
    }

    public struct ChoiceCommand
    {
        public ChoiceKind Kind;
        public byte Index;

        public ChoiceCommand(ChoiceKind kind, int index = 0) { Kind = kind; Index = (byte)index; }
    }

    /// <summary>Everything one player can do to a match during one fixed step: the fight and the choices. Nothing else may change a match online.</summary>
    public struct MatchInput
    {
        public PlayerCommand Command;
        public ChoiceCommand Choice;
        /// <summary>The player is gone for good (computer left the session): the match removes it at this step.</summary>
        public bool Left;
    }

    public sealed partial class RoundController
    {
        /// <summary>Would Apply accept it now? Changes nothing: online, the answer of the screen comes before the choice counts.</summary>
        public bool CanApply(int playerId, ChoiceCommand choice)
        {
            var p = _world.GetPlayer(playerId);
            if (p == null || p.IsRemoved) return false;
            if (choice.Kind == ChoiceKind.Vote)
                return Phase == RoundPhase.Vote && !_voteResolved && playerId != CrownHolder && choice.Index < _voteCards.Count && GetVoteOf(playerId) != choice.Index;
            var draft = Phase == RoundPhase.Draft ? GetDraft(playerId) : null;
            if (draft == null) return false;
            bool kit = draft.Step == DraftStep.Weapon || draft.Step == DraftStep.Spell;
            bool place = draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot;
            switch (choice.Kind)
            {
                case ChoiceKind.Offer: return kit ? choice.Index < draft.Offers.Count : !draft.HasChosen && choice.Index < draft.Cards.Count;
                case ChoiceKind.Reroll: return draft.Step == DraftStep.Card && !draft.HasChosen && draft.Cards.Count > 0 && RerollsLeft(playerId) > 0;
                case ChoiceKind.Cancel: return place;
                case ChoiceKind.Carrier:
                    var carrier = (Core.Augmentations.Carrier)choice.Index;
                    return draft.Step == DraftStep.Carrier ? p.Kit.CanPlace(draft.Chosen, carrier) : place && Core.Augmentations.Carriers.IsSpell(carrier);
                default: return false;
            }
        }

        /// <summary>Applies the choice of a player. False when the match refuses it (wrong moment, already chosen, no place).</summary>
        public bool Apply(int playerId, ChoiceCommand choice)
        {
            switch (choice.Kind)
            {
                case ChoiceKind.Offer: return ChooseDraftCard(playerId, choice.Index);
                case ChoiceKind.Carrier: return ChooseCarrier(playerId, (Core.Augmentations.Carrier)choice.Index);
                case ChoiceKind.Cancel: return CancelCarrier(playerId);
                case ChoiceKind.Reroll: return TryReroll(playerId);
                case ChoiceKind.Vote:
                    int before = GetVoteOf(playerId);
                    CastVote(playerId, choice.Index);
                    return GetVoteOf(playerId) != before;
                default: return false;
            }
        }
    }
}
