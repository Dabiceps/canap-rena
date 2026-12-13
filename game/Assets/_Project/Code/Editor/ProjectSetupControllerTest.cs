using CanapRena.Gameplay;
using CanapRena.Input;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanapRena.EditorTools
{
    // Builds the controller test scene (lead dev, J1 step 2-integration).
    // Run: Unity -batchmode -executeMethod CanapRena.EditorTools.ProjectSetupControllerTest.Run
    public static class ProjectSetupControllerTest
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/ControllerTest.unity";
        const string TuningPath = "Assets/_Project/Data/Gameplay/PLAYER_TUNING_DEFAULT.asset";
        const float FloorSize = 12f;

        [MenuItem("CanapRena/Dev/Build ControllerTest scene")]
        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes/Dev");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            if (tuning == null) Debug.LogError("[ProjectSetupControllerTest] missing " + TuningPath);

            // Light
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Fixed iso camera
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(-11f, 13f, -11f);
            cam.transform.rotation = Quaternion.Euler(40f, 45f, 0f);
            cam.fieldOfView = 50f;

            // Flat floor, top at y = 0, void around
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(FloorSize, 1f, FloorSize);

            new GameObject(nameof(GameplayWorldHost)).AddComponent<GameplayWorldHost>();

            var player = CreateAgent("Player", new Vector3(-2f, 0f, 0f), tuning);
            player.AddComponent<PlayerInputSource>();
            CreateAgent("Target", new Vector3(2f, 0f, 0f), tuning);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetupControllerTest] saved " + ScenePath);
        }

        // Agent position = feet; the body cube is offset up.
        static GameObject CreateAgent(string name, Vector3 feet, PlayerTuning tuning)
        {
            var root = new GameObject(name);
            root.transform.position = feet;
            var agent = root.AddComponent<PlayerAgent>();
            var so = new SerializedObject(agent);
            so.FindProperty("tuning").objectReferenceValue = tuning;
            so.ApplyModifiedPropertiesWithoutUndo();

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            return root;
        }
    }
}
