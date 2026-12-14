using System.IO;
using CanapRena.Core;
using CanapRena.Level;
using CanapRena.LookTest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.EditorTools
{
    // Builds the LookTest scene (arena of L'Îlot, 4 still placeholder players, game camera, warm key + cold fill)
    // and captures the game camera under look A and look B. Style test, not final rendering.
    // Never run by the dev: the lead dev runs it.
    //   Unity -batchmode -projectPath game -executeMethod CanapRena.EditorTools.LookTestSetup.CreateAndCapture -quit -logFile -
    // (no -nographics: the capture renders with the GPU)
    public static class LookTestSetup
    {
        internal const string ScenePath = "Assets/_Project/Scenes/Dev/LookTest.unity";
        const string MapPath = "Assets/_Project/Data/Maps/ILOT.json";
        const string MaterialFolder = "Assets/_Project/Scenes/Dev/Materials";
        const float CameraDistance = 24f;
        const float CameraFov = 50f;
        const int CaptureWidth = 1920;
        const int CaptureHeight = 1080;

        [MenuItem("Canap'Rena/Look Test/Créer la scène")]
        public static void CreateScene()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (json == null) { Debug.LogError("[LookTestSetup] missing " + MapPath); return; }
            var map = ArenaMap.Parse(json.text);

            Directory.CreateDirectory(MaterialFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm key light, oblique (casts the shadows) + weak cold fill without shadows. Nothing else.
            var key = new GameObject("Key Light (warm)").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color32(0xFF, 0xDC, 0xA8, 0xFF); // #FFC77A desaturated: in linear lighting the pure tint turned the floor orange
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(38f, -55f, 0f);

            var fill = new GameObject("Fill Light (cold)").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color32(0x7A, 0x7C, 0xC8, 0xFF);
            fill.intensity = 0.3f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(30f, 125f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(0x3A, 0x38, 0x52, 0xFF);

            var arena = ArenaBuilder.Build(map, Vector3.zero);
            var centre = new Vector3(map.Width * 0.5f, 0.5f, map.Depth * 0.5f);

            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x14, 0x13, 0x1F, 0xFF); // void
            var rot = Quaternion.Euler(map.CameraPitchDegrees, map.CameraYawDegrees, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = centre - rot * Vector3.forward * CameraDistance;
            cam.fieldOfView = CameraFov;

            // 4 still placeholder players, one per spawn slot, colours read from PlayerPalette.
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = centre;
                Quaternion yaw = Quaternion.identity;
                if (i < arena.SpawnsBySlot.Length && arena.SpawnsBySlot[i] != null)
                {
                    pos = arena.SpawnsBySlot[i].position;
                    yaw = arena.SpawnsBySlot[i].rotation;
                }
                var root = new GameObject("Player" + (i + 1));
                root.transform.SetPositionAndRotation(pos, yaw);
                root.AddComponent<LookTestPlayer>().PlayerId = i;
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                Object.DestroyImmediate(body.GetComponent<Collider>());
                var mat = PlayerMaterial(i);
                if (mat != null) body.GetComponent<Renderer>().sharedMaterial = mat;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[LookTestSetup] saved " + ScenePath);
        }

        [MenuItem("Canap'Rena/Look Test/Capturer A et B")]
        public static void CaptureAB()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[LookTestSetup] leave Play mode first."); return; }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            if (!Application.isBatchMode) EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.LogError("[LookTestSetup] no camera in " + ScenePath); return; }

            string folder = CaptureFolder();

            var go = new GameObject("LookSwitcher_Capture");
            var sw = go.AddComponent<LookSwitcher>();
            try
            {
                foreach (var look in new[] { Look.A, Look.B })
                {
                    sw.SetLook(look);
                    sw.ApplyNow();
                    string file = Path.Combine(folder, look + ".png");
                    Capture(cam, file, CaptureWidth, CaptureHeight);
                    Debug.Log("[LookTestSetup] wrote " + file);
                }
            }
            finally
            {
                sw.SetLook(Look.Default);
                Object.DestroyImmediate(go);
                LookPostFx.Dispose();
                LookMaterials.Clear();
                PaintedTextures.Clear();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // drops every runtime change, nothing is saved
            }
        }

        [MenuItem("Canap'Rena/Look Test/Créer la scène et capturer")]
        public static void CreateAndCapture()
        {
            CreateScene();
            CaptureAB();
        }

        internal static string CaptureFolder()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "art", "lookTest"));
            Directory.CreateDirectory(folder);
            return folder;
        }

        internal static void Capture(Camera cam, string path, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = cam.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render(); // first render warms up shadows and volumes, the second one is kept
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        static Material PlayerMaterial(int index)
        {
            string path = $"{MaterialFolder}/LOOK_Player{index + 1}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            mat = new Material(shader);
            mat.SetColor("_BaseColor", PlayerPalette.Get(index));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
