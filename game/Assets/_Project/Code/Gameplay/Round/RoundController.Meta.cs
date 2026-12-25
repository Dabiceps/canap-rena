using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The rarity of the round (one for everybody, all offers and all picks) and the cards that play with rarities. A meta card acts when it
    /// is chosen and is not kept. It never touches the weapon, a spell or a malus, never gives another meta card nor a weapon change, and
    /// never puts a card where it already is. All its randomness comes from the match seed.
    /// </summary>
    public sealed partial class RoundController
    {
        const int MetaSalt = 0x52DCE729;
        const int Engraved = 1; // ranks in RoundTuning.rarityTiers: 0 Griffonnée, 1 Gravée, 2 Interdite
        const int Forbidden = 2;

        /// <summary>A card and the action that holds it (None = the whole player).</summary>
        readonly struct Held
        {
            public readonly AugmentationDefinition Card;
            public readonly Carrier Carrier;
            public Held(AugmentationDefinition card, Carrier carrier) { Card = card; Carrier = carrier; }
        }

        bool _topRaritySeen;                                    // the guaranteed rarity already came out in this match
        bool _lastRoundWasTop;                                  // the previous round was the top rarity: not twice in a row
        List<Held>[] _heldAtOpening = Array.Empty<List<Held>>(); // by index in _ids, frozen when the draft opens: Plagiat does not depend on who chooses first
        double _metaHoldUntil;
        readonly List<Held> _fits = new List<Held>(64);
        readonly List<AugmentationDefinition> _fitCards = new List<AugmentationDefinition>(64);

        /// <summary>Rarity id shared by every player for the current (or last) draft; null before the first one (the weapon and spell choice has none).</summary>
        public string RoundRarityId { get; private set; }

        /// <summary>Seconds the draft stays open so that a human player can read what their meta card did (0 = no wait).</summary>
        public float MetaHoldLeft => Phase == RoundPhase.Draft ? Math.Max(0f, (float)(_metaHoldUntil - _phaseTime)) : 0f;

        void ResetRarities()
        {
            RoundRarityId = null;
            _topRaritySeen = false;
            _lastRoundWasTop = false;
            _metaHoldUntil = 0;
            ResetSeen();
        }

        // One roll per draft, seeded by the match and the round only. At the guarantee round the top rarity is forced if it has not come out yet.
        void RollRoundRarity()
        {
            string top = _tuning.prismaticRarityId;
            bool guarantee = _tuning.prismaticRound > 0 && !string.IsNullOrEmpty(top) && !_topRaritySeen && RoundNumber >= _tuning.prismaticRound;
            // Never two Interdite rounds in a row (the guarantee cannot clash: it only fires while none has come out).
            RoundRarityId = guarantee ? top
                : DraftService.RollRarity(DraftRandom.Derive(_draftSeed ^ SharedRaritySalt, RoundNumber, -1), _tuning.BandFor(RoundNumber),
                    _lastRoundWasTop ? top : null);
            _lastRoundWasTop = !string.IsNullOrEmpty(top) && RoundRarityId == top;
            if (_lastRoundWasTop) _topRaritySeen = true;
        }

        /// <summary>What a pick may offer: a card that can go somewhere, and a meta card only if it would do something.</summary>
        bool CanOffer(PlayerDraft draft, PlayerSimulation p, AugmentationDefinition card)
        {
            if (!p.Kit.IsOfferable(card, RoundNumber)) return false;
            if (card.meta != MetaCardKind.None) return MetaWouldAct(p, card.meta);
            return !card.transformation || p.Kit.FirstFree(card) != Carrier.None;
        }

        // ---- What a player holds, what they can receive ----

        static bool IsPlainCard(AugmentationDefinition c)
            => c != null && c.rarity != null && !c.rarity.isMalus && !c.rarity.requiresFusionParents && c.fusionParents.Count == 0
               && c.meta == MetaCardKind.None && string.IsNullOrEmpty(c.grantsWeaponId);

        static void CollectHeld(PlayerSimulation p, List<Held> into)
        {
            into.Clear();
            for (int c = 0; c < Carriers.Count; c++)
            {
                var instances = p.Kit.Loadout((Carrier)c)?.Instances;
                if (instances == null) continue;
                for (int i = 0; i < instances.Count; i++)
                    if (!instances[i].IsTemporary && IsPlainCard(instances[i].Definition)) into.Add(new Held(instances[i].Definition, (Carrier)c));
            }
        }

        // True when the card would be new there and acts there. freed = a card about to leave (its place counts as empty).
        static bool Fits(PlayerSimulation p, AugmentationDefinition card, Carrier carrier, Held freed = default)
        {
            if (carrier == Carrier.None) return !card.transformation && !p.Loadout.Owns(card);
            if (!card.transformation || p.Kit.Loadout(carrier)?.Find(card) != null) return false;
            if (p.Kit.CanPlace(card, carrier)) return true;
            // Dash and parry have few places: the kind of carrier is their only other condition.
            return freed.Card != null && freed.Carrier == carrier && !Carriers.IsSpell(carrier) && (card.accepts & Carriers.MaskOf(carrier)) != 0;
        }

        bool IsReceivable(PlayerSimulation p, AugmentationDefinition c)
            => IsPlainCard(c) && c.rarity.offerWeight > 0f && (_tuning.draftExcludedRarityIds == null || Array.IndexOf(_tuning.draftExcludedRarityIds, c.rarity.id) < 0) && p.Kit.IsOfferable(c, RoundNumber);

        // Fills _fits (every card of that rank with every place it can go) and _fitCards (the distinct cards).
        void CollectFits(PlayerSimulation p, int tier, Func<Carrier, bool> where, List<AugmentationDefinition> avoid, Held freed = default)
        {
            _fits.Clear();
            _fitCards.Clear();
            if (_draftCandidates == null) return;
            for (int i = 0; i < _draftCandidates.Count; i++)
            {
                var card = _draftCandidates[i];
                if (!IsReceivable(p, card) || IndexOfTier(card.rarity.id) != tier || (avoid != null && avoid.Contains(card))) continue;
                bool any = false;
                for (int c = 0; c < Carriers.Count; c++)
                {
                    if ((where != null && !where((Carrier)c)) || !Fits(p, card, (Carrier)c, freed)) continue;
                    _fits.Add(new Held(card, (Carrier)c));
                    any = true;
                }
                if (any) _fitCards.Add(card);
            }
        }

        // A card at equal odds, then one of its places at equal odds. False = nothing fits.
        bool PickFit(ref DraftRandom rng, PlayerSimulation p, int tier, Func<Carrier, bool> where, List<AugmentationDefinition> avoid, out Held pick)
        {
            pick = default;
            CollectFits(p, tier, where, avoid);
            if (_fitCards.Count == 0) return false;
            var card = _fitCards[rng.NextInt(_fitCards.Count)];
            int places = 0;
            for (int i = 0; i < _fits.Count; i++) if (_fits[i].Card == card) places++;
            int nth = rng.NextInt(places);
            for (int i = 0; i < _fits.Count; i++)
                if (_fits[i].Card == card && nth-- == 0) { pick = _fits[i]; return true; }
            return false;
        }

        // The players with the most rounds won, when this player is not alone at the top. Their cards are the ones held when the draft opened.
        void CollectCopies(PlayerSimulation p, List<(Held held, int from)> into)
        {
            into.Clear();
            int best = 0;
            for (int i = 0; i < _ids.Length; i++)
            {
                var other = _world.GetPlayer(_ids[i]);
                if (other != null && !other.IsRemoved) best = Math.Max(best, _scores[_ids[i]]);
            }
            for (int i = 0; i < _ids.Length && i < _heldAtOpening.Length; i++)
            {
                var other = _world.GetPlayer(_ids[i]);
                if (_ids[i] == p.Id || other == null || other.IsRemoved || _scores[_ids[i]] != best) continue;
                foreach (var held in _heldAtOpening[i])
                    if (IsReceivable(p, held.Card) && FitsSomewhere(p, held.Card)) into.Add((held, _ids[i]));
            }
        }

        static bool FitsSomewhere(PlayerSimulation p, AugmentationDefinition card)
        {
            for (int c = 0; c < Carriers.Count; c++) if (Fits(p, card, (Carrier)c)) return true;
            return false;
        }

        void FreezeHeldCards()
        {
            if (_heldAtOpening.Length != _ids.Length)
            {
                _heldAtOpening = new List<Held>[_ids.Length];
                for (int i = 0; i < _heldAtOpening.Length; i++) _heldAtOpening[i] = new List<Held>(16);
            }
            for (int i = 0; i < _ids.Length; i++)
            {
                _heldAtOpening[i].Clear();
                var p = _world.GetPlayer(_ids[i]);
                if (p != null && !p.IsRemoved) CollectHeld(p, _heldAtOpening[i]);
            }
        }

        // ---- The seven cards ----

        /// <summary>False = the card would change nothing for this player now: it is not offered.</summary>
        bool MetaWouldAct(PlayerSimulation p, MetaCardKind kind)
        {
            var held = new List<Held>(16);
            switch (kind)
            {
                case MetaCardKind.RoughDraft:
                    CollectFits(p, Engraved, null, null);
                    return _fitCards.Count > 0;
                case MetaCardKind.BlackMarket:
                    CollectFits(p, Forbidden, null, null);
                    return _fitCards.Count > 0;
                case MetaCardKind.TwoQuills:
                    CollectFits(p, Forbidden, null, null);
                    return _fitCards.Count > 1;
                case MetaCardKind.Erasure:
                    CollectHeld(p, held);
                    for (int i = 0; i < held.Count; i++) if (CanErase(p, held[i])) return true;
                    return false;
                case MetaCardKind.Rewrite:
                    CollectHeld(p, held);
                    for (int i = 0; i < held.Count; i++)
                    {
                        if (IndexOfTier(held[i].Card.rarity.id) != 0) continue;
                        CollectFits(p, Engraved, null, null, held[i]);
                        if (_fitCards.Count > 0) return true;
                    }
                    return false;
                case MetaCardKind.BlankPage:
                    CollectHeld(p, held);
                    for (int i = 0; i < held.Count; i++) if (Carriers.IsSpell(held[i].Carrier) && IndexOfTier(held[i].Card.rarity.id) >= 0) return true;
                    return false;
                case MetaCardKind.Plagiarism:
                    var copies = new List<(Held held, int from)>();
                    CollectCopies(p, copies);
                    return copies.Count > 0;
                default:
                    return false;
            }
        }

        // Rature takes a card only if two others of its rank can come instead. The two must not fight for the single place it frees.
        bool CanErase(PlayerSimulation p, Held held)
        {
            int tier = IndexOfTier(held.Card.rarity.id);
            if (tier < 0) return false;
            var avoid = new List<AugmentationDefinition> { held.Card };
            CollectFits(p, tier, null, avoid);
            if (_fitCards.Count > 1) return true;
            int without = _fitCards.Count;
            CollectFits(p, tier, null, avoid, held);
            return without == 1 && _fitCards.Count > 1;
        }

        void ApplyMeta(PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source)
        {
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ MetaSalt, RoundNumber * 16 + draft.Pick, p.Id));
            int before = draft.ChangeList.Count;
            var held = new List<Held>(16);
            CollectHeld(p, held);
            switch (source.meta)
            {
                case MetaCardKind.RoughDraft:
                    ReceiveRandom(ref rng, draft, p, source, Engraved, null, null);
                    break;
                case MetaCardKind.Erasure:
                    held.RemoveAll(h => !CanErase(p, h));
                    if (held.Count == 0) break;
                    var erased = held[rng.NextInt(held.Count)];
                    int rank = IndexOfTier(erased.Card.rarity.id);
                    var avoid = new List<AugmentationDefinition> { erased.Card };
                    Lose(draft, p, source, erased);
                    for (int n = 0; n < 2; n++) ReceiveRandom(ref rng, draft, p, source, rank, null, avoid);
                    break;
                case MetaCardKind.BlackMarket:
                    held.RemoveAll(h => IndexOfTier(h.Card.rarity.id) != Engraved);
                    if (held.Count > 0) Lose(draft, p, source, held[rng.NextInt(held.Count)]);
                    ReceiveRandom(ref rng, draft, p, source, Forbidden, null, null);
                    break;
                case MetaCardKind.Plagiarism:
                    Plagiarize(ref rng, draft, p, source);
                    break;
                case MetaCardKind.Rewrite:
                    Rewrite(ref rng, draft, p, source, held);
                    break;
                case MetaCardKind.BlankPage:
                    BlankPage(ref rng, draft, p, source, held);
                    break;
                case MetaCardKind.TwoQuills:
                    var given = new List<AugmentationDefinition>();
                    var first = Carrier.None;
                    for (int n = 0; n < 2; n++)
                    {
                        var taken = first;
                        if (ReceiveRandom(ref rng, draft, p, source, Forbidden, c => Carriers.IsSpell(c) && c != taken, given)
                            || ReceiveRandom(ref rng, draft, p, source, Forbidden, Carriers.IsSpell, given)
                            || ReceiveRandom(ref rng, draft, p, source, Forbidden, null, given))
                            first = draft.ChangeList[draft.ChangeList.Count - 1].Carrier;
                    }
                    break;
            }
            if (draft.Manual && draft.ChangeList.Count > before) _metaHoldUntil = Math.Max(_metaHoldUntil, _phaseTime + _tuning.metaResultHold);
        }

        void Plagiarize(ref DraftRandom rng, PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source)
        {
            var copies = new List<(Held held, int from)>();
            CollectCopies(p, copies);
            if (copies.Count == 0) return;
            var (copied, from) = copies[rng.NextInt(copies.Count)];
            if (Fits(p, copied.Card, copied.Carrier)) { Gain(draft, p, source, copied, from); return; } // the same action as the leader
            var places = new List<Carrier>();
            for (int c = 0; c < Carriers.Count; c++) if (Fits(p, copied.Card, (Carrier)c)) places.Add((Carrier)c);
            Gain(draft, p, source, new Held(copied.Card, places[rng.NextInt(places.Count)]), from);
        }

        // Each Griffonnée gives its place to a Gravée: on the same action if one fits, else elsewhere. With nothing left to give, it stays.
        void Rewrite(ref DraftRandom rng, PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source, List<Held> held)
        {
            var given = new List<AugmentationDefinition>();
            foreach (var old in held)
            {
                if (IndexOfTier(old.Card.rarity.id) != 0) continue;
                CollectFits(p, Engraved, null, null, old);
                if (_fitCards.Count == 0) continue;
                Lose(draft, p, source, old);
                var here = old.Carrier;
                if (!ReceiveRandom(ref rng, draft, p, source, Engraved, c => c == here, given)
                    && !ReceiveRandom(ref rng, draft, p, source, Engraved, null, given))
                    ReceiveRandom(ref rng, draft, p, source, Engraved, null, null);
            }
        }

        // As many cards as were lost, each one rank higher (an Interdite gives another Interdite), on the spell of the lost card if possible.
        // When that rank runs out, the ranks below complete; an erased card comes back only when nothing else is left.
        void BlankPage(ref DraftRandom rng, PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source, List<Held> held)
        {
            held.RemoveAll(h => !Carriers.IsSpell(h.Carrier) || IndexOfTier(h.Card.rarity.id) < 0);
            var erased = new List<AugmentationDefinition>();
            foreach (var old in held)
            {
                Lose(draft, p, source, old);
                erased.Add(old.Card);
            }
            int top = _tuning.rarityTiers.Length - 1;
            foreach (var old in held)
            {
                int wanted = Math.Min(IndexOfTier(old.Card.rarity.id) + 1, top);
                var here = old.Carrier;
                bool done = false;
                for (int pass = 0; pass < 2 && !done; pass++)
                    for (int tier = wanted; tier >= 0 && !done; tier--)
                        done = ReceiveRandom(ref rng, draft, p, source, tier, c => c == here, pass == 0 ? erased : null, track: false)
                               || ReceiveRandom(ref rng, draft, p, source, tier, Carriers.IsSpell, pass == 0 ? erased : null, track: false);
            }
        }

        // given: cards not to give; the one received is added to it when track is true.
        bool ReceiveRandom(ref DraftRandom rng, PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source, int tier,
            Func<Carrier, bool> where, List<AugmentationDefinition> given, bool track = true)
        {
            if (!PickFit(ref rng, p, tier, where, given, out var pick)) return false;
            Gain(draft, p, source, pick, -1);
            if (track) given?.Add(pick.Card);
            return true;
        }

        void Gain(PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source, Held held, int from)
        {
            if (held.Carrier == Carrier.None) p.Loadout.Acquire(held.Card);
            else p.Kit.Place(held.Card, held.Carrier);
            Report(draft, new CardChange(true, held.Card, held.Carrier, source, draft.Pick, from));
        }

        void Lose(PlayerDraft draft, PlayerSimulation p, AugmentationDefinition source, Held held)
        {
            p.Kit.Loadout(held.Carrier).Remove(held.Card);
            Report(draft, new CardChange(false, held.Card, held.Carrier, source, draft.Pick));
        }

        void Report(PlayerDraft draft, CardChange change)
        {
            draft.ChangeList.Add(change);
            Emit(new RoundEvent(RoundEventKind.CardChanged, RoundNumber, draft.PlayerId, cardIndex: (int)change.Carrier,
                augmentationId: change.Card.id, otherId: change.FromPlayerId, amount: change.Gained ? 1 : 0));
        }
    }
}
