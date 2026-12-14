using System;

namespace CanapRena.Presentation
{
    /// <summary>Launch arguments of the game feel (read here, <c>LaunchOptions</c> is not touched).</summary>
    public static class FeelArgs
    {
        static int _state; // 0 unread, 1 false, 2 true

        /// <summary>True when the game was launched with <c>-noshake</c>.</summary>
        public static bool NoShake
        {
            get
            {
                if (_state == 0)
                {
                    _state = 1;
                    var args = Environment.GetCommandLineArgs();
                    for (int i = 0; i < args.Length; i++)
                        if (string.Equals(args[i], "-noshake", StringComparison.OrdinalIgnoreCase)) { _state = 2; break; }
                }
                return _state == 2;
            }
        }
    }
}
