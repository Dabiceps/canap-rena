using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Pure, deterministic draw of the cards offered between two rounds. Weights come from OfferWeighting
    /// (rarity offerWeight, synergy rules, fusion parents, max level = 0), so silver is more frequent than gold.
    /// Excluded: rarities listed in <c>excludedRarityIds</c> (prismatic in J1), malus rarities, weight 0.
    /// No duplicate in a draw. Same candidates, loadout and seed: same cards. Reuses its buffers.
    /// </summary>
    public sealed class DraftService
    {
        public const int CardCount = 3;

        readonly List<AugmentationDefinition> _pool = new List<AugmentationDefinition>(32);
        readonly List<float> _weights = new List<float>(32);

        /// <summary>Fills <paramref name="result"/> (cleared first) with up to <see cref="CardCount"/> cards.</summary>
        public void Draw(IReadOnlyList<AugmentationDefinition> candidates, AugmentationLoadout loadout, ulong seed,
            IReadOnlyList<string> excludedRarityIds, IReadOnlyList<SynergyRule> rules, List<AugmentationDefinition> result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            result.Clear();
            if (candidates == null) return;
            _pool.Clear();
            _weights.Clear();
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c == null || c.rarity == null || c.rarity.isMalus || IsExcluded(c.rarity.id, excludedRarityIds)) continue;
                float w = OfferWeighting.ComputeWeight(c, loadout, rules);
                if (w <= 0f) continue;
                _pool.Add(c);
                _weights.Add(w);
            }
            var rng = new DraftRandom(seed);
            while (result.Count < CardCount && _pool.Count > 0)
            {
                double total = 0.0;
                for (int i = 0; i < _weights.Count; i++) total += _weights[i];
                double roll = rng.NextDouble() * total;
                int pick = _pool.Count - 1;
                for (int i = 0; i < _weights.Count; i++)
                {
                    roll -= _weights[i];
                    if (roll < 0.0) { pick = i; break; }
                }
                result.Add(_pool[pick]);
                _pool.RemoveAt(pick);
                _weights.RemoveAt(pick);
            }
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
