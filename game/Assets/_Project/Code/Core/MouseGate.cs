using System;

namespace CanapRena.Core
{
    /// <summary>
    /// The mouse belongs to the menus or to the fight, never to both. A menu that uses a mouse button calls <see cref="Claim"/>: the
    /// fight ignores that press, and the same button held down, until it is released (a click on a card never becomes a strike in the
    /// next round, a click on "Reprendre" never strikes once the pause is over).
    /// </summary>
    public static class MouseGate
    {
        static bool _left, _right;

        /// <summary>Raised when a menu takes a click: the fight drops the presses it has already latched.</summary>
        public static event Action Claimed;

        public static void Claim()
        {
            _left = _right = true;
            Claimed?.Invoke();
        }

        /// <summary>True while the left button is held down from a menu click (the flag falls when the button is up).</summary>
        public static bool LeftBlocked(bool isPressed)
        {
            if (!isPressed) _left = false;
            return _left;
        }

        public static bool RightBlocked(bool isPressed)
        {
            if (!isPressed) _right = false;
            return _right;
        }

        public static void Reset() { _left = _right = false; }
    }
}
