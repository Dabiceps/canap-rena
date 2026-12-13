using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanapRena.EditorTools
{
    // Builds the L'Îlot test scene from Data/Maps/ILOT.json (lead dev, J1 pass 2).
    // Run: Unity -batchmode -executeMethod CanapRena.EditorTools.ProjectSetupIlotTest.Run
    public static class ProjectSetupIlotTest
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";
        const string MapPath = "Assets/_Project/Data/Maps/ILOT.json";
        const string TuningPath = "Assets/_Project/Data/Gameplay/PLAYER_TUNING_DEFAULT.asset";
        const float CameraDistance = 24f;
        const float CameraFov = 50f;
        const int PlayerSlot = 0;
        const int TargetSlot = 1;

        [MenuItem("CanapRena/Dev/Build IlotTest scene")]
        public static void Run()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (json == null) { Debug.LogError("[ProjectSetupIlotTest] missing " + MapPath); return; }
            var map = ArenaMap.Parse(json.text);
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            if (tuning == null) Debug.LogError("[ProjectSetupIlotTest] missing " + TuningPath);

            System.IO.Directory.CreateDirectory("Assets/_Project/Scenes/Dev");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Arena centred on the world origin.
            var origin = new Vector3(-map.Width * 0.5f, 0f, -map.Depth * 0.5f);
            var arena = ArenaBuilder.Build(map, origin);

            // Fixed iso camera from the map (yaw 45 = camera on the -X,-Z side), looking at the arena centre.
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            var rot = Quaternion.Euler(map.CameraPitchDegrees, map.CameraYawDegrees, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = new Vector3(0f, 0.5f, 0f) - rot * Vector3.forward * CameraDistance;
            cam.fieldOfView = CameraFov;

            new GameObject(nameof(GameplayWorldHost)).AddComponent<GameplayWorldHost>();

            var player = CreateAgent("Player", arena.SpawnsBySlot[PlayerSlot], tuning);
            player.AddComponent<PlayerInputSource>();
            CreateAgent("Target", arena.SpawnsBySlot[TargetSlot], tuning);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetupIlotTest] saved " + ScenePath);
        }

        // Same agent as ControllerTest: root = feet, body cube offset up.
        static GameObject CreateAgent(string name, Transform spawn, PlayerTuning tuning)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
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
