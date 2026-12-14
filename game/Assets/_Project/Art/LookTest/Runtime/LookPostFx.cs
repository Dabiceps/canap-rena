using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CanapRena.LookTest
{
    /// <summary>
    /// One global Volume per look (bloom, warm/cold colour grading, vignette), created in code; DefaultVolumeProfile is never touched.
    /// Nothing exists until a look other than Default is applied; Default removes the volumes' effect and restores the cameras.
    /// A: softer tones (lower contrast and saturation, wider bloom, warm filter, violet tint in the shadows). No film grain.
    /// B: net contrast (higher contrast and saturation, tight bloom, almost neutral white balance).
    /// </summary>
    public static class LookPostFx
    {
        static GameObject _root;
        static Volume _volumeA;
        static Volume _volumeB;
        static readonly Dictionary<UniversalAdditionalCameraData, bool> PreviousPost = new Dictionary<UniversalAdditionalCameraData, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _root = null;
            _volumeA = null;
            _volumeB = null;
            PreviousPost.Clear();
        }

        public static void Apply(Look look)
        {
            if (look == Look.Default)
            {
                if (_volumeA != null) _volumeA.gameObject.SetActive(false);
                if (_volumeB != null) _volumeB.gameObject.SetActive(false);
                RestoreCameras();
                return;
            }

            EnsureVolumes();
            // C (painted decor) takes the soft volume of A, D (toon decor) the crisp volume of B.
            _volumeA.gameObject.SetActive(look == Look.A || look == Look.C);
            _volumeB.gameObject.SetActive(look == Look.B || look == Look.D);
            EnableCameras();
        }

        /// <summary>Destroys the volumes and restores the cameras (editor capture tool).</summary>
        public static void Dispose()
        {
            RestoreCameras();
            if (_root != null)
            {
                if (Application.isPlaying) Object.Destroy(_root); else Object.DestroyImmediate(_root);
            }
            ResetStatics();
        }

        static void EnableCameras()
        {
            var cams = Camera.allCameras;
            for (int i = 0; i < cams.Length; i++)
            {
                var cam = cams[i];
                if (cam == null || cam.cameraType != CameraType.Game) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data == null) continue;
                if (!PreviousPost.ContainsKey(data)) PreviousPost[data] = data.renderPostProcessing;
                data.renderPostProcessing = true;
            }
        }

        static void RestoreCameras()
        {
            foreach (var pair in PreviousPost)
                if (pair.Key != null) pair.Key.renderPostProcessing = pair.Value;
            PreviousPost.Clear();
        }

        static void EnsureVolumes()
        {
            if (_root != null && _volumeA != null && _volumeB != null) return;
            _root = new GameObject("LookPostFx");
            if (Application.isPlaying) Object.DontDestroyOnLoad(_root);
            _volumeA = CreateVolume(Look.A);
            _volumeB = CreateVolume(Look.B);
        }

        static Volume CreateVolume(Look look)
        {
            var go = new GameObject("LookVolume_" + look);
            go.transform.SetParent(_root.transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.weight = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "LookProfile_" + look;
            volume.sharedProfile = profile;

            var bloom = profile.Add<Bloom>();
            var colour = profile.Add<ColorAdjustments>();
            var balance = profile.Add<WhiteBalance>();
            var vignette = profile.Add<Vignette>();

            if (look == Look.A)
            {
                bloom.threshold.Override(1.0f);
                bloom.intensity.Override(0.35f);
                bloom.scatter.Override(0.8f);
                bloom.tint.Override(new Color32(0xFF, 0xE6, 0xC0, 0xFF));
                colour.postExposure.Override(0.1f);
                colour.contrast.Override(-6f);
                colour.saturation.Override(-6f);
                colour.colorFilter.Override(new Color(1f, 0.96f, 0.90f, 1f));
                balance.temperature.Override(8f);
                balance.tint.Override(8f); // pushes the shadows toward violet
                vignette.intensity.Override(0.24f);
                vignette.smoothness.Override(0.6f);
                vignette.color.Override(new Color32(0x14, 0x13, 0x1F, 0xFF));
            }
            else
            {
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(0.25f);
                bloom.scatter.Override(0.5f);
                bloom.tint.Override(Color.white);
                colour.postExposure.Override(0f);
                colour.contrast.Override(22f);
                colour.saturation.Override(8f);
                colour.colorFilter.Override(new Color(1f, 0.99f, 0.97f, 1f));
                balance.temperature.Override(4f);
                balance.tint.Override(0f);
                vignette.intensity.Override(0.15f);
                vignette.smoothness.Override(0.4f);
                vignette.color.Override(new Color32(0x14, 0x13, 0x1F, 0xFF));
            }
            go.SetActive(false);
            return volume;
        }
    }
}
