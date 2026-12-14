using System;
using System.Collections.Generic;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CanapRena.LookTest
{
    /// <summary>Which look is shown. Default = the game as it is, nothing replaced, no volume, no camera change.</summary>
    public enum Look
    {
        Default = 0,
        A = 1,
        B = 2,
        C = 3,
        D = 4,
    }

    /// <summary>
    /// Style test (bible de DA, question 1): F1 = look A (painted), F2 = look B (clean toon), F3 = Default (back to the game as it is),
    /// F4 = look C (continuous painted decor + toon characters), F5 = look D (toon decor + painted characters).
    /// Also reads the launch option `-look A|B|C|D` (case-insensitive) itself; LaunchOptions.cs is untouched.
    /// Installs itself only in the LookTest scene or when `-look` is on the command line: every other run is unchanged.
    /// Materials are swapped per Renderer (originals remembered and restored). Blocks and players created later
    /// (temporary pillars, pooled slabs, new agents) are caught by a sweep every second.
    /// </summary>
    public sealed class LookSwitcher : MonoBehaviour
    {
        public const string SceneName = "LookTest";
        const float SweepPeriod = 1f; // each sweep allocates (FindObjectsByType): test mode only, never per frame
        const string OutlineName = "LookOutline";
        const string RingName = "PlayerRing";
        const string LitShaderName = "Universal Render Pipeline/Lit";

        public static LookSwitcher Instance { get; private set; }

        Look _look = Look.Default;
        Look _startLook = Look.Default;
        float _nextSweep;
        bool _warnedShader;
        bool _fadeDirty;
        OcclusionFader _fader;
        readonly Dictionary<Renderer, Material> _originals = new Dictionary<Renderer, Material>();
        readonly Dictionary<int, float> _tops = new Dictionary<int, float>(); // cell -> highest block top (m)
        const float EdgeDrop = 0.25f; // a neighbour lower by more than this is a drop, so a fall edge
        readonly List<GameObject> _outlines = new List<GameObject>();
        readonly List<Renderer> _dead = new List<Renderer>();
        readonly List<Renderer> _scratch = new List<Renderer>();
        const string FxPrefix = "Fx_";

        // ---- Key light of look C (light pass). The only place these values live. ----
        // Travel direction of the key light is Euler(KeyElevation, KeyYaw, 0). The light comes from +x and slightly -z, high in the sky:
        // for each of the 4 camera yaws (45, 135, 225, 315 deg: visible faces = one x face + one z face) the +x face is lit and the
        // z faces are about edge-on (half-lambert 0.43 / 0.57); the -x face is always in the shadow tint (0.22), the light-independent
        // edge glow keeps ramps and fall edges readable there. Every ramp slope stays lit
        // (N.L > 0.18 whatever its direction, so the slope is never in the shade of its own tilt).
        public const float KeyElevation = 55f;
        public const float KeyYaw = -75f;
        // Shadow acne / sawtooth: bias in the light component (usePipelineSettings = false), the URP asset is untouched
        // (asset: depth 1, normal 1). Higher normal bias for the thin 0.1 m ramp slabs seen at a grazing angle.
        public const float KeyShadowBias = 0.9f;
        public const float KeyShadowNormalBias = 1.6f;

        Light _keyLight;
        bool _keySaved;
        Quaternion _keyRotation;
        float _keyBias, _keyNormalBias;
        bool _keyUsePipeline;

        public Look Current => _look;

        // ---------- command line ----------

        /// <summary>True when `-look` is present (whatever its value).</summary>
        public static bool HasLookFlag(string[] args)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "-look", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Parses `-look A|B|C|D|Default` (case-insensitive). False when the flag or its value is missing or unknown.</summary>
        public static bool TryParseLook(string[] args, out Look look)
        {
            look = Look.Default;
            if (args == null) return false;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "-look", StringComparison.OrdinalIgnoreCase)) continue;
                string v = args[i + 1];
                if (string.Equals(v, "A", StringComparison.OrdinalIgnoreCase)) { look = Look.A; return true; }
                if (string.Equals(v, "B", StringComparison.OrdinalIgnoreCase)) { look = Look.B; return true; }
                if (string.Equals(v, "C", StringComparison.OrdinalIgnoreCase)) { look = Look.C; return true; }
                if (string.Equals(v, "D", StringComparison.OrdinalIgnoreCase)) { look = Look.D; return true; }
                if (string.Equals(v, "Default", StringComparison.OrdinalIgnoreCase)) { look = Look.Default; return true; }
                return false;
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoInstall()
        {
            var args = Environment.GetCommandLineArgs();
            bool flag = HasLookFlag(args);
            if (!flag && SceneManager.GetActiveScene().name != SceneName) return; // every other run: nothing installed
            if (FindFirstObjectByType<LookSwitcher>() != null) return;
            var go = new GameObject("LookSwitcher");
            var sw = go.AddComponent<LookSwitcher>();
            if (TryParseLook(args, out var look)) sw._startLook = look;
            else if (flag) Debug.LogWarning("[LookTest] -look expects A, B, C or D; staying on Default.");
        }

        // ---------- lifecycle ----------

        void Awake()
        {
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            if (_startLook != Look.Default) SetLook(_startLook);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Restore();
            ApplyKeyLight(false);
            LookPostFx.Apply(Look.Default);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) SetLook(Look.A);
                else if (kb.f2Key.wasPressedThisFrame) SetLook(Look.B);
                else if (kb.f3Key.wasPressedThisFrame) SetLook(Look.Default);
                else if (kb.f4Key.wasPressedThisFrame) SetLook(Look.C);
                else if (kb.f5Key.wasPressedThisFrame) SetLook(Look.D);
            }
            if (_look != Look.Default && Time.unscaledTime >= _nextSweep)
            {
                _nextSweep = Time.unscaledTime + SweepPeriod;
                Sweep();
            }
        }

        // ---------- look ----------

        public void SetLook(Look look)
        {
            if (look != Look.Default && !LookMaterials.Ready(look))
            {
                if (!_warnedShader)
                {
                    _warnedShader = true;
                    Debug.LogError("[LookTest] shaders of look " + look + " not found (compile error, or not in the build). Staying on " + _look + ".");
                }
                return;
            }
            // The fader lets go of whatever it holds (ghosts of the game, or the previous look) before the swap,
            // and captures the new materials after it.
            RescanFader();
            _look = look;
            if (!LookMaterials.HasOutline(look)) DestroyOutlines();
            if (look == Look.Default) Restore();
            else Sweep();
            RescanFader();
            ApplyKeyLight(look == Look.C);
            LookPostFx.Apply(look);
            Debug.Log("[LookTest] look = " + look);
        }

        // Look C only: re-aims the shadow-casting directional light and sets its shadow bias. Everything is remembered and restored
        // when another look is chosen, so A, B, D and Default render exactly as before.
        void ApplyKeyLight(bool on)
        {
            if (!on)
            {
                if (_keySaved && _keyLight != null)
                {
                    _keyLight.transform.rotation = _keyRotation;
                    _keyLight.shadowBias = _keyBias;
                    _keyLight.shadowNormalBias = _keyNormalBias;
                    var data = _keyLight.GetUniversalAdditionalLightData();
                    if (data != null) data.usePipelineSettings = _keyUsePipeline;
                }
                _keySaved = false;
                _keyLight = null;
                return;
            }
            if (_keySaved && _keyLight != null) return; // already applied
            _keySaved = false; // the saved light was destroyed (scene change, the switcher survives it): aim the new one
            var key = FindKeyLight();
            if (key == null) return;
            _keyLight = key;
            _keyRotation = key.transform.rotation;
            _keyBias = key.shadowBias;
            _keyNormalBias = key.shadowNormalBias;
            var ud = key.GetUniversalAdditionalLightData();
            _keyUsePipeline = ud != null && ud.usePipelineSettings;
            _keySaved = true;
            key.transform.rotation = Quaternion.Euler(KeyElevation, KeyYaw, 0f);
            key.shadowBias = KeyShadowBias;
            key.shadowNormalBias = KeyShadowNormalBias;
            if (ud != null) ud.usePipelineSettings = false;
        }

        // The sun if set, otherwise the brightest directional light that casts shadows.
        static Light FindKeyLight()
        {
            var sun = RenderSettings.sun;
            if (sun != null && sun.type == LightType.Directional && sun.shadows != LightShadows.None) return sun;
            Light best = null;
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i];
                if (l == null || !l.isActiveAndEnabled || l.type != LightType.Directional || l.shadows == LightShadows.None) continue;
                if (best == null || l.intensity > best.intensity) best = l;
            }
            return best;
        }

        /// <summary>Applies the current look now (editor capture, where Update does not run).</summary>
        public void ApplyNow()
        {
            if (_look != Look.Default) Sweep();
        }

        // ---------- sweep ----------

        void Sweep()
        {
            PurgeOriginals();
            _fadeDirty = false;
            var blocks = FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _tops.Clear();
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                float top = Top(b);
                int k = Key(b.X, b.Z);
                if (!_tops.TryGetValue(k, out var cur) || top > cur) _tops[k] = top;
            }
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b == null || !TryGetKit(b, out var kit)) continue;
                if (!b.TryGetComponent<Renderer>(out var r)) continue;
                Material m;
                if (b.Kind == CellKind.Ramp && !b.Temporary) m = LookMaterials.Ramp(_look);
                else if (b.Temporary && b.Kind == CellKind.Floor) m = LookMaterials.Tinted(_look, Kit.Floor, LookMaterials.Tint.Ice);
                else if (b.Bounces && !b.Temporary && kit == Kit.Wall) m = LookMaterials.Tinted(_look, Kit.Wall, LookMaterials.Tint.Bounce);
                else m = LookMaterials.Block(_look, kit);
                if (Assign(r, m, true) && (b.Kind == CellKind.Wall || b.Kind == CellKind.Cover)) _fadeDirty = true;
            }
            SweepPlayers();
            if (_fadeDirty) RescanFader(); // a block got its look material after the last capture (pooled pillar)
            if (_look == Look.C && _keyLight == null) ApplyKeyLight(true); // new scene: its key light is aimed on the next sweep
        }

        // The OcclusionFader stays on with every look. The look shaders fade by dithering (_BaseColor.a, property _LookFade),
        // and the fader re-captures the block materials when asked: no fight, no blinking.
        void RescanFader()
        {
            if (_fader == null) _fader = FindFirstObjectByType<OcclusionFader>();
            if (_fader != null) _fader.ForceRescan();
        }

        // Renderers destroyed since (rebuilt arena, removed agents) leave the map.
        void PurgeOriginals()
        {
            _dead.Clear();
            foreach (var pair in _originals)
                if (pair.Key == null) _dead.Add(pair.Key);
            for (int i = 0; i < _dead.Count; i++) _originals.Remove(_dead[i]);
            _dead.Clear();
        }

        static int Key(int x, int z) => ((x + 1) << 16) | ((z + 1) & 0xFFFF);

        bool TryGetKit(ArenaBlock b, out Kit kit)
        {
            kit = Kit.Floor;
            if (b.Temporary)
            {
                kit = b.Kind == CellKind.Cover ? Kit.Pillar : Kit.Floor; // pooled pillar / slab
                return true;
            }
            switch (b.Kind)
            {
                case CellKind.Floor: kit = IsFallEdge(b) ? Kit.Edge : Kit.Floor; return true;
                case CellKind.Ramp: kit = Kit.Floor; return true;
                case CellKind.Wall: kit = Kit.Wall; return true;
                case CellKind.Cover: kit = b.Destructible ? Kit.Destructible : Kit.Cover; return true;
                default: return false;
            }
        }

        // A floor block with a missing neighbour (void, collapsed ring, map border) or a lower one (side of a raised plateau) is a fall edge.
        bool IsFallEdge(ArenaBlock b)
        {
            float limit = Top(b) - EdgeDrop;
            return Lower(b.X + 1, b.Z, limit) || Lower(b.X - 1, b.Z, limit) || Lower(b.X, b.Z + 1, limit) || Lower(b.X, b.Z - 1, limit);
        }

        bool Lower(int x, int z, float limit) => !_tops.TryGetValue(Key(x, z), out var t) || t < limit;

        static float Top(ArenaBlock b) => b.TryGetComponent<Renderer>(out var r) ? r.bounds.max.y : b.transform.position.y;

        void SweepPlayers()
        {
            var agents = FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < agents.Length; i++)
            {
                var a = agents[i];
                if (a != null && a.Simulation != null) ApplyPlayer(a.transform, a.Simulation.Id);
            }
            var marks = FindObjectsByType<LookTestPlayer>(FindObjectsSortMode.None);
            for (int i = 0; i < marks.Length; i++)
                if (marks[i] != null) ApplyPlayer(marks[i].transform, marks[i].PlayerId);
        }

        void ApplyPlayer(Transform root, int id)
        {
            root.GetComponentsInChildren(true, _scratch);
            for (int i = 0; i < _scratch.Count; i++)
            {
                var r = _scratch[i];
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue; // particles, trails, lines stay as they are
                string n = r.gameObject.name;
                if (n == OutlineName || n == RingName) continue;
                var cur = r.sharedMaterial;
                if (cur == null || cur.name.StartsWith(FxPrefix, StringComparison.Ordinal)) continue; // FX (FxMaterials) parented under an agent
                // Only plain URP/Lit character materials are replaced; custom FX materials are left alone.
                if (!LookMaterials.IsLookMaterial(cur) && (cur.shader == null || cur.shader.name != LitShaderName)) continue;
                Assign(r, LookMaterials.Player(_look, id), false);
                if (LookMaterials.HasOutline(_look) && r is MeshRenderer) EnsureOutline(r, id);
            }
        }

        // Returns true when the material changed. Decor: the fader's property block (fade colour) is dropped with the swap.
        bool Assign(Renderer r, Material wanted, bool decor)
        {
            var cur = r.sharedMaterial;
            if (cur == wanted) return false;
            if (cur != null && cur.name.EndsWith("_See", StringComparison.Ordinal))
            {
                // Ghost of the game's fader (switching from Default): the fader let go of it in RescanFader, this is a late arrival.
                r.SetPropertyBlock(null);
                r.sharedMaterial = wanted;
                return true;
            }
            if (cur != null && !_originals.ContainsKey(r) && !LookMaterials.IsLookMaterial(cur)) _originals[r] = cur;
            if (decor) r.SetPropertyBlock(null);
            r.sharedMaterial = wanted;
            return true;
        }

        void EnsureOutline(Renderer source, int id)
        {
            var existing = source.transform.Find(OutlineName);
            MeshRenderer outline;
            if (existing != null)
            {
                outline = existing.GetComponent<MeshRenderer>();
                if (outline == null) return;
                existing.gameObject.SetActive(true);
            }
            else
            {
                var filter = source.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) return;
                var go = new GameObject(OutlineName);
                go.layer = source.gameObject.layer;
                go.transform.SetParent(source.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                outline = go.AddComponent<MeshRenderer>();
                outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                outline.receiveShadows = false;
                _outlines.Add(go);
            }
            outline.sharedMaterial = LookMaterials.Outline(id);
        }

        void DestroyOutlines()
        {
            for (int i = 0; i < _outlines.Count; i++) DestroyObject(_outlines[i]);
            _outlines.Clear();
        }

        void Restore()
        {
            DestroyOutlines();
            foreach (var pair in _originals)
            {
                var r = pair.Key;
                if (r == null || pair.Value == null) continue;
                var cur = r.sharedMaterial;
                if (cur != null && cur.name.EndsWith("_See", StringComparison.Ordinal)) continue;
                r.sharedMaterial = pair.Value;
                if (r.GetComponent<ArenaBlock>() != null) r.SetPropertyBlock(null); // drops a stale fade colour
            }
            _originals.Clear();
        }

        static void DestroyObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
    }
}
