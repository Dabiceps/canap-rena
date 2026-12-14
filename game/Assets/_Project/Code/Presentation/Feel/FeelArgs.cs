using System;

namespace CanapRena.Presentation
{
    /// <summary>Launch arguments of the game feel (read here, <c>LaunchOptions</c> is not touched).</summary>
    public static class FeelArgs
    {
        static int _state;       // 0 unread, 1 false, 2 true
        static int _rotateState; // same, for -noRotate

        /// <summary>True when the game was launched with <c>-noshake</c>.</summary>
        public static bool NoShake
        {
            get
            {
                if (_state == 0) _state = Has("-noshake") ? 2 : 1;
                return _state == 2;
            }
        }

        /// <summary>True when the game was launched with <c>-noRotate</c> (camera stays fixed).</summary>
        public static bool NoRotate
        {
            get
            {
                if (_rotateState == 0) _rotateState = Has("-norotate") ? 2 : 1;
                return _rotateState == 2;
            }
        }

        static bool Has(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
