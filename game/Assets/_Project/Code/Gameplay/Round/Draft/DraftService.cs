using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Pure, deterministic draw of the cards offered between two rounds.
    /// <see cref="Draw"/>: weights from OfferWeighting (rarity offerWeight, synergy rules, fusion parents, max level = 0).
    /// <see cref="RollRarity(ulong, RarityBand)"/> + <see cref="DrawInSlots"/> (the match): one rarity is rolled per round, shared by all players and all slots, from a band of weights
    /// per round (RoundTuning.rarityBands), then an augmentation of that rarity is picked with OfferWeighting; an empty rarity falls back
    /// to the tier below (then above). Excluded: rarities listed in <c>excludedRarityIds</c>, malus rarities, weight 0.
    /// No duplicate in a draw. Same candidates, loadout and seed: same cards. Reuses its buffers.
    /// </summary>
    public sealed class DraftService
    {
        public const int CardCount = 3;

        readonly List<AugmentationDefinition> _pool = new List<AugmentationDefinition>(32);
        readonly List<float> _weights = new List<float>(32);
        readonly List<RarityDefinition> _extras = new List<RarityDefinition>(4);
        readonly List<string> _slotScratch = new List<string>(8);

        /// <summary>Fills <paramref name="result"/> (cleared first) with up to <see cref="CardCount"/> cards.</summary>
        public void Draw(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout, ulong seed,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, List<AugmentationDefinition> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            BuildPool(candidates, loadout, excludedRarityIds, rules, null);
            var rng = new DraftRandom(seed);
            while (result.Count < CardCount && _pool.Count > 0)
            {
                int pick = PickWeighted(ref rng, null);
                result.Add(_pool[pick]);
                RemoveAt(pick);
            }
        }

        /// <summary>
        /// Draws <paramref name="count"/> cards by rarity, rolling the rarity of each slot with this player's own seed. Kept for callers
        /// without shared rarities; the match uses <see cref="RollRarity(ulong, RarityBand)"/> once per round, then <see cref="DrawInSlots"/> per player.
        /// <paramref name="band"/> gives the rarity weights (null = no weighted roll), <paramref name="tiers"/> the rarity ids from low to high
        /// (fallback order), <paramref name="guaranteedRarityId"/> forces the rarity of the first card, <paramref name="avoid"/> are never offered.
        /// </summary>
        public void DrawByRarity(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout, ulong seed,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, List<AugmentationDefinition> result,
            int count, RarityBand band, IReadOnlyList<string> tiers, string guaranteedRarityId = null,
            IReadOnlyList<AugmentationDefinition> avoid = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            _slotScratch.Clear();
            var rng = new DraftRandom(seed);
            RollSlots(ref rng, candidates, excludedRarityIds, count, band, tiers, guaranteedRarityId, _slotScratch);
            DrawInSlots(candidates, loadout, rng.NextULong(), excludedRarityIds, rules, result, _slotScratch, tiers, avoid);
        }

        /// <summary>The single rarity of a round, from the weights of the band only (a fusion is never the rarity of a round). Null without band.</summary>
        public static string RollRarity(ulong seed, RarityBand band, string excludedRarityId = null)
        {
            if (band == null || band.weights == null) return null;
            double total = 0.0;
            for (int i = 0; i < band.weights.Length; i++)
                if (band.weights[i] != null && !string.Equals(band.weights[i].rarityId, excludedRarityId, StringComparison.Ordinal)) total += band.weights[i].weight;
            if (total <= 0.0) return null;
            double roll = new DraftRandom(seed).NextDouble() * total;
            string last = null;
            for (int i = 0; i < band.weights.Length; i++)
            {
                var w = band.weights[i];
                if (w == null || w.weight <= 0f || string.Equals(w.rarityId, excludedRarityId, StringComparison.Ordinal)) continue;
                last = w.rarityId;
                roll -= w.weight;
                if (roll < 0.0) break;
            }
            return last;
        }

        /// <summary>
        /// Rolls the rarity of <paramref name="count"/> card slots from the band, with a seed that depends on no player: every player
        /// of the round gets the same list. <paramref name="guaranteedRarityId"/> forces slot 0. A rarity of the candidates that is in neither the
        /// band nor the tiers (fusion) is rolled at its offerWeight. Entries can be null (nothing to roll).
        /// </summary>
        public void RollSlotRarities(IReadOnlyList<AugmentationDefinition> candidates, IReadOnlyList<string> excludedRarityIds, ulong seed,
            int count, RarityBand band, IReadOnlyList<string> tiers, string guaranteedRarityId, List<string> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            var rng = new DraftRandom(seed);
            RollSlots(ref rng, candidates, excludedRarityIds, count, band, tiers, guaranteedRarityId, result);
        }

        void RollSlots(ref DraftRandom rng, IReadOnlyList<AugmentationDefinition> candidates, IReadOnlyList<string> excludedRarityIds,
            int count, RarityBand band, IReadOnlyList<string> tiers, string guaranteedRarityId, List<string> result)
        {
            result.Clear();
            _extras.Clear();
            if (candidates != null)
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (c == null || c.rarity == null || c.rarity.isMalus || c.rarity.offerWeight <= 0f || IsExcluded(c.rarity.id, excludedRarityIds)) continue;
                    if (InBand(band, c.rarity.id) || IndexOf(tiers, c.rarity.id) >= 0 || _extras.Contains(c.rarity)) continue;
                    _extras.Add(c.rarity);
                }
            for (int n = 0; n < count; n++)
                result.Add(n == 0 && !string.IsNullOrEmpty(guaranteedRarityId) ? guaranteedRarityId : RollRarity(ref rng, band));
        }

        /// <summary>
        /// Draws one card per entry of <paramref name="slotRarities"/>, in that rarity (empty: the tier below, then above). No duplicate,
        /// nothing from <paramref name="avoid"/>. The augmentation drawn depends on <paramref name="seed"/> and the loadout (per player).
        /// </summary>
        public void DrawInSlots(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout, ulong seed,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, List<AugmentationDefinition> result,
            IReadOnlyList<string> slotRarities, IReadOnlyList<string> tiers, IReadOnlyList<AugmentationDefinition> avoid = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            BuildPool(candidates, loadout, excludedRarityIds, rules, avoid);
            var rng = new DraftRandom(seed);
            int count = slotRarities != null ? slotRarities.Count : 0;
            for (int n = 0; n < count && _pool.Count > 0; n++)
            {
                int pick = PickInRarity(ref rng, slotRarities[n], tiers);
                if (pick < 0) pick = PickFresh(ref rng, null);
                result.Add(_pool[pick]);
                RemoveAt(pick);
            }
        }

        /// <summary>Optional: a card for which this returns false is not offered (weapon cards depend on the weapon in hand).</summary>
        public System.Func<AugmentationDefinition, bool> Eligibility;

        /// <summary>Optional: true for a card this player was never offered. At each rank the draw takes a new card first, and a seen one only when no new one is left at that rank.</summary>
        public System.Func<AugmentationDefinition, bool> IsNew;

        void BuildPool(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, IReadOnlyList<AugmentationDefinition> avoid)
        {
            _pool.Clear();
            _weights.Clear();
            if (candidates == null) return;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c == null || c.rarity == null || c.rarity.isMalus || IsExcluded(c.rarity.id, excludedRarityIds) || Contains(avoid, c)) continue;
                if (Eligibility != null && !Eligibility(c)) continue;
                float w = OfferWeighting.ComputeWeight(c, loadout, rules);
                if (w <= 0f) continue;
                _pool.Add(c);
                _weights.Add(w);
            }
        }

        // Rarity roll: the band's weights (a tier the band does not list has weight 0), plus the rarities collected in _extras
        // (in neither the band nor the tiers: fusion) at their offerWeight.
        string RollRarity(ref DraftRandom rng, RarityBand band)
        {
            double total = 0.0;
            if (band != null && band.weights != null)
                for (int i = 0; i < band.weights.Length; i++)
                    if (band.weights[i] != null) total += band.weights[i].weight;
            for (int i = 0; i < _extras.Count; i++) total += _extras[i].offerWeight;
            if (total <= 0.0) return null;
            double roll = rng.NextDouble() * total;
            if (band != null && band.weights != null)
                for (int i = 0; i < band.weights.Length; i++)
                {
                    var w = band.weights[i];
                    if (w == null) continue;
                    roll -= w.weight;
                    if (roll < 0.0) return w.rarityId;
                }
            for (int i = 0; i < _extras.Count; i++)
            {
                roll -= _extras[i].offerWeight;
                if (roll < 0.0) return _extras[i].id;
            }
            return _extras.Count > 0 ? _extras[_extras.Count - 1].id : null;
        }

        // Pick in the wanted rarity, else the tier below, ... then the tiers above. -1 = nothing.
        int PickInRarity(ref DraftRandom rng, string rarityId, IReadOnlyList<string> tiers)
        {
            int pick = PickFresh(ref rng, rarityId);
            if (pick >= 0 || tiers == null) return pick;
            int at = IndexOf(tiers, rarityId);
            if (at < 0) return -1;
            for (int t = at - 1; t >= 0 && pick < 0; t--) pick = PickFresh(ref rng, tiers[t]);
            for (int t = at + 1; t < tiers.Count && pick < 0; t++) pick = PickFresh(ref rng, tiers[t]);
            return pick;
        }

        // A card never offered to this player first; the same rank again only when nothing new is left in it.
        int PickFresh(ref DraftRandom rng, string rarityId)
        {
            if (IsNew != null)
            {
                int fresh = PickWeighted(ref rng, rarityId, true);
                if (fresh >= 0) return fresh;
            }
            return PickWeighted(ref rng, rarityId);
        }

        // Weighted pick among the pool entries of a rarity (null = whole pool). -1 if there is none. newOnly: only the cards IsNew accepts.
        int PickWeighted(ref DraftRandom rng, string rarityId, bool newOnly = false)
        {
            double total = 0.0;
            for (int i = 0; i < _pool.Count; i++)
                if ((rarityId == null || string.Equals(_pool[i].rarity.id, rarityId, StringComparison.Ordinal)) && (!newOnly || IsNew(_pool[i]))) total += _weights[i];
            if (total <= 0.0) return -1;
            double roll = rng.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (rarityId != null && !string.Equals(_pool[i].rarity.id, rarityId, StringComparison.Ordinal)) continue;
                if (newOnly && !IsNew(_pool[i])) continue;
                last = i;
                roll -= _weights[i];
                if (roll < 0.0) return i;
            }
            return last;
        }

        void RemoveAt(int index)
        {
            _pool.RemoveAt(index);
            _weights.RemoveAt(index);
        }

        static bool InBand(RarityBand band, string rarityId)
        {
            if (band == null || band.weights == null) return false;
            for (int i = 0; i < band.weights.Length; i++)
                if (band.weights[i] != null && string.Equals(band.weights[i].rarityId, rarityId, StringComparison.Ordinal)) return true;
            return false;
        }

        static int IndexOf(IReadOnlyList<string> list, string id)
        {
            if (list == null) return -1;
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], id, StringComparison.Ordinal)) return i;
            return -1;
        }

        static bool Contains(IReadOnlyList<AugmentationDefinition> list, AugmentationDefinition item)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (ReferenceEquals(list[i], item)) return true;
            return false;
        }

        static bool IsExcluded(string rarityId, IReadOnlyList<string> excluded)
        {
            if (excluded == null) return false;
            for (int i = 0; i < excluded.Count; i++)
                if (string.Equals(excluded[i], rarityId, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
