using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match.Lobby;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match
{
    /// <summary>
    /// The mouse in the choice screens of a match: draft cards, "Sur quoi ?" and the crown vote. It acts for the keyboard-and-mouse player
    /// only (the player no pad is bound to): it can never pick the card of someone else. Hovering lights the card (the same focus the pads use),
    /// a click takes it, the right button goes back, the hint line is clickable ("Relancer", "Retour"). While a screen is open its clicks
    /// are the screen's and never the fight's (<see cref="CanapRena.Core.MouseGate"/>).
    /// </summary>
    public sealed partial class MatchHost
    {
        RoundPhase _mousePhase = RoundPhase.Active;
        int _mouseFocus = -1;
        int _mouseVoteFocus = -1;

        // Called every frame with the phase: the screens that take the mouse are the draft and the vote.
        void MouseScreen(RoundPhase phase)
        {
            bool screen = phase == RoundPhase.Draft || phase == RoundPhase.Vote;
            if (phase != _mousePhase)
            {
                _mousePhase = phase;
                _mouseFocus = _mouseVoteFocus = -1;
                if (screen) MenuPointer.Arm(); // a click that was meant for the fight does not choose a card
            }
            MenuPointer.ApplyCursor(screen && _keyboardPlayerId >= 0);
            if (_hud != null && _keyboardPlayerId >= 0 && screen)
                _hud.SetPlayerFamily(_keyboardPlayerId, MenuPointer.Active ? InputFamily.Mouse : InputFamily.Keyboard);
        }

        void ReadDraftMouse()
        {
            if (_keyboardPlayerId < 0 || _hud == null) return;
            int id = _keyboardPlayerId;
            if (!MenuPointer.Active)
            {
                if (_mouseFocus >= 0) { _mouseFocus = -1; _hud.SetDraftFocus(id, -1); }
                _hud.SetPortHover(id, -1);
                return;
            }
            if (MenuPointer.Pressed || MenuPointer.RightPressed) MenuPointer.Consume();
            var draft = _round.GetDraft(id);
            if (draft == null) return;
            var pos = MenuPointer.Position;
            if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot)
            {
                bool over = _hud.DraftPortAt(id, pos, out var carrier);
                _hud.SetPortHover(id, over ? MatchHud.PortIndexOf(carrier) : -1);
                if (MenuPointer.RightClick || (MenuPointer.Click && _hud.DraftHintAt(id, pos) == 0))
                {
                    if (Choose(id, ChoiceKind.Cancel)) UiCue.Raise(Cue.Back);
                    return;
                }
                if (!MenuPointer.Click || !over) return;
                if (Choose(id, ChoiceKind.Carrier, (int)carrier)) { UiCue.Raise(Cue.Place); return; }
                _hud.ShowRefusal(id, carrier);
                UiCue.Raise(Cue.Refused);
                return;
            }
            _hud.SetPortHover(id, -1);
            if (draft.HasChosen) return;
            bool kitOffers = draft.Step == DraftStep.Weapon || draft.Step == DraftStep.Spell;
            int count = kitOffers ? draft.Offers.Count : draft.Cards.Count;
            if (count == 0) return;
            int card = _hud.DraftCardAt(id, pos);
            if (card >= count) card = -1;
            if (MenuPointer.Moved && card >= 0 && card != _mouseFocus)
            {
                _mouseFocus = card;
                _hud.SetDraftFocus(id, card);
                UiCue.Raise(Cue.Aim);
            }
            if (!MenuPointer.Click) return;
            if (card >= 0)
            {
                if (!Choose(id, ChoiceKind.Offer, card)) return;
                UiCue.Raise(Cue.Choose);
                _mouseFocus = -1;
                _hud.SetDraftFocus(id, -1);
            }
            else if (draft.Step == DraftStep.Card && _round.RerollsLeft(id) > 0 && _hud.DraftHintAt(id, pos) == 1 && Choose(id, ChoiceKind.Reroll))
                UiCue.Raise(Cue.Aim);
        }

        void ReadVoteMouse(int holder)
        {
            if (_keyboardPlayerId < 0 || _hud == null || _keyboardPlayerId == holder || !MenuPointer.Active) return;
            int id = _keyboardPlayerId;
            if (MenuPointer.Pressed || MenuPointer.RightPressed) MenuPointer.Consume();
            int card = _hud.VoteCardAt(MenuPointer.Position);
            if (card >= _round.VoteCards.Count) card = -1;
            if (MenuPointer.Moved && card >= 0 && card != _mouseVoteFocus)
            {
                _mouseVoteFocus = card;
                _hud.SetVoteCursor(id, card);
                UiCue.Raise(Cue.Aim);
            }
            if (MenuPointer.Click && card >= 0) HumanVote(id, card);
        }
    }
}
