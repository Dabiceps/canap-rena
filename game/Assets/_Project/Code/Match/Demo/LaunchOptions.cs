using System;
using UnityEngine;

namespace CanapRena.Match.Demo
{
    /// <summary>
    /// Command line flags of the player (tools-dev, J1 pass 4). Read once, before the first scene, also in -batchmode.
    ///   -mute  audio off (AudioListener.pause + volume 0)
    ///   -demo  flag only: stored here, the match host (lead dev) decides what it does
    /// </summary>
    public static class LaunchOptions
    {
        public static bool Mute { get; private set; }
        public static bool Demo { get; private set; }

        /// <summary>Pure parsing, testable without a player.</summary>
        public static void Parse(string[] args)
        {
            Mute = false;
            Demo = false;
            if (args == null) return;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-mute", StringComparison.OrdinalIgnoreCase)) Mute = true;
                else if (string.Equals(args[i], "-demo", StringComparison.OrdinalIgnoreCase)) Demo = true;
            }
        }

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
