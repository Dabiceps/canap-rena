using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// The roguelite layer (ROGUELITE.md): the law and families of the match, and the metamorphoses offered after rounds 1, 3 and 5,
    /// one offer per free place (body, weapon, spell), exclusive between players. When too few forms are coded to fill an offer, the
    /// rest is normal cards: the draft never blocks.
    /// </summary>
    public sealed partial class RoundController
    {
        const int MorphSalt = 0x68E31DA4;
        /// <summary>The rounds after which a metamorphosis is offered (1-based): the 1st, 3rd and 5th.</summary>
        public static readonly int[] MorphRounds = { 1, 3, 5 };
        /// <summary>Share of the normal cards that stay in a match (the other half is out).</summary>
        public const float CardShare = 0.5f;

        MatchRules _rules = MatchRules.Open;
        bool _rulesPending;
        IReadOnlyList<AugmentationDefinition> _allCandidates;
        IReadOnlyList<SpellDefinition> _allSpells;
        IReadOnlyList<MorphDefinition> _morphs;
        List<MorphDefinition>[] _morphPlan = Array.Empty<List<MorphDefinition>>();   // by player id: forms offered this draft

        public MatchRules Rules => _rules;

        /// <summary>Law and families of the match. Call after ConfigureDraft / ConfigureKit and before StartMatch; the cards and spells outside the draw are filtered out then.</summary>
        public void ConfigureRules(MatchRules rules)
        {
            _rules = rules ?? MatchRules.Open;
            _rulesPending = true;
        }

        /// <summary>Changes the law alone, at once (try mode, tests): the families and the cards stay.</summary>
        public void SetLaw(LawKind law)
        {
            _rules = _rules.WithLaw(law);
            _world.Rules = _rules;
        }

        /// <summary>The forms the draft may offer. Null or empty = no metamorphosis in this match.</summary>
        public void ConfigureMorphs(IReadOnlyList<MorphDefinition> morphs) => _morphs = morphs;

        public static bool IsMorphRound(int round) => Array.IndexOf(MorphRounds, round) >= 0;

        // Called by StartMatch: the families and the half of the cards of the draw replace the full lists (the full ones are kept for the next match).
        void ApplyRules()
        {
            _world.Rules = _rules;
            if (!_rulesPending) return;
            if (_allCandidates == null) _allCandidates = _draftCandidates;
            if (_allSpells == null) _allSpells = _spellCatalog;
            if (_allCandidates != null) _draftCandidates = _rules.FilterCards(_allCandidates);
            if (_allSpells != null)
            {
                var spells = new List<SpellDefinition>(_allSpells.Count);
                for (int i = 0; i < _allSpells.Count; i++) if (_rules.AllowsSpell(_allSpells[i])) spells.Add(_allSpells[i]);
                _spellCatalog = spells;
            }
        }

        // Who may be offered what, once per draft: one form per free place, never a form somebody has or another player is offered now.
        // The player who is served first turns with the rounds, so nobody always gets the pick of a small lot.
        void PlanMorphOffers()
        {
            if (_morphPlan.Length != _ids.Length)
            {
                _morphPlan = new List<MorphDefinition>[_ids.Length];
                for (int i = 0; i < _morphPlan.Length; i++) _morphPlan[i] = new List<MorphDefinition>(3);
            }
            for (int i = 0; i < _morphPlan.Length; i++) _morphPlan[i].Clear();
            if (_morphs == null || _morphs.Count == 0 || !IsMorphRound(RoundNumber)) return;
            var used = new HashSet<MorphKind>();
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p == null) continue;
                for (int s = 0; s < 3; s++) { var kind = p.Kit.Morph((MorphSlot)s); if (kind != MorphKind.None) used.Add(kind); }
            }
            int n = _ids.Length, first = n == 0 ? 0 : (Array.IndexOf(MorphRounds, RoundNumber) + RoundNumber) % n;
            var pool = new List<MorphDefinition>(8);
            for (int k = 0; k < n; k++)
            {
                int i = (first + k) % n;
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved) continue;
                for (int s = 0; s < 3; s++)
                {
                    if (!p.Kit.IsMorphSlotFree((MorphSlot)s)) continue;
                    pool.Clear();
                    for (int m = 0; m < _morphs.Count; m++)
                        if (_morphs[m] != null && (int)_morphs[m].Slot == s && !used.Contains(_morphs[m].Kind)) pool.Add(_morphs[m]);
                    if (pool.Count == 0) continue;
                    var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ MorphSalt, RoundNumber, _ids[i] * 4 + s));
                    var pick = pool[rng.NextInt(pool.Count)];
                    used.Add(pick.Kind);
                    _morphPlan[i].Add(pick);
                }
            }
        }

        // The offer of a card round: the forms planned for this player replace the last cards (no spell then); with none planned, the usual spell offer.
        void AddKitOffers(PlayerDraft draft, PlayerSimulation player)
        {
            int index = Array.IndexOf(_ids, player.Id);
            var plan = index >= 0 && index < _morphPlan.Length ? _morphPlan[index] : null;
            if (plan == null || plan.Count == 0 || draft.CardList.Count == 0) { AddSpellOffer(draft, player); return; }
            draft.OfferList.Clear();
            for (int i = 0; i < draft.CardList.Count; i++) draft.OfferList.Add(new DraftOffer(draft.CardList[i]));
            int morphs = Math.Min(plan.Count, draft.CardList.Count);
            for (int k = 0; k < morphs; k++)
            {
                int at = draft.CardList.Count - 1 - k;
                draft.CardList[at] = null;
                draft.OfferList[at] = new DraftOffer(plan[k]);
            }
        }
    }
}
