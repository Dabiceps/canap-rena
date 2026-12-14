using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Keeps Resources/CanapRenaManifest.asset in sync with Data/ (tools-dev, J1 pass 4).
    /// Regenerated on data import and before every player build; the file is written only when its content changes.
    /// </summary>
    public static class DiscoveryManifestBuilder
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string ManifestPath = "Assets/_Project/Resources/" + DiscoveryManifest.ResourceName + ".asset";

        // Every type read through AssetDiscovery.FindAll (or referenced by those assets).
        public static readonly Type[] Types =
        {
            typeof(AugmentationDefinition), typeof(FamilyDefinition), typeof(RarityDefinition),
            typeof(ResolutionPhase), typeof(SynergyRule),
        };

        [MenuItem("CanapRena/Tools/Regenerate discovery manifest")]
        public static void Regenerate() => Regenerate(out _);

        /// <summary>Returns true if the manifest asset was (re)written. <paramref name="count"/> = assets listed.</summary>
        public static bool Regenerate(out int count)
        {
            var found = new List<ScriptableObject>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in Types)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:" + type.Name, new[] { DataFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!seen.Add(path)) continue;
                    var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                    if (asset != null && type.IsInstanceOfType(asset)) found.Add(asset);
                }
            }
            found.Sort((a, b) => string.CompareOrdinal(AssetDatabase.GetAssetPath(a), AssetDatabase.GetAssetPath(b)));
            count = found.Count;

            var manifest = AssetDatabase.LoadAssetAtPath<DiscoveryManifest>(ManifestPath);
            if (manifest != null && SameContent(manifest.assets, found)) return false;

            if (manifest == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ManifestPath));
                manifest = ScriptableObject.CreateInstance<DiscoveryManifest>();
                manifest.assets = found;
                AssetDatabase.CreateAsset(manifest, ManifestPath);
            }
            else
            {
                manifest.assets = found;
                EditorUtility.SetDirty(manifest);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[DiscoveryManifest] " + count + " data assets listed in " + ManifestPath);
            return true;
        }

        static bool SameContent(List<ScriptableObject> a, List<ScriptableObject> b)
        {
            if (a == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Before every player build: no stale manifest, no manual step.</summary>
        sealed class PreBuild : IPreprocessBuildWithReport
        {
            public int callbackOrder => -1000;
            public void OnPreprocessBuild(BuildReport report) => Regenerate(out _);
        }

        /// <summary>On import: any change under Data/ (outside the manifest itself) schedules a regeneration.</summary>
        sealed class DataWatcher : AssetPostprocessor
        {
            static bool _scheduled;

            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (_scheduled) return;
                if (!Touches(imported) && !Touches(deleted) && !Touches(moved) && !Touches(movedFrom)) return;
                _scheduled = true;
                EditorApplication.delayCall += () =>
                {
                    _scheduled = false;
                    Regenerate(out _);
                };
            }

            static bool Touches(string[] paths)
            {
                for (int i = 0; i < paths.Length; i++)
                    if (paths[i].StartsWith(DataFolder + "/", StringComparison.Ordinal) && paths[i].EndsWith(".asset", StringComparison.Ordinal))
                        return true;
                return false;
            }
        }
    }
}
