using System;
using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>All known augmentations, discovered automatically. Sorted by id (ordinal) for deterministic iteration.</summary>
    public sealed class AugmentationRegistry
    {
        readonly List<AugmentationDefinition> _all = new List<AugmentationDefinition>();
        readonly Dictionary<string, AugmentationDefinition> _byId = new Dictionary<string, AugmentationDefinition>(StringComparer.Ordinal);
        readonly List<string> _errors = new List<string>();

        public IReadOnlyList<AugmentationDefinition> All => _all;
        /// <summary>Duplicate or empty ids found while building. Offending assets are skipped.</summary>
        public IReadOnlyList<string> Errors => _errors;

        /// <summary>Finds every augmentation asset. Also invalidates the cached resolution order (phases may have changed).</summary>
        public static AugmentationRegistry Discover()
        {
            ResolutionPhaseService.Invalidate();
            return Build(AssetDiscovery.FindAll<AugmentationDefinition>());
        }

        public static AugmentationRegistry Build(IEnumerable<AugmentationDefinition> definitions)
        {
            var registry = new AugmentationRegistry();
            foreach (var def in definitions)
            {
                if (def == null) continue;
                if (string.IsNullOrEmpty(def.id))
                {
                    registry._errors.Add($"Augmentation '{def.name}' has no id.");
                    continue;
                }
                if (registry._byId.ContainsKey(def.id))
                {
                    registry._errors.Add($"Duplicate augmentation id '{def.id}' ('{def.name}').");
                    continue;
                }
                registry._byId.Add(def.id, def);
                registry._all.Add(def);
            }
            registry._all.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return registry;
        }

        public bool TryGet(string id, out AugmentationDefinition definition) => _byId.TryGetValue(id ?? string.Empty, out definition);

        public IEnumerable<AugmentationDefinition> WithAnyTag(AugTag tags)
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].tags.HasAny(tags)) yield return _all[i];
        }
    }
}
