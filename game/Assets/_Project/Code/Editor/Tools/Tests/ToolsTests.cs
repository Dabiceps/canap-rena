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
