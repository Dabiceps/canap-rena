using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Pure, deterministic draw of the cards offered between two rounds.
    /// <see cref="Draw"/>: weights from OfferWeighting (rarity offerWeight, synergy rules, fusion parents, max level = 0).
    /// <see cref="DrawByRarity"/> (the match): the rarity of each card is rolled first from a band of weights per round
    /// (RoundTuning.rarityBands), then an augmentation of that rarity is picked with OfferWeighting; an empty rarity falls back
    /// to the tier below (then above). Excluded: rarities listed in <c>excludedRarityIds</c>, malus rarities, weight 0.
    /// No duplicate in a draw. Same candidates, loadout and seed: same cards. Reuses its buffers.
    /// </summary>
    public sealed class DraftService
    {
        public const int CardCount = 3;

        readonly List<AugmentationDefinition> _pool = new List<AugmentationDefinition>(32);
        readonly List<float> _weights = new List<float>(32);
        readonly List<RarityDefinition> _extras = new List<RarityDefinition>(4);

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
        /// Draws <paramref name="count"/> cards by rarity. <paramref name="band"/> gives the rarity weights (null = no weighted roll: only the rarities
        /// outside <paramref name="tiers"/>, e.g. fusion, are rolled at their offerWeight; with none, the whole pool is drawn by offerWeight), <paramref name="tiers"/> the rarity ids from low to high (fallback order), <paramref name="guaranteedRarityId"/>
        /// forces the rarity of the first card (prismatic round), <paramref name="avoid"/> are never offered (reroll).
        /// </summary>
        public void DrawByRarity(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout, ulong seed,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, List<AugmentationDefinition> result,
            int count, RarityBand band, IReadOnlyList<string> tiers, string guaranteedRarityId = null,
            IReadOnlyList<AugmentationDefinition> avoid = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            BuildPool(candidates, loadout, excludedRarityIds, rules, avoid);
            var rng = new DraftRandom(seed);
            for (int n = 0; n < count && _pool.Count > 0; n++)
            {
                string rarityId = n == 0 && !string.IsNullOrEmpty(guaranteedRarityId) ? guaranteedRarityId : RollRarity(ref rng, band, tiers);
                int pick = PickInRarity(ref rng, rarityId, tiers);
                if (pick < 0) pick = PickWeighted(ref rng, null);
                result.Add(_pool[pick]);
                RemoveAt(pick);
            }
        }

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
                float w = OfferWeighting.ComputeWeight(c, loadout, rules);
                if (w <= 0f) continue;
                _pool.Add(c);
                _weights.Add(w);
            }
        }

        // Rarity roll: the band's weights (a tier the band does not list has weight 0), plus every rarity of the pool that is in
        // neither the band nor the tiers (fusion) at its offerWeight.
        string RollRarity(ref DraftRandom rng, RarityBand band, IReadOnlyList<string> tiers)
        {
            _extras.Clear();
            double total = 0.0;
            if (band != null && band.weights != null)
                for (int i = 0; i < band.weights.Length; i++)
                    if (band.weights[i] != null) total += band.weights[i].weight;
            for (int i = 0; i < _pool.Count; i++)
            {
                var r = _pool[i].rarity;
                if (InBand(band, r.id) || IndexOf(tiers, r.id) >= 0 || _extras.Contains(r)) continue;
                _extras.Add(r);
                total += r.offerWeight;
            }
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
            int pick = PickWeighted(ref rng, rarityId);
            if (pick >= 0 || tiers == null) return pick;
            int at = IndexOf(tiers, rarityId);
            if (at < 0) return -1;
            for (int t = at - 1; t >= 0 && pick < 0; t--) pick = PickWeighted(ref rng, tiers[t]);
            for (int t = at + 1; t < tiers.Count && pick < 0; t++) pick = PickWeighted(ref rng, tiers[t]);
            return pick;
        }

        // Weighted pick among the pool entries of a rarity (null = whole pool). -1 if there is none.
        int PickWeighted(ref DraftRandom rng, string rarityId)
        {
            double total = 0.0;
            for (int i = 0; i < _pool.Count; i++)
                if (rarityId == null || string.Equals(_pool[i].rarity.id, rarityId, StringComparison.Ordinal)) total += _weights[i];
            if (total <= 0.0) return -1;
            double roll = rng.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (rarityId != null && !string.Equals(_pool[i].rarity.id, rarityId, StringComparison.Ordinal)) continue;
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
