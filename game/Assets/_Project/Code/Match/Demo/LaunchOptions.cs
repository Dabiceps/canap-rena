using System;
using System.Globalization;
using UnityEngine;

namespace CanapRena.Match.Demo
{
    /// <summary>
    /// Command line flags of the player (tools-dev, J1 pass 4 and 5). Read once, before the first scene, also in -batchmode.
    ///   -mute                 audio off (AudioListener.pause + volume 0)
    ///   -demo                 flag only: stored here, the match host (lead dev) decides what it does
    ///   -capture &lt;folder&gt;    in-engine screenshots + events.log in that folder (see Match/Capture)
    ///   -captureEvery &lt;s&gt;    seconds between screenshots (default 5)
    ///   -quitAfter &lt;s&gt;       the player quits by itself (exit code 0) after that many seconds
    ///   -suddenDeathStart &lt;s&gt; trial only: overrides RoundTuning.suddenDeathStart on the in-memory instance (never the asset)
    ///   -give id1,id2         every player gets these augmentations (level 1) at the start of the match (test tool; a fusion can be given directly)
    /// </summary>
    public static class LaunchOptions
    {
        public const float DefaultCaptureEvery = 5f;

        public static bool Mute { get; private set; }
        public static bool Demo { get; private set; }
        /// <summary>Output folder of -capture, null when capture is off.</summary>
        public static string CaptureFolder { get; private set; }
        public static float CaptureEvery { get; private set; } = DefaultCaptureEvery;
        /// <summary>Seconds before the automatic quit, 0 = never.</summary>
        public static float QuitAfter { get; private set; }

        /// <summary>-suddenDeathStart seconds, NaN when absent (the in-memory RoundTuning is then left untouched).</summary>
        public static float SuddenDeathStart { get; private set; } = float.NaN;

        /// <summary>Ids of -give, empty when absent.</summary>
        public static string[] Give { get; private set; } = System.Array.Empty<string>();

        /// <summary>"a, b,,c" -> { a, b, c }: split on commas, trimmed, empty entries dropped.</summary>
        public static string[] ParseIdList(string list)
        {
            if (string.IsNullOrWhiteSpace(list)) return System.Array.Empty<string>();
            var parts = list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            var ids = new System.Collections.Generic.List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                string id = parts[i].Trim();
                if (id.Length > 0) ids.Add(id);
            }
            return ids.ToArray();
        }

        /// <summary>Pure parsing, testable without a player.</summary>
        public static void Parse(string[] args)
        {
            Mute = false;
            Demo = false;
            CaptureFolder = null;
            CaptureEvery = DefaultCaptureEvery;
            QuitAfter = 0f;
            SuddenDeathStart = float.NaN;
            Give = System.Array.Empty<string>();
            if (args == null) return;
            for (int i = 0; i < args.Length; i++)
            {
                if (Is(args[i], "-mute")) Mute = true;
                else if (Is(args[i], "-demo")) Demo = true;
                else if (Is(args[i], "-capture") && i + 1 < args.Length) CaptureFolder = args[++i];
                else if (Is(args[i], "-captureEvery") && i + 1 < args.Length)
                {
                    if (TryFloat(args[++i], out float v) && v > 0f) CaptureEvery = v;
                }
                else if (Is(args[i], "-quitAfter") && i + 1 < args.Length)
                {
                    if (TryFloat(args[++i], out float v) && v > 0f) QuitAfter = v;
                }
                else if (Is(args[i], "-give") && i + 1 < args.Length) Give = ParseIdList(args[++i]);
                else if (Is(args[i], "-suddenDeathStart") && i + 1 < args.Length)
                {
                    if (TryFloat(args[++i], out float v) && v > 0f) SuddenDeathStart = v;
                }
            }
        }

        static bool Is(string a, string flag) => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase);

        static bool TryFloat(string s, out float v) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Parse(Environment.GetCommandLineArgs());
            if (Mute)
            {
                AudioListener.pause = true;
                AudioListener.volume = 0f;
            }
        }
    }
}
