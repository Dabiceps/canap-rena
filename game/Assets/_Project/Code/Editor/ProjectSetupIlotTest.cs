using CanapRena.Gameplay;
using CanapRena.Input;
using CanapRena.Level;
using CanapRena.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanapRena.EditorTools
{
    // Builds the L'Îlot test scene from Resources/Maps/ILOT.json (lead dev, J1 pass 2, round host pass 3):
    // 2 players (keyboard/mouse on spawn 0, first gamepad on spawn 2), MatchHost driving full rounds.
    // Run: Unity -batchmode -executeMethod CanapRena.EditorTools.ProjectSetupIlotTest.Run
    public static class ProjectSetupIlotTest
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";
        const string MapPath = "Assets/_Project/Resources/Maps/ILOT.json";
        const string TuningPath = "Assets/_Project/Data/Gameplay/PLAYER_TUNING_DEFAULT.asset";
        const string RoundTuningPath = "Assets/_Project/Data/Gameplay/ROUND_TUNING_DEFAULT.asset";
        const string MaterialFolder = "Assets/_Project/Scenes/Dev/Materials";
        const float CameraDistance = 24f;
        const float CameraFov = 50f;
        static readonly int[] SpawnSlots = { 0, 2 };
        static readonly Color[] PlayerColors = { new Color(0.95f, 0.35f, 0.25f), new Color(0.25f, 0.55f, 0.95f) };

        [MenuItem("CanapRena/Dev/Build IlotTest scene")]
        public static void Run()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (json == null) { Debug.LogError("[ProjectSetupIlotTest] missing " + MapPath); return; }
            var map = ArenaMap.Parse(json.text);
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            if (tuning == null) Debug.LogError("[ProjectSetupIlotTest] missing " + TuningPath);
            var roundTuning = LoadOrCreateRoundTuning();

            System.IO.Directory.CreateDirectory(MaterialFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Grid corner on the world origin: simulation coordinates = terrain cells (INTEGRATION.md « Terrain »).
            var arena = ArenaBuilder.Build(map, Vector3.zero);
            var centre = new Vector3(map.Width * 0.5f, 0.5f, map.Depth * 0.5f);

            // Fixed iso camera from the map (yaw 45 = camera on the -X,-Z side), looking at the arena centre.
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            var rot = Quaternion.Euler(map.CameraPitchDegrees, map.CameraYawDegrees, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = centre - rot * Vector3.forward * CameraDistance;
            cam.fieldOfView = CameraFov;

            new GameObject(nameof(GameplayWorldHost)).AddComponent<GameplayWorldHost>();

            var agents = new PlayerAgent[SpawnSlots.Length];
            for (int i = 0; i < SpawnSlots.Length; i++)
            {
                var root = CreateAgent("Player" + (i + 1), arena.SpawnsBySlot[SpawnSlots[i]].position, arena.SpawnsBySlot[SpawnSlots[i]].rotation, tuning, PlayerColorMaterial(i), new Vector3(0.8f, 1f, 0.8f));
                var input = root.AddComponent<PlayerInputSource>();
                var so = new SerializedObject(input);
                // Player 1: keyboard/mouse only. Player 2: first gamepad only. Distinct devices.
                so.FindProperty("useKeyboardMouse").boolValue = i == 0;
                so.FindProperty("gamepadIndex").intValue = i == 0 ? -2 : 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                agents[i] = root.GetComponent<PlayerAgent>();
            }

            var host = new GameObject(nameof(MatchHost)).AddComponent<MatchHost>();
            var hso = new SerializedObject(host);
            hso.FindProperty("mapJson").objectReferenceValue = json;
            hso.FindProperty("roundTuning").objectReferenceValue = roundTuning;
            hso.FindProperty("arenaRoot").objectReferenceValue = arena.Root;
            var playersProp = hso.FindProperty("players");
            var slotsProp = hso.FindProperty("spawnSlots");
            playersProp.arraySize = agents.Length;
            slotsProp.arraySize = agents.Length;
            for (int i = 0; i < agents.Length; i++)
            {
                playersProp.GetArrayElementAtIndex(i).objectReferenceValue = agents[i];
                slotsProp.GetArrayElementAtIndex(i).intValue = SpawnSlots[i];
            }
            hso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetupIlotTest] saved " + ScenePath);
        }

        internal static RoundTuning LoadOrCreateRoundTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RoundTuning>(RoundTuningPath);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<RoundTuning>();
            AssetDatabase.CreateAsset(asset, RoundTuningPath);
            return asset;
        }

        internal static Material PlayerColorMaterial(int index)
        {
            string path = $"{MaterialFolder}/DEV_Player{index + 1}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            mat = new Material(shader);
            mat.SetColor("_BaseColor", PlayerColors[index % PlayerColors.Length]);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Same agent as ControllerTest: root = feet, body cube offset up.
        internal static GameObject CreateAgent(string name, Vector3 position, Quaternion rotation, PlayerTuning tuning, Material material, Vector3 bodySize)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            var agent = root.AddComponent<PlayerAgent>();
            var so = new SerializedObject(agent);
            so.FindProperty("tuning").objectReferenceValue = tuning;
            so.ApplyModifiedPropertiesWithoutUndo();

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, bodySize.y * 0.5f, 0f);
            body.transform.localScale = bodySize;
            // The simulation reads the terrain, not physics: the body collider would only confuse raycasts.
            Object.DestroyImmediate(body.GetComponent<Collider>());
            if (material != null) body.GetComponent<Renderer>().sharedMaterial = material;
            return root;
        }
    }
}
