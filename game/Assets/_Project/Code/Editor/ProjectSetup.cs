using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CanapRena.EditorTools
{
    // Initial project setup (lead dev). Run: Unity -batchmode -quit -executeMethod CanapRena.EditorTools.ProjectSetup.Run
    public static class ProjectSetup
    {
        const string RenderingDir = "Assets/_Project/Rendering";
        const string BootScene = "Assets/_Project/Scenes/Boot.unity";

        public static void Run()
        {
            SetupUrp();
            SetupPlayer();
            SetupBootScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] done");
        }

        static void SetupUrp()
        {
            var assetPath = RenderingDir + "/URP_Pipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RenderingDir + "/URP_Renderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, assetPath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            var current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void SetupPlayer()
        {
            PlayerSettings.companyName = "CanapRena";
            PlayerSettings.productName = "Canap'Rena";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Input System only (activeInputHandler: 0 = old, 1 = new, 2 = both)
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps.Length > 0)
            {
                var so = new SerializedObject(ps[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null) { prop.intValue = 1; so.ApplyModifiedProperties(); }
            }
        }

        static void SetupBootScene()
        {
            if (!System.IO.File.Exists(BootScene))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, BootScene);
            }
            // IlotTest hosts the matches started from the Boot menus (MenuSession.MatchScene)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true), new EditorBuildSettingsScene("Assets/_Project/Scenes/Dev/IlotTest.unity", true) };
        }
    }
}
