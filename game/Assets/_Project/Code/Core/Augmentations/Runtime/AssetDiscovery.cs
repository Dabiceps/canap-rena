using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Finds every asset of a type without any hand-written list.</summary>
    public static class AssetDiscovery
    {
        public static List<T> FindAll<T>() where T : ScriptableObject
        {
            var result = new List<T>();
#if UNITY_EDITOR
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) result.Add(asset);
            }
#else
            // Player builds: assets must be packed by a build step (see docs/tech/AJOUTER_UNE_AUGMENTATION.md).
            result.AddRange(Resources.LoadAll<T>(string.Empty));
#endif
            return result;
        }
    }
}
