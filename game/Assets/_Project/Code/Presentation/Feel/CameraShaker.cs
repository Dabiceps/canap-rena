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

        void Awake() => _tuning = FeelTuning.Load();

        void OnEnable() => RenderPipelineManager.endCameraRendering += OnEndCamera;

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Restore();
        }

        public void Add(float damage)
        {
            if (FeelArgs.NoShake || !CanapRena.Core.GameOptions.CameraShake) return;
            float a = ShakeMath.Amplitude(damage, _tuning);
            if (a <= 0f) return;
            _amplitude = ShakeMath.Accumulate(_amplitude, a, _tuning);
            _timeLeft = _tuning.shakeDuration;
        }

        void LateUpdate()
        {
            Restore();
            if (_amplitude <= 0.0005f || _timeLeft <= 0f) { _amplitude = 0f; return; }
            var cam = Camera.main;
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            _timeLeft -= dt;
            _amplitude = ShakeMath.Damp(_amplitude, dt, _tuning);
            var ct = cam.transform;
            var r = Random.insideUnitCircle * _amplitude;
            _basePosition = ct.position; // exact base, written back as is (no accumulating subtraction)
            ct.position = _basePosition + ShakeMath.Offset(ct.right, ct.up, r);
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
