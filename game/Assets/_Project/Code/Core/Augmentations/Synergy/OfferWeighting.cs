using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Offer weight of a candidate for a given loadout, from rarity data and synergy rules only.</summary>
    public static class OfferWeighting
    {
        public static float ComputeWeight(AugmentationDefinition candidate, AugmentationLoadout loadout, IReadOnlyList<SynergyRule> rules)
        {
            if (candidate == null || candidate.rarity == null) return 0f;
            var owned = loadout?.Find(candidate);
            if (owned != null && owned.IsMaxLevel) return 0f;
            if (candidate.rarity.requiresFusionParents || candidate.fusionParents.Count > 0)
            {
                if (candidate.fusionParents.Count == 0 || loadout == null) return 0f;
                foreach (var parent in candidate.fusionParents)
                    if (parent == null || !loadout.Owns(parent)) return 0f;
            }

            float weight = candidate.rarity.offerWeight;
            if (rules == null || loadout == null) return weight;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule == null || !candidate.tags.HasAny(rule.boostedTags)) continue;
                if (loadout.CountWithAnyTag(rule.ownedTags) >= rule.minOwnedCount) weight *= rule.weightMultiplier;
            }
            return weight;
        }
    }
}
