using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Turns the scene camera (<see cref="Camera.main"/>, never replaced) around the arena once per interlude
    /// (first VoteOpened or DraftOpened after a round). Unscaled time. Runs before <see cref="CameraShaker"/>, which shakes
    /// the rotated camera. Inert when the tuning or <c>-noRotate</c> disables it. Presentation only.
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed class CameraOrbit : MonoBehaviour
    {
        const float PivotHeight = 0.5f;
        const float FallbackDistance = 24f;

        FeelTuning _tuning;
        bool _disabledByArg;
        Camera _cam;
        Vector3 _basePosition;
        Quaternion _baseRotation;
        Vector3 _pivot;

        float _offset;       // current turn from the base pose (cumulative degrees)
        float _fromOffset;
        float _toOffset;
        float _elapsed;
        bool _rotating;
        bool _rotatedThisInterlude;
        bool _roundStarted;  // a round has begun: rotations only happen after one
        bool _matchOver;

        public bool IsRotating => _rotating;
        /// <summary>Current camera yaw offset from the base pose, degrees.</summary>
        public float OffsetDegrees => _offset;
        /// <summary>Offset the camera is going to (or is at).</summary>
        public float TargetOffsetDegrees => _toOffset;
        bool Active => _tuning != null && _tuning.cameraRotationEnabled && !_disabledByArg;

        void Awake() => Setup(null, FeelTuning.Load(), FeelArgs.NoRotate);

        /// <summary>Explicit set-up (tests). A null camera is looked up lazily on Camera.main; the base pose is read once.</summary>
        public void Setup(Camera cam, FeelTuning tuning, bool disabledByArg)
        {
            _tuning = tuning;
            _disabledByArg = disabledByArg;
            _cam = cam;
            _basePosition = default;
            _offset = _fromOffset = _toOffset = 0f;
            _rotating = false;
            if (_cam != null) CaptureBase();
        }

        void CaptureBase()
        {
            var t = _cam.transform;
            _basePosition = t.position;
            _baseRotation = t.rotation;
            _pivot = CameraOrbitMath.Pivot(_basePosition, t.forward, PivotHeight, FallbackDistance);
        }

        void LateUpdate() => Tick(Time.unscaledDeltaTime);

        /// <summary>Round events (fed by <see cref="RoundEventBus"/>).</summary>
        public void OnRoundEvent(in RoundEvent e)
        {
            if (!Active) return;
            switch (e.Kind)
            {
                case RoundEventKind.RoundStarted:
                    if (e.Round <= 1) { _matchOver = false; _toOffset = 0f; SnapToTarget(); } // new match: back on the base angle
                    else if (_rotating) SnapToTarget();                                                   // never start a round on a moving camera
                    _rotatedThisInterlude = false;
                    _roundStarted = true;
                    break;
                case RoundEventKind.MatchWon:
                    _matchOver = true;
                    break;
                case RoundEventKind.VoteOpened:
                case RoundEventKind.DraftOpened:
                    if (!_roundStarted || _matchOver || _rotatedThisInterlude) break;
                    _rotatedThisInterlude = true;
                    StartRotation();
                    break;
            }
        }

        void StartRotation()
        {
            if (!CanapRena.Core.GameOptions.CameraRotation || !EnsureCamera()) return;
            _fromOffset = _offset;
            _toOffset = _offset + CameraOrbitMath.ShortestStep(_tuning.cameraRotationStepDegrees);
            _elapsed = 0f;
            _rotating = true;
        }

        void SnapToTarget()
        {
            bool moved = _rotating || !Mathf.Approximately(_offset, _toOffset);
            _rotating = false;
            if (!moved || !EnsureCamera()) return;
            _offset = _toOffset;
            Apply();
        }

        /// <summary>Advances the rotation by <paramref name="dt"/> unscaled seconds.</summary>
        public void Tick(float dt)
        {
            if (!_rotating || !Active) return;
            if (!EnsureCamera()) return;
            _elapsed += Mathf.Max(dt, 0f);
            float t = _elapsed / Mathf.Max(_tuning.cameraRotationSeconds, 0.001f);
            if (t >= 1f) { _rotating = false; _offset = _toOffset; }
            else _offset = Mathf.LerpUnclamped(_fromOffset, _toOffset, CameraOrbitMath.Ease(t));
            Apply();
        }

        bool EnsureCamera()
        {
            if (_cam == null)
            {
                _cam = Camera.main;
                if (_cam == null) return false;
                CaptureBase();
            }
            return true;
        }

        void Apply()
        {
            var t = _cam.transform;
            t.SetPositionAndRotation(CameraOrbitMath.Position(_pivot, _basePosition, _offset), CameraOrbitMath.Rotation(_baseRotation, _offset));
        }

        void OnEnable() => RoundEventBus.Raised += Forward;
        void OnDisable() => RoundEventBus.Raised -= Forward;
        void Forward(RoundEvent e) => OnRoundEvent(e);
    }
}
