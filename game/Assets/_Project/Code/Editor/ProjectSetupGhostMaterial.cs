using System.IO;
using UnityEditor;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Menu CanapRena/Create ghost block material: writes Assets/_Project/Resources/GhostBlock.mat, a real URP Lit material with
    /// the transparent surface keyword enabled. OcclusionFader clones it at runtime, so the transparent shader variant
    /// is kept in player builds (a keyword enabled only by script can be stripped when no asset uses it).
    /// </summary>
    public static class ProjectSetupGhostMaterial
    {
        const string Path = "Assets/_Project/Resources/GhostBlock.mat";

        /// <summary>Batch entry: creates the ghost material and the FeelTuning asset (one Unity launch).</summary>
        public static void CreateAll()
        {
            Create();
            var t = System.Type.GetType("CanapRena.EditorTools.FeelTuningAssetCreator, CanapRena.Editor.Tools");
            if (t == null) { Debug.LogError("[GhostBlock] FeelTuningAssetCreator not found."); return; }
            t.GetMethod("Create").Invoke(null, null);
        }

        [MenuItem("CanapRena/Create ghost block material")]
        public static void Create()
        {
            if (File.Exists(Path)) { Debug.Log($"[GhostBlock] {Path} already exists, left untouched."); return; }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogError("[GhostBlock] URP Lit shader not found."); return; }
            var m = new Material(lit) { name = "GhostBlock" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Directory.CreateDirectory("Assets/_Project/Resources");
            AssetDatabase.CreateAsset(m, Path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GhostBlock] created {Path}.");
        }
    }
}
