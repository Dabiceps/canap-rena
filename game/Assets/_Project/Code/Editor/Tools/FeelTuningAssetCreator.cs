using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Menu CanapRena/Create FeelTuning asset: writes Assets/_Project/Resources/FeelTuning.asset with the defaults of the code
    /// (the asset is optional: without it the game uses the same defaults). The type is found by name so this assembly
    /// needs no reference to the presentation assembly.
    /// </summary>
    public static class FeelTuningAssetCreator
    {
        const string Path = "Assets/_Project/Resources/FeelTuning.asset";
        const string TypeName = "CanapRena.Presentation.FeelTuning";

        [MenuItem("CanapRena/Create FeelTuning asset")]
        public static void Create()
        {
            if (File.Exists(Path)) { Debug.Log($"[FeelTuning] {Path} already exists, left untouched."); return; }
            Type type = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = asm.GetType(TypeName);
                if (type != null) break;
            }
            if (type == null) { Debug.LogError($"[FeelTuning] type {TypeName} not found (compile errors?)."); return; }
            Directory.CreateDirectory("Assets/_Project/Resources");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance(type), Path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FeelTuning] created {Path}.");
        }
    }
}
