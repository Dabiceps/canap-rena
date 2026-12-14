using CanapRena.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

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
        bool _spell;
        bool _dash;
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
            _strike = _spell = _dash = false;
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

        Camera Cam => viewCamera != null ? viewCamera : Camera.main;

        void Update()
        {
            var pad = Pad;
            if (pad != null)
            {
                bool strike = pad.buttonWest.wasPressedThisFrame;
                bool spell = pad.rightShoulder.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
                bool dash = pad.buttonSouth.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame;
                _strike |= strike;
                _spell |= spell;
                _dash |= dash;
                if (strike || spell || dash || pad.leftStick.ReadValue().magnitude > ActivityThreshold
                    || pad.rightStick.ReadValue().magnitude > ActivityThreshold) _usingGamepad = true;
            }
            if (!useKeyboardMouse) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                _strike |= keyboard.jKey.wasPressedThisFrame;
                _spell |= keyboard.kKey.wasPressedThisFrame;
                _dash |= keyboard.spaceKey.wasPressedThisFrame;
                if (keyboard.anyKey.wasPressedThisFrame) _usingGamepad = false;
            }
            if (mouse != null)
            {
                _strike |= mouse.leftButton.wasPressedThisFrame;
                _spell |= mouse.rightButton.wasPressedThisFrame;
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
                Spell = _spell,
                Dash = _dash,
            };
            _strike = _spell = _dash = false;
            return command;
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
            if (cam == null || v.sqrMagnitude <= 0f) return v;
            var forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) forward = cam.transform.up;
            forward.y = 0f;
            forward.Normalize();
            var right = new Vector3(forward.z, 0f, -forward.x);
            var world = right * v.x + forward * v.y;
            return new Vector2(world.x, world.z);
        }
    }
}
