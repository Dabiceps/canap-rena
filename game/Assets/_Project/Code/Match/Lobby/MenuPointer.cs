using CanapRena.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The mouse of the menus, read once per frame for every screen (title, lobby, options, pause, draft, vote, podium, and the online
    /// menu to come). It owns the three rules that make a mouse safe next to pads and a fight:
    /// the mouse takes the menus only when it MOVES (a still mouse never steals the selection from a pad) or is clicked on purpose;
    /// a key or a pad takes them back, and the cursor hides; a screen that has just opened ignores clicks for a moment, and a click it
    /// does use is taken from the fight (<see cref="MouseGate"/>), so no click is ever both a menu click and a strike.
    /// </summary>
    public static class MenuPointer
    {
        /// <summary>Distance the mouse must travel, in pixels, before it counts as "moved on purpose" (a bump on the desk is not).</summary>
        public const float WakeDistance = 6f;
        /// <summary>Seconds after a screen opens during which a click is not read: it is the fight's, or a double click's.</summary>
        public const float ArmTime = 0.25f;

        static int _frame = -1;
        static Vector2 _last;
        static bool _hasLast;
        static float _travel, _still, _armedAt = -10f;
        static bool _cursorOwned;

        /// <summary>The mouse is the device in use: the selection follows it, the cursor shows, the hints say "Clic".</summary>
        public static bool Active { get; private set; }
        public static Vector2 Position { get; private set; }
        /// <summary>The mouse moved this frame (and is the device in use).</summary>
        public static bool Moved { get; private set; }
        public static bool Held { get; private set; }
        public static bool Pressed { get; private set; }
        public static bool RightPressed { get; private set; }
        /// <summary>Wheel notches this frame: positive = up.</summary>
        public static float Scroll { get; private set; }
        public static bool Armed => Time.unscaledTime - _armedAt >= ArmTime;

        /// <summary>A click this frame that a menu may use: pressed, by the mouse in use, on a screen that has been open a moment.</summary>
        public static bool Click => Active && Pressed && Armed;
        public static bool RightClick => Active && RightPressed && Armed;

        /// <summary>A screen opens (page, pause, draft, vote): clicks wait a moment.</summary>
        public static void Arm() => _armedAt = Time.unscaledTime;

        /// <summary>The press of this frame went to a menu: the fight must not see it.</summary>
        public static void Consume()
        {
            if (Pressed || RightPressed || Held) MouseGate.Claim();
        }

        /// <summary>Reads the mouse, once per frame however many screens ask. <paramref name="otherDevice"/>: a key or a pad was used this frame.</summary>
        public static void Poll(bool otherDevice)
        {
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                Moved = Pressed = RightPressed = false;
                Scroll = 0f;
                var m = Mouse.current;
                if (m == null) { Active = false; Held = false; return; }
                Position = m.position.ReadValue();
                Held = m.leftButton.isPressed;
                Pressed = m.leftButton.wasPressedThisFrame;
                RightPressed = m.rightButton.wasPressedThisFrame;
                float wheel = m.scroll.ReadValue().y;
                Scroll = Mathf.Abs(wheel) < 0.01f ? 0f : Mathf.Sign(wheel);
                float d = _hasLast ? (Position - _last).magnitude : 0f;
                _last = Position;
                _hasLast = true;
                if (d > 0.01f) { _travel += d; _still = 0f; }
                else if ((_still += Time.unscaledDeltaTime) > 0.3f) _travel = 0f;
                bool deliberate = Pressed || RightPressed || Scroll != 0f;
                if (deliberate || _travel >= WakeDistance) Active = true;
                Moved = Active && d > 0.01f;
            }
            if (otherDevice && !(Pressed || RightPressed))
            {
                Active = false;
                Moved = false;
                _travel = 0f;
            }
        }

        /// <summary>Hides the cursor of a menu used with a pad or the keys; the fight gets the cursor back the way it was.</summary>
        public static void ApplyCursor(bool inMenu)
        {
            if (!inMenu)
            {
                if (_cursorOwned) { Cursor.visible = true; _cursorOwned = false; }
                return;
            }
            _cursorOwned = true;
            Cursor.visible = Active;
        }

        /// <summary>Forgets everything (tests, a new session).</summary>
        public static void Reset()
        {
            _frame = -1;
            _hasLast = false;
            _travel = _still = 0f;
            _armedAt = -10f;
            Active = Moved = Held = Pressed = RightPressed = false;
            Scroll = 0f;
            ApplyCursor(false);
            MouseGate.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Reset();
    }
}
