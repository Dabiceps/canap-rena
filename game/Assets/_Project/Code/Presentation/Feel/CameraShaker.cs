using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Shakes the scene camera (<see cref="Camera.main"/>, never replaced). The offset is added in a late LateUpdate and
    /// removed right after the camera rendered (endCameraRendering): other scripts always see the base position.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class CameraShaker : MonoBehaviour
    {
        FeelTuning _tuning;
        float _amplitude;
        float _timeLeft;
        Camera _applied;
        Vector3 _basePosition;

        Vector3 _push;
        float _pushLeft;
        const float PushSeconds = 0.10f;

        void Awake() => _tuning = FeelTuning.Load();

        /// <summary>A shove of <paramref name="meters"/> along <paramref name="worldDirection"/> that fades in 0.1 s. Off with the shake option.</summary>
        public void Push(Vector3 worldDirection, float meters)
        {
            if (FeelArgs.NoShake || CanapRena.Core.GameOptions.ShakeScale <= 0f) return;
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude < 1e-6f) return;
            _push = worldDirection.normalized * meters * CanapRena.Core.GameOptions.ShakeScale;
            _pushLeft = PushSeconds;
        }

        void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCamera;

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Restore();
        }

        public void Add(float damage)
        {
            if (FeelArgs.NoShake) return;
            float a = ShakeMath.Amplitude(damage, _tuning, CanapRena.Core.GameOptions.ShakeScale);
            if (a <= 0f) return;
            _amplitude = ShakeMath.Accumulate(_amplitude, a, _tuning);
            _timeLeft = _tuning.shakeDuration;
        }

        void LateUpdate()
        {
            Restore();
            bool pushing = _pushLeft > 0f;
            if ((_amplitude <= 0.0005f || _timeLeft <= 0f) && !pushing) { _amplitude = 0f; return; }
            var cam = Camera.main;
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 shove = Vector3.zero;
            if (pushing)
            {
                _pushLeft -= dt;
                shove = _push * Mathf.Clamp01(_pushLeft / PushSeconds);
            }
            _timeLeft -= dt;
            _amplitude = ShakeMath.Damp(_amplitude, dt, _tuning);
            var ct = cam.transform;
            var r = Random.insideUnitCircle * _amplitude;
            _basePosition = ct.position; // exact base, written back as is (no accumulating subtraction)
            ct.position = _basePosition + shove + (_amplitude > 0.0005f && _timeLeft > 0f ? ShakeMath.Offset(ct.right, ct.up, r) : Vector3.zero);
            _applied = cam;
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam == _applied) Restore();
        }

        void Restore()
        {
            if (_applied != null) _applied.transform.position = _basePosition;
            _applied = null;
        }
    }
}
