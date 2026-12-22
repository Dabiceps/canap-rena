using System.Collections.Generic;
using CanapRena.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace CanapRena.Match.Lobby
{
    /// <summary>Menu actions of this frame from the keyboard and every gamepad (anybody can drive a menu).</summary>
    public sealed class MenuInput
    {
        readonly Dictionary<int, bool[]> _latch = new Dictionary<int, bool[]>();

        public int Vertical { get; private set; }
        public int Horizontal { get; private set; }
        public bool Confirm { get; private set; }
        public bool Back { get; private set; }
        public bool Start { get; private set; }
        /// <summary>Which keys to show: the kind of device used last (keyboard until a pad is touched).</summary>
        public InputFamily Family { get; private set; }

        public static InputFamily FamilyOf(Gamepad pad) => pad is DualShockGamepad ? InputFamily.PlayStation : InputFamily.Xbox;

        public void Read()
        {
            Vertical = Horizontal = 0;
            Confirm = Back = Start = false;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.upArrowKey.wasPressedThisFrame) Vertical = -1;
                if (k.downArrowKey.wasPressedThisFrame) Vertical = 1;
                if (k.leftArrowKey.wasPressedThisFrame) Horizontal = -1;
                if (k.rightArrowKey.wasPressedThisFrame) Horizontal = 1;
                Confirm |= k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
                Back |= k.escapeKey.wasPressedThisFrame;
                if (k.anyKey.wasPressedThisFrame) Family = InputFamily.Keyboard;
            }
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (!_latch.TryGetValue(pad.deviceId, out var latch)) _latch[pad.deviceId] = latch = new bool[2];
                var stick = pad.leftStick.ReadValue();
                int y = -DraftFocusNav.StickStep(stick.y, ref latch[0]);
                int x = DraftFocusNav.StickStep(stick.x, ref latch[1]);
                if (pad.dpad.up.wasPressedThisFrame) y = -1;
                if (pad.dpad.down.wasPressedThisFrame) y = 1;
                if (pad.dpad.left.wasPressedThisFrame) x = -1;
                if (pad.dpad.right.wasPressedThisFrame) x = 1;
                if (y != 0) Vertical = y;
                if (x != 0) Horizontal = x;
                Confirm |= pad.buttonSouth.wasPressedThisFrame;
                Back |= pad.buttonEast.wasPressedThisFrame;
                Start |= pad.startButton.wasPressedThisFrame;
                if (pad.wasUpdatedThisFrame && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || y != 0 || x != 0)) Family = FamilyOf(pad);
            }
        }
    }
}
