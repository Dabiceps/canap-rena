using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>The kit choices (KIT §2): weapon and first spell at the start, spells among the cards, carrier of a transformation.</summary>
    public sealed partial class RoundController
    {
        const int WeaponSalt = 0x1B873593;
        const int SpellSalt = 0x27D4EB2F;
        const int SpellCardSalt = 0x165667B1;
        const int OpeningOffers = 3;
        const int SpellCardRounds = 4;

        IReadOnlyList<WeaponDefinition> _weapons;
        IReadOnlyList<SpellDefinition> _spellCatalog;

        /// <summary>Enables the weapon and spell choices. Call before StartMatch; empty or null lists skip their choice.</summary>
        public void ConfigureKit(IReadOnlyList<WeaponDefinition> weapons, IReadOnlyList<SpellDefinition> spells)
        {
            _weapons = weapons;
            _spellCatalog = spells;
        }

        /// <summary>Seconds left for the player's current step (0 outside the draft or when done).</summary>
        public float ChoiceTimeLeft(int playerId)
        {
            var draft = Phase == RoundPhase.Draft ? GetDraft(playerId) : null;
            if (draft == null || draft.Finished) return 0f;
            return Math.Max(0f, (float)(draft.StepStart + StepDuration(draft) - _phaseTime));
        }

        float StepDuration(PlayerDraft draft)
            => draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot ? _tuning.carrierTimeout : _tuning.draftTimeout;

        /// <summary>Poses the chosen transformation on a carrier, or puts the chosen spell in that slot. False if not possible there.</summary>
        public bool ChooseCarrier(int playerId, Carrier carrier)
        {
            if (Phase != RoundPhase.Draft) return false;
            var draft = GetDraft(playerId);
            var p = _world.GetPlayer(playerId);
            if (draft == null || p == null || p.IsRemoved) return false;
            if (draft.Step == DraftStep.Carrier)
            {
                if (!p.Kit.Place(draft.Chosen, carrier)) return false;
            }
            else if (draft.Step == DraftStep.SpellSlot)
            {
                if (!Carriers.IsSpell(carrier)) return false;
                p.Kit.SetSpell(Carriers.SpellSlot(carrier), draft.Offers[draft.ChosenIndex].Spell);
            }
            else return false;
            draft.Step = DraftStep.Done;
            Emit(new RoundEvent(RoundEventKind.DraftCarrierChosen, RoundNumber, playerId, cardIndex: (int)carrier,
                augmentationId: draft.Offers[draft.ChosenIndex].Id));
            FinishPick(draft, p);
            return true;
        }

        /// <summary>Back from the carrier question to the offers.</summary>
        public bool CancelCarrier(int playerId)
        {
            var draft = Phase == RoundPhase.Draft ? GetDraft(playerId) : null;
            if (draft == null || (draft.Step != DraftStep.Carrier && draft.Step != DraftStep.SpellSlot)) return false;
            draft.Step = DraftStep.Card;
            draft.ChosenIndex = -1;
            draft.StepStart = _phaseTime;
            return true;
        }

        // ---- Start of the match ----

        /// <summary>True when the match waits on manual weapon / spell choices; the first round then starts when they are made.</summary>
        bool BeginOpeningDraft()
        {
            bool weapons = _weapons != null && _weapons.Count > 0, spells = _spellCatalog != null && _spellCatalog.Count > 0;
            if (!weapons && !spells) return false;
            SetPhase(RoundPhase.Draft);
            _drafts = new PlayerDraft[_ids.Length];
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                var draft = _drafts[i] = new PlayerDraft();
                draft.Reset(id, id < _draftManual.Length && _draftManual[id]);
                var p = _world.GetPlayer(id);
                if (p == null || p.IsRemoved) { draft.Step = DraftStep.Done; continue; }
                if (weapons) OfferWeapons(draft); else OfferSpells(draft);
            }
            Emit(new RoundEvent(RoundEventKind.DraftOpened, RoundNumber));
            bool waiting = false;
            for (int i = 0; i < _ids.Length; i++)
            {
                var draft = _drafts[i];
                var p = _world.GetPlayer(_ids[i]);
                if (draft.Finished) continue;
                if (draft.Manual) { waiting = true; continue; }
                for (int guard = 0; guard < 2 && !draft.Finished; guard++) ChooseKit(draft, p, 0);
            }
            return waiting;
        }

        void OfferWeapons(PlayerDraft draft)
        {
            draft.Step = DraftStep.Weapon;
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ WeaponSalt, RoundNumber, draft.PlayerId));
            var pool = new List<WeaponDefinition>(_weapons);
            while (draft.OfferList.Count < OpeningOffers && pool.Count > 0)
            {
                int pick = rng.NextInt(pool.Count);
                if (pool[pick] != null) draft.OfferList.Add(new DraftOffer(pool[pick]));
                pool.RemoveAt(pick);
            }
        }

        // Three spells of different elements (KIT §2), completed with whatever is left when there are not enough elements.
        void OfferSpells(PlayerDraft draft)
        {
            draft.Step = DraftStep.Spell;
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ SpellSalt, RoundNumber, draft.PlayerId));
            var pool = new List<SpellDefinition>(_spellCatalog);
            var rest = new List<SpellDefinition>();
            while (draft.OfferList.Count < OpeningOffers && pool.Count > 0)
            {
                int pick = rng.NextInt(pool.Count);
                var spell = pool[pick];
                pool.RemoveAt(pick);
                if (spell == null) continue;
                bool sameElement = false;
                for (int i = 0; i < draft.OfferList.Count; i++) sameElement |= draft.OfferList[i].Spell.element == spell.element;
                if (sameElement) rest.Add(spell);
                else draft.OfferList.Add(new DraftOffer(spell));
            }
            for (int i = 0; i < rest.Count && draft.OfferList.Count < OpeningOffers; i++) draft.OfferList.Add(new DraftOffer(rest[i]));
            if (draft.PlayerId >= 0 && draft.PlayerId < _seenSpells.Length)
                for (int i = 0; i < draft.OfferList.Count; i++) _seenSpells[draft.PlayerId].Add(draft.OfferList[i].Spell.id);
        }

        bool ChooseKit(PlayerDraft draft, PlayerSimulation player, int index)
        {
            if (index < 0 || index >= draft.Offers.Count) return false;
            var offer = draft.Offers[index];
            Emit(new RoundEvent(RoundEventKind.DraftCardChosen, RoundNumber, draft.PlayerId, cardIndex: index, augmentationId: offer.Id));
            draft.OfferList.Clear();
            draft.StepStart = _phaseTime;
            if (draft.Step == DraftStep.Weapon)
            {
                player.Kit.SetWeapon(offer.Weapon);
                if (_spellCatalog != null && _spellCatalog.Count > 0) OfferSpells(draft);
                else draft.Step = DraftStep.Done;
            }
            else
            {
                player.Kit.SetSpell(0, offer.Spell);
                draft.Step = DraftStep.Done;
            }
            return true;
        }

        // ---- Spells among the cards ----

        // Mirrors the drawn cards into the offers; during rounds 1-4, while a slot is free, the last one is a new spell.
        void AddSpellOffer(PlayerDraft draft, PlayerSimulation player)
        {
            draft.OfferList.Clear();
            for (int i = 0; i < draft.CardList.Count; i++) draft.OfferList.Add(new DraftOffer(draft.CardList[i]));
            if (_spellCatalog == null || RoundNumber > SpellCardRounds || player.Kit.FreeSpellSlot() < 0 || draft.CardList.Count == 0) return;
            var pool = new List<SpellDefinition>();
            for (int i = 0; i < _spellCatalog.Count; i++)
                if (_spellCatalog[i] != null && !player.Kit.Knows(_spellCatalog[i])) pool.Add(_spellCatalog[i]);
            if (pool.Count == 0) return;
            if (_tuning.freshOffersFirst) // a spell this player was never offered first; a seen one only when no new one is left
            {
                var fresh = new List<SpellDefinition>(pool.Count);
                for (int i = 0; i < pool.Count; i++) if (!HasSeenSpell(draft.PlayerId, pool[i])) fresh.Add(pool[i]);
                if (fresh.Count > 0) pool = fresh;
            }
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ SpellCardSalt, RoundNumber, draft.PlayerId));
            int last = draft.CardList.Count - 1;
            draft.CardList[last] = null;
            draft.OfferList[last] = new DraftOffer(pool[rng.NextInt(pool.Count)]);
        }
    }
}
