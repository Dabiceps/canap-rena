using CanapRena.Core.Augmentations;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CanapRena.EditorTools.Tests
{
    public class ToolsTests
    {
        // The 10 GDD §4.6 augmentations marked done for J1.
        static readonly string[] J1Ids =
        {
            "AUG_PROJ_BOUNCE", "AUG_PROJ_EXPLODE", "AUG_PROJ_TRAIL", "AUG_PROJ_SPLIT", "AUG_PROJ_MULTI",
            "AUG_MELEE_WAVE", "AUG_MELEE_BAT", "AUG_DASH_TRAIL", "AUG_ELEM_FIRE", "AUG_ELEM_FROST",
        };

        [Test]
        public void AugmentationData_PassesValidator()
        {
            var report = AugmentationValidator.Validate(AugmentationValidator.DefaultFolder);
            Assert.IsFalse(report.HasErrors, report.ToText());
        }

        [Test]
        public void AugmentationData_ContainsTheTenJ1Augmentations()
        {
            var registry = AugmentationRegistry.Discover();
            foreach (var id in J1Ids) Assert.IsTrue(registry.TryGet(id, out _), "missing " + id);
        }

        // A new ScriptableObject type under Data/ that is not in DiscoveryManifestBuilder.Types would be missing from builds.
        [Test]
        public void Manifest_CoversEveryDataAssetType()
        {
            var missing = new System.Collections.Generic.SortedSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("", new[] { DiscoveryManifestBuilder.DataFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".asset", System.StringComparison.Ordinal)) continue;
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset == null) continue;
                // Tuning assets are referenced by the scene, never discovered by type (Editor.Tools cannot see Gameplay).
                if (asset.GetType().Name == "PlayerTuning" || asset.GetType().Name == "RoundTuning") continue;
                bool listed = false;
                foreach (var t in DiscoveryManifestBuilder.Types) if (t.IsInstanceOfType(asset)) { listed = true; break; }
                if (!listed) missing.Add(asset.GetType().Name + " (" + path + ")");
            }
            Assert.IsEmpty(missing, "Add these types to DiscoveryManifestBuilder.Types: " + string.Join("; ", missing));
        }

        [Test]
        public void Manifest_ListsEveryAugmentation_WithoutAssetDatabaseLookup()
        {
            DiscoveryManifestBuilder.Regenerate(out int count);
            Assert.Greater(count, 0);
            var manifest = AssetDatabase.LoadAssetAtPath<DiscoveryManifest>(DiscoveryManifestBuilder.ManifestPath);
            Assert.IsNotNull(manifest, "manifest asset not generated");

            // Player-side path: manifest only, same call a build makes.
            var found = AssetDiscovery.FindAll<AugmentationDefinition>(manifest);
            var registry = AugmentationRegistry.Build(found);
            Assert.IsEmpty(registry.Errors);
            foreach (var id in J1Ids) Assert.IsTrue(registry.TryGet(id, out _), "manifest misses " + id);

            // Same set as the editor search: nothing added to Data/ can be forgotten.
            Assert.AreEqual(AssetDiscovery.FindAll<AugmentationDefinition>().Count, found.Count);
            Assert.AreEqual(AssetDiscovery.FindAll<ResolutionPhase>().Count, AssetDiscovery.FindAll<ResolutionPhase>(manifest).Count);
        }
    }
}
