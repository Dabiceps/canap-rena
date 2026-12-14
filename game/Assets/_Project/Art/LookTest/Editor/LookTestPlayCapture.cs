using System.IO;
using System.Text;
using CanapRena.LookTest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanapRena.EditorTools
{
    // Captures A, B, C, D and the floor close-up in Play mode (the URP volumes, hence the post-process, are not applied to an edit-mode camera render)
    // and measures the frame rate of Default, A, B, C and D in the LookTest scene (editor, 4 still placeholders: an indication only).
    // Needs a window (no -batchmode): the editor quits by itself once done.
    //   Unity -projectPath game -executeMethod CanapRena.EditorTools.LookTestPlayCapture.CreateAndCapture
    [InitializeOnLoad]
    public static class LookTestPlayCapture
    {
        const string StateKey = "CanapRena.LookTest.PlayCapture";
        const string QuitKey = "CanapRena.LookTest.PlayCapture.Quit";
        const int WarmFrames = 60;
        const int MeasureFrames = 240;
        const int Width = 1920;
        const int Height = 1080;

        static int _step;
        static LookTestSetup.CameraPose _pose;
        static int _lastFrame = -1;
        static int _counted;
        static int _waited;
        static float _sum;
        static readonly StringBuilder Report = new StringBuilder();

        static LookTestPlayCapture()
        {
            if (SessionState.GetBool(StateKey, false)) EditorApplication.update += Tick;
        }

        [MenuItem("Canap'Rena/Look Test/Capturer tous les looks en jeu (avec post-process)")]
        public static void Capture() => Begin(false);

        /// <summary>Command line entry: creates the scene, captures in Play mode, measures, quits the editor.</summary>
        public static void CreateAndCapture()
        {
            LookTestSetup.CreateScene();
            Begin(true);
        }

        static void Begin(bool quit)
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[LookTestPlayCapture] leave Play mode first."); return; }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LookTestSetup.ScenePath) == null) LookTestSetup.CreateScene();
            EditorSceneManager.OpenScene(LookTestSetup.ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(StateKey, true);
            SessionState.SetBool(QuitKey, quit);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || LookSwitcher.Instance == null) return;
            if (Time.frameCount == _lastFrame) return;
            _lastFrame = Time.frameCount;
            var sw = LookSwitcher.Instance;

            if (_step == 0) // Default
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                if (Wait() && Measure()) Next("Default");
            }
            else if (_step <= LookTestSetup.CaptureLooks.Length) // A, B, C, D
            {
                var look = LookTestSetup.CaptureLooks[_step - 1];
                if (sw.Current != look) { sw.SetLook(look); _waited = 0; }
                if (Wait() && Measure()) { Shoot(look + ".png"); Next(look.ToString()); }
            }
            else if (_step == LookTestSetup.CaptureLooks.Length + 1) // floor close-up under C
            {
                var cam = Camera.main;
                if (cam != null && sw.Current != Look.C) { sw.SetLook(Look.C); _waited = 0; _pose = LookTestSetup.CloseUp(cam); }
                if (Wait())
                {
                    Shoot(LookTestSetup.CloseUpFile);
                    if (cam != null) _pose.Restore(cam);
                    _step++;
                }
            }
            else Finish();
        }

        static bool Wait() => ++_waited > WarmFrames;

        static bool Measure()
        {
            _sum += Time.unscaledDeltaTime;
            return ++_counted >= MeasureFrames;
        }

        static void Next(string label)
        {
            float ms = _sum / Mathf.Max(_counted, 1) * 1000f;
            Report.Append(label).Append(": ").Append((1000f / ms).ToString("0")).Append(" fps (").Append(ms.ToString("0.00")).Append(" ms)  ");
            _sum = 0f;
            _counted = 0;
            _waited = 0;
            _step++;
        }

        static void Shoot(string fileName)
        {
            var cam = Camera.main;
            if (cam == null) { Debug.LogError("[LookTestPlayCapture] no main camera"); return; }
            string file = Path.Combine(LookTestSetup.CaptureFolder(), fileName);
            LookTestSetup.Capture(cam, file, Width, Height);
            Debug.Log("[LookTestPlayCapture] wrote " + file);
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(StateKey, false);
            Debug.Log("[LookTestPlayCapture] editor, LookTest scene, 4 placeholders: " + Report);
            bool quit = SessionState.GetBool(QuitKey, false);
            if (quit) EditorApplication.Exit(0);
            else EditorApplication.ExitPlaymode();
        }
    }
}
