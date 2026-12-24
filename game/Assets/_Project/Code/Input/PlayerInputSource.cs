using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CanapRena.Input
{
    /// <summary>
    /// Simple keyboard/mouse + gamepad source (GDD §2.1). Presses are latched in Update and consumed by the
    /// fixed step. Move and aim are made camera-relative on the ground plane; the dead zone is the simulation's.
    /// Mouse aim is used only while the keyboard/mouse is the last device used (a gamepad player keeps the aim assist).
    /// </summary>
    public sealed class PlayerInputSource : PlayerCommandSource, IDeviceBoundSource
    {
        [SerializeField] bool useKeyboardMouse = true;
        [Tooltip("-1 = Gamepad.current, -2 = no gamepad (keyboard-only player), else index in Gamepad.all.")]
        [SerializeField] int gamepadIndex = -1;
        [Tooltip("Camera for camera-relative input and mouse aim. Empty = Camera.main.")]
        [SerializeField] Camera viewCamera;

        const float ActivityThreshold = 0.2f;

        bool _strike;
        bool _dash;
        bool _parry;
        int _spells; // presses, bit = slot
        bool _usingGamepad;

        bool _bound;
        Gamepad _boundPad;

        /// <summary>
        /// Lobby binding: -1 (or any negative id) = keyboard + mouse only; else that gamepad only, no keyboard.
        /// Replaces the serialized gamepadIndex / useKeyboardMouse.
        /// </summary>
        public void BindDevice(int deviceId)
        {
            _bound = true;
            _strike = _dash = _parry = false;
            _spells = 0;
            if (deviceId < 0)
            {
                useKeyboardMouse = true;
                _boundPad = null;
                _usingGamepad = false;
                return;
            }
            useKeyboardMouse = false;
            _boundPad = InputSystem.GetDeviceById(deviceId) as Gamepad;
            _usingGamepad = true;
        }

        Gamepad Pad
        {
            get
            {
                if (_bound) return _boundPad != null && _boundPad.added ? _boundPad : null;
                if (gamepadIndex < -1) return null;
                if (gamepadIndex < 0) return Gamepad.current;
                var all = Gamepad.all;
                return gamepadIndex < all.Count ? all[gamepadIndex] : null;
            }
        }

        /// <summary>The gamepad this player uses, null for keyboard and mouse.</summary>
        public Gamepad BoundGamepad => _boundPad;

        Camera Cam => viewCamera != null ? viewCamera : Camera.main;

        // KIT §1: the three spells on L1, R1, R2 (keyboard: right click, A, E in AZERTY), parry on Circle or L2 (keyboard: F).
        static ButtonControl SpellButton(Gamepad pad, int slot)
            => slot == 0 ? pad.leftShoulder : slot == 1 ? pad.rightShoulder : pad.rightTrigger;

        // a click taken by a menu is not a strike: what this source has latched of it is dropped
        void OnEnable() => MouseGate.Claimed += DropMouse;
        void OnDisable() => MouseGate.Claimed -= DropMouse;
        void DropMouse()
        {
            if (!useKeyboardMouse) return;
            _strike = false;
            _spells &= ~1;
        }

        void Update()
        {
            var pad = Pad;
            if (pad != null)
            {
                bool strike = pad.buttonWest.wasPressedThisFrame;
                bool dash = pad.buttonSouth.wasPressedThisFrame;
                bool parry = pad.buttonEast.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame;
                int spells = 0;
                for (int i = 0; i < Carriers.SpellSlots; i++) if (SpellButton(pad, i).wasPressedThisFrame) spells |= 1 << i;
                _strike |= strike;
                _dash |= dash;
                _parry |= parry;
                _spells |= spells;
                if (strike || dash || parry || spells != 0 || pad.leftStick.ReadValue().magnitude > ActivityThreshold
                    || pad.rightStick.ReadValue().magnitude > ActivityThreshold) _usingGamepad = true;
            }
            if (!useKeyboardMouse) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                // Physical keys: Q/E = A/E on AZERTY.
                _strike |= keyboard.jKey.wasPressedThisFrame;
                _dash |= keyboard.spaceKey.wasPressedThisFrame;
                _parry |= keyboard.fKey.wasPressedThisFrame;
                if (keyboard.kKey.wasPressedThisFrame) _spells |= 1;
                if (keyboard.qKey.wasPressedThisFrame) _spells |= 2;
                if (keyboard.eKey.wasPressedThisFrame) _spells |= 4;
                if (keyboard.anyKey.wasPressedThisFrame) _usingGamepad = false;
            }
            if (mouse != null)
            {
                // asked every frame (not only on a press): the gate must see the button released to open again
                bool leftBlocked = MouseGate.LeftBlocked(mouse.leftButton.isPressed), rightBlocked = MouseGate.RightBlocked(mouse.rightButton.isPressed);
                bool left = mouse.leftButton.wasPressedThisFrame && !leftBlocked;
                bool right = mouse.rightButton.wasPressedThisFrame && !rightBlocked;
                _strike |= left;
                if (right) _spells |= 1;
                if (mouse.delta.ReadValue().sqrMagnitude > 0f || mouse.leftButton.wasPressedThisFrame
                    || mouse.rightButton.wasPressedThisFrame) _usingGamepad = false;
            }
        }

        public override PlayerCommand ReadCommand()
        {
            var command = new PlayerCommand
            {
                Move = CameraRelative(ReadMove()),
                Aim = ReadAim(),
                Strike = _strike,
                Spell = (_spells & 1) != 0,
                Spell2 = (_spells & 2) != 0,
                Spell3 = (_spells & 4) != 0,
                Dash = _dash,
                Parry = _parry,
            };
            ReadHeld(ref command);
            _strike = _dash = _parry = false;
            _spells = 0;
            return command;
        }

        void ReadHeld(ref PlayerCommand command)
        {
            var pad = Pad;
            if (pad != null)
            {
                command.StrikeHeld = pad.buttonWest.isPressed;
                for (int i = 0; i < Carriers.SpellSlots; i++) if (SpellButton(pad, i).isPressed) command.SpellsHeld |= 1 << i;
            }
            if (!useKeyboardMouse) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                command.StrikeHeld |= keyboard.jKey.isPressed;
                if (keyboard.kKey.isPressed) command.SpellsHeld |= 1;
                if (keyboard.qKey.isPressed) command.SpellsHeld |= 2;
                if (keyboard.eKey.isPressed) command.SpellsHeld |= 4;
            }
            if (mouse == null) return;
            command.StrikeHeld |= mouse.leftButton.isPressed && !MouseGate.LeftBlocked(true);
            if (mouse.rightButton.isPressed && !MouseGate.RightBlocked(true)) command.SpellsHeld |= 1;
        }

        Vector2 ReadMove()
        {
            if (useKeyboardMouse && Keyboard.current != null)
            {
                var k = Keyboard.current;
                // Physical keys: W/A/S/D = Z/Q/S/D on AZERTY.
                var v = new Vector2(
                    (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f),
                    (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f));
                if (v.sqrMagnitude > 0f) return v.normalized;
            }
            var pad = Pad;
            return pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
        }

        Vector2 ReadAim()
        {
            var pad = Pad;
            if (pad != null)
            {
                var stick = pad.rightStick.ReadValue();
                if (stick.magnitude > ActivityThreshold) return CameraRelative(stick);
            }
            if (!useKeyboardMouse || _usingGamepad || Mouse.current == null) return Vector2.zero;
            var cam = Cam;
            if (cam == null) return Vector2.zero;
            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, transform.position);
            if (!plane.Raycast(ray, out float enter)) return Vector2.zero;
            var offset = ray.GetPoint(enter) - transform.position;
            var aim = new Vector2(offset.x, offset.z);
            return aim.sqrMagnitude > 1e-4f ? aim.normalized : Vector2.zero;
        }

        /// <summary>Stick up = screen up, on the ground plane.</summary>
        Vector2 CameraRelative(Vector2 v)
        {
            var cam = Cam;
            if (cam == null) return v;
            return GroundMove.FromCamera(v, cam.transform.forward, cam.transform.up);
        }
    }
}
