using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The 3D heroes of a menu. A dedicated orthographic camera, looking at the floor from the angle of the game (30 degrees), renders the
    /// heroes standing in their guard pose into a transparent texture that is shown full screen between the floor and the texts. The camera
    /// and its light are on only while a hero is shown and the screen is active. Heroes are placed by the screen point of their feet.
    /// </summary>
    public sealed class SeatStage : MonoBehaviour
    {
        /// <summary>Builds the object of a seat (set by the Match assembly, which knows the hero model). Null = nothing is shown.</summary>
        public static Func<SeatLook, GameObject> Spawn;

        const int Seats = 4, TextureW = 1920, TextureH = 1080;
        const float Pitch = 30f, Distance = 30f;
        static readonly Vector3 Origin = new Vector3(0f, -3000f, 0f);
        static int _instances; // each stage has its own place in the world: a camera never sees the heroes of another screen
        static readonly float[] Yaw = { -16f, -6f, 6f, 16f }; // a little inward, so the four do not look like clones

        RawImage _image;
        Camera _camera;
        Light _light;
        RenderTexture _target;
        Transform _world;
        float _ppu = 180f;
        readonly GameObject[] _hero = new GameObject[Seats];
        readonly SeatLook[] _look = new SeatLook[Seats];
        readonly Vector2[] _feet = new Vector2[Seats];

        public int HeroCount { get; private set; }
        public bool Rendering => _camera != null && _camera.enabled;

        public static SeatStage Create(Transform parent)
        {
            var go = new GameObject("SeatStage", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var stage = go.AddComponent<SeatStage>();
            stage._image = go.GetComponent<RawImage>();
            stage._image.raycastTarget = false;
            stage.Build();
            return stage;
        }

        void Build()
        {
            var world = new GameObject("SeatStageWorld");
            _world = world.transform;
            _world.position = Origin + new Vector3(80f * (_instances++ % 40), 0f, 0f);
            var cam = new GameObject("SeatStageCamera", typeof(Camera));
            cam.transform.SetParent(_world, false);
            cam.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            cam.transform.localPosition = -cam.transform.forward * Distance;
            _camera = cam.GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 80f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.cullingMask = ~0;
            _camera.depth = -50f;
            var lightGo = new GameObject("SeatStageLight", typeof(Light));
            lightGo.transform.SetParent(_world, false);
            lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            _light = lightGo.GetComponent<Light>();
            _light.type = LightType.Directional;
            _light.shadows = LightShadows.None;
            _light.intensity = 1.1f;
            SetView(_ppu);
            Refresh();
        }

        /// <summary>Pixels per world unit at 1080p: 180 shows the hero about 280 px high.</summary>
        public void SetView(float pixelsPerUnit)
        {
            _ppu = pixelsPerUnit;
            _camera.orthographicSize = 540f / _ppu;
            for (int i = 0; i < Seats; i++) Place(i);
        }

        /// <summary>Puts the hero of a seat with its feet at a screen point (1080p, origin top left), or removes it (look null).</summary>
        public void SetHero(int slot, Vector2 feet, SeatLook? look)
        {
            if (slot < 0 || slot >= Seats) return;
            _feet[slot] = feet;
            if (look == null) Remove(slot);
            else if (_released) return;
            else if (_hero[slot] == null || !_look[slot].Same(look.Value))
            {
                EnsureTarget();
                Remove(slot);
                var go = Spawn?.Invoke(look.Value);
                if (go != null)
                {
                    go.transform.SetParent(_world, false);
                    _hero[slot] = go;
                    _look[slot] = look.Value;
                    HeroCount++;
                    var animator = go.GetComponent<Animator>();
                    if (animator != null) animator.Play("Garde", 0, slot * 0.27f); // four heroes do not breathe in step
                }
            }
            Place(slot);
            Refresh();
        }

        bool _warming;

        /// <summary>
        /// Loads the hero (model, materials, shaders) and draws it once, off screen's worth of two frames, so the first player who joins
        /// does not pay for it. Call it while the logo plays. Does nothing if a hero is already shown or the stage is not active.
        /// </summary>
        public void Warm()
        {
            if (HeroCount == 0 && !_warming && isActiveAndEnabled) StartCoroutine(WarmRoutine());
        }

        IEnumerator WarmRoutine()
        {
            _warming = true;
            SetHero(0, new Vector2(960f, 720f), SeatLook.Of(0));
            _warmHero = _hero[0];
            _image.enabled = false; // drawn into the texture, never shown
            yield return null;
            yield return null;
            _warming = false;
            if (_hero[0] != null && _look[0].Same(SeatLook.Of(0)) && _warmHero == _hero[0]) Remove(0);
            Refresh();
        }

        GameObject _warmHero;

        public void Clear()
        {
            for (int i = 0; i < Seats; i++) Remove(i);
            Refresh();
        }

        bool _released;
        public bool HasTexture => _target != null;

        // the 1920 x 1080 texture (about 33 MB) exists only once a hero is shown: a panel that never shows one costs nothing
        void EnsureTarget()
        {
            if (_target != null) return;
            _target = new RenderTexture(TextureW, TextureH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "SeatStage", hideFlags = HideFlags.HideAndDontSave };
            _image.texture = _target;
            _camera.targetTexture = _target;
        }

        /// <summary>Destroys the heroes and frees the 1920 x 1080 texture (about 33 MB). The stage shows nothing afterwards: for a screen that will not come back (the lobby of a match that starts).</summary>
        public void Release()
        {
            Clear();
            _released = true;
            if (_camera != null) _camera.targetTexture = null;
            if (_image != null) _image.texture = null;
            if (_target != null) { _target.Release(); Destroy(_target); _target = null; }
            Refresh();
        }

        public GameObject HeroOf(int slot) => slot >= 0 && slot < Seats ? _hero[slot] : null;

        void Remove(int slot)
        {
            if (_hero[slot] == null) return;
            Destroy(_hero[slot]);
            _hero[slot] = null;
            HeroCount--;
        }

        void Place(int slot)
        {
            var go = _hero[slot];
            if (go == null) return;
            // the ground seen from 30 degrees: a unit along the screen is one unit, a unit into the depth is half a unit up the screen
            float x = (_feet[slot].x - 960f) / _ppu;
            float z = (540f - _feet[slot].y) / (0.5f * _ppu);
            go.transform.localPosition = new Vector3(x, 0f, z);
            go.transform.localRotation = Quaternion.Euler(0f, 180f + Yaw[slot], 0f);
        }

        void Refresh()
        {
            bool on = isActiveAndEnabled && HeroCount > 0;
            if (_camera != null && _camera.enabled != on) _camera.enabled = on;
            if (_light != null && _light.enabled != on) _light.enabled = on;
            if (_image != null) _image.enabled = on;
        }

        void OnEnable() => Refresh();
        void OnDisable() => Refresh();

        void OnDestroy()
        {
            if (_world != null) Destroy(_world.gameObject);
            if (_target != null) _target.Release();
        }
    }
}
