using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Level;
using CanapRena.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanapRena.EditorTools
{
    // Builds the test scene of the lantern street (Resources/Maps/RUE.json): 2 scene players (the lobby clones up to 4), MatchHost.
    // The map itself is built at runtime, so the scene never has to be rebuilt when the JSON changes.
    // Run: Unity -batchmode -executeMethod CanapRena.EditorTools.ProjectSetupRueTest.Run
    public static class ProjectSetupRueTest
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";
        const string MapPath = "Assets/_Project/Resources/Maps/RUE.json";
        const string TuningPath = "Assets/_Project/Data/Gameplay/PLAYER_TUNING_DEFAULT.asset";
        static readonly int[] SpawnSlots = { 0, 1, 2, 3 };
        // 2 m for 1 m blocks (validated plate). The simulation already uses a 0.4 m radius and a 1.8 m tall body.
        static readonly Vector3 BodySize = new Vector3(0.9f, 2f, 0.9f);

        [MenuItem("CanapRena/Dev/Build RueTest scene")]
        public static void Run()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            if (json == null || tuning == null) { Debug.LogError("[ProjectSetupRueTest] missing map or player tuning"); return; }
            var map = ArenaMap.Parse(json.text);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            var rot = Quaternion.Euler(map.CameraPitchDegrees, map.CameraYawDegrees, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = new Vector3(map.Width * 0.5f, 1f, map.Depth * 0.5f) - rot * Vector3.forward * 52f;
            cam.fieldOfView = map.CameraFov;
            cam.farClipPlane = 250f;

            new GameObject(nameof(GameplayWorldHost)).AddComponent<GameplayWorldHost>();

            const int count = 2;
            var agents = new PlayerAgent[count];
            for (int i = 0; i < count; i++)
            {
                ArenaSpawn spawn = map.Spawns[0];
                foreach (var s in map.Spawns) if (s.Slot == SpawnSlots[i]) spawn = s;
                var root = ProjectSetupIlotTest.CreateAgent("Player" + (i + 1), map.SpawnPosition(spawn), Quaternion.Euler(0f, spawn.YawDegrees, 0f),
                    tuning, ProjectSetupIlotTest.PlayerColorMaterial(i), BodySize);
                var so = new SerializedObject(root.AddComponent<PlayerInputSource>());
                so.FindProperty("useKeyboardMouse").boolValue = i == 0;
                so.FindProperty("gamepadIndex").intValue = i == 0 ? -2 : 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                agents[i] = root.GetComponent<PlayerAgent>();
            }

            var hso = new SerializedObject(new GameObject(nameof(MatchHost)).AddComponent<MatchHost>());
            hso.FindProperty("mapJson").objectReferenceValue = json;
            hso.FindProperty("roundTuning").objectReferenceValue = ProjectSetupIlotTest.LoadOrCreateRoundTuning();
            var players = hso.FindProperty("players");
            var slots = hso.FindProperty("spawnSlots");
            players.arraySize = count;
            slots.arraySize = SpawnSlots.Length;
            for (int i = 0; i < count; i++) players.GetArrayElementAtIndex(i).objectReferenceValue = agents[i];
            for (int i = 0; i < SpawnSlots.Length; i++) slots.GetArrayElementAtIndex(i).intValue = SpawnSlots[i];
            hso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetupRueTest] saved " + ScenePath);
        }
    }
}
