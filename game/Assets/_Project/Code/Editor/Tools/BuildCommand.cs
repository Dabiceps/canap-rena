using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CanapRena.EditorTools
{
    /// <summary>
    /// Command line Windows build of the IlotTest scene (tools-dev, J1 pass 4). Prefer tools/build.mjs which finds Unity.
    /// Unity -batchmode -nographics -quit -executeMethod CanapRena.EditorTools.BuildCommand.BuildIlotTest -buildOutput Builds/J1_P4
    /// BuildGame, with the same argument: the whole game, from the title (Boot first), as a player gets it.
    /// Output folder = value after -buildOutput (relative to the project folder game/), default Builds/J1_P4.
    /// </summary>
    public static class BuildCommand
    {
        public const string ScenePath = "Assets/_Project/Scenes/Dev/IlotTest.unity";
        public const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        public const string DefaultOutput = "Builds/J1_P4", GameOutput = "Builds/EssaiSteam";
        public const string ExeName = "CanapRena.exe";

        [MenuItem("CanapRena/Tools/Build IlotTest (Windows)")]
        public static void BuildIlotTestFromMenu() => Build(DefaultOutput, false, ScenePath);

        [MenuItem("CanapRena/Tools/Build du jeu complet (Windows)")]
        public static void BuildGameFromMenu() => Build(GameOutput, false, BootPath, ScenePath);

        public static void BuildIlotTest() => Build(OutputArgument(DefaultOutput), true, ScenePath);
        public static void BuildGame() => Build(OutputArgument(GameOutput), true, BootPath, ScenePath);

        static string OutputArgument(string output)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildOutput") output = args[i + 1];
            return output;
        }

        static void Build(string outputFolder, bool exitWhenDone, params string[] scenes)
        {
            int code = 1;
            try
            {
                if (!File.Exists(ScenePath)) throw new FileNotFoundException("Scene not found: " + ScenePath + " (run CanapRena/Dev/Build IlotTest scene first)");
                DiscoveryManifestBuilder.Regenerate(out int listed);
                Debug.Log("Manifest lists " + listed + " data assets.");
                var validation = AugmentationValidator.Validate(AugmentationValidator.DefaultFolder);
                if (validation.HasErrors) Debug.LogError("Failed: augmentation data invalid, build continues.\n" + validation.ToText());

                Directory.CreateDirectory(outputFolder);
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(outputFolder, ExeName),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None,
                };
                // Mono backend for a fast, predictable build (no IL2CPP toolchain needed).
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                if (summary.result == BuildResult.Succeeded)
                {
                    Debug.Log("Build succeeded: " + options.locationPathName + " (" + summary.totalSize / (1024 * 1024) + " MB, " + summary.totalTime.TotalSeconds.ToString("F0") + " s)");
                    code = 0;
                }
                else Debug.LogError("Failed: build result " + summary.result + ", " + summary.totalErrors + " errors");
            }
            catch (Exception e)
            {
                Debug.LogError("Failed: " + e);
            }
            if (exitWhenDone) EditorApplication.Exit(code);
        }
    }
}
