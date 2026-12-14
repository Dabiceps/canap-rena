using System;
using System.Collections.Generic;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.LookTest
{
    /// <summary>Which look is shown. Default = the game as it is, nothing replaced, no volume, no camera change.</summary>
    public enum Look
    {
        Default = 0,
        A = 1,
        B = 2,
    }

    /// <summary>
    /// Style test (bible de DA, question 1): F1 = look A (painted), F2 = look B (clean toon), F3 = Default (back to the game as it is).
    /// Also reads the launch option `-look A|B` (case-insensitive) itself; LaunchOptions.cs is untouched.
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
        readonly Dictionary<Renderer, Material> _originals = new Dictionary<Renderer, Material>();
        readonly HashSet<int> _occupied = new HashSet<int>();
        readonly List<GameObject> _outlines = new List<GameObject>();
        readonly List<OcclusionFader> _suspended = new List<OcclusionFader>();
        readonly List<Renderer> _dead = new List<Renderer>();
        readonly List<Renderer> _scratch = new List<Renderer>();
        const string FxPrefix = "Fx_";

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

        /// <summary>Parses `-look A|B|Default` (case-insensitive). False when the flag or its value is missing or unknown.</summary>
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
            else if (flag) Debug.LogWarning("[LookTest] -look expects A or B; staying on Default.");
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
            _look = look;
            if (look != Look.B) DestroyOutlines();
            if (look == Look.Default) Restore();
            else Sweep();
            LookPostFx.Apply(look);
            Debug.Log("[LookTest] look = " + look);
        }

        /// <summary>Applies the current look now (editor capture, where Update does not run).</summary>
        public void ApplyNow()
        {
            if (_look != Look.Default) Sweep();
        }

        // ---------- sweep ----------

        void Sweep()
        {
            SuspendFaders();
            PurgeOriginals();
            var blocks = FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _occupied.Clear();
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b != null && b.gameObject.activeInHierarchy) _occupied.Add(Key(b.X, b.Z));
            }
            for (int i = 0; i < blocks.Length; i++)
            {
                var b = blocks[i];
                if (b == null || !TryGetKit(b, out var kit)) continue;
                if (!b.TryGetComponent<Renderer>(out var r)) continue;
                Material m;
                if (b.Temporary && b.Kind == CellKind.Floor) m = LookMaterials.Tinted(_look, Kit.Floor, LookMaterials.Tint.Ice);
                else if (b.Bounces && !b.Temporary && kit == Kit.Wall) m = LookMaterials.Tinted(_look, Kit.Wall, LookMaterials.Tint.Bounce);
                else m = LookMaterials.Block(_look, kit);
                Assign(r, m);
            }
            SweepPlayers();
        }

        // OcclusionFader puts its captured material back every frame: it would fight the look (blinking walls).
        // While a look is on, the faders are switched off; Restore puts the originals back, then turns them on again.
        void SuspendFaders()
        {
            var f = FindFirstObjectByType<OcclusionFader>();
            if (f == null || !f.enabled) return;
            f.enabled = false;
            _suspended.Add(f);
        }

        void ResumeFaders()
        {
            for (int i = 0; i < _suspended.Count; i++)
                if (_suspended[i] != null) _suspended[i].enabled = true;
            _suspended.Clear();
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

        // A floor block with a missing neighbour (void, collapsed ring, map border) is a fall edge.
        bool IsFallEdge(ArenaBlock b)
        {
            return !_occupied.Contains(Key(b.X + 1, b.Z)) || !_occupied.Contains(Key(b.X - 1, b.Z))
                || !_occupied.Contains(Key(b.X, b.Z + 1)) || !_occupied.Contains(Key(b.X, b.Z - 1));
        }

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
                Assign(r, LookMaterials.Player(_look, id));
                if (_look == Look.B && r is MeshRenderer) EnsureOutline(r, id);
            }
        }

        void Assign(Renderer r, Material wanted)
        {
            var cur = r.sharedMaterial;
            if (cur == wanted) return;
            if (cur != null && cur.name.EndsWith("_See", StringComparison.Ordinal))
            {
                // Ghost of a suspended OcclusionFader: the fader still holds the original and fades it back once resumed.
                r.SetPropertyBlock(null);
                r.sharedMaterial = wanted;
                return;
            }
            if (cur != null && !_originals.ContainsKey(r) && !LookMaterials.IsLookMaterial(cur)) _originals[r] = cur;
            r.sharedMaterial = wanted;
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
            }
            _originals.Clear();
            ResumeFaders(); // after the originals are back: a fader rescan captures the game's materials, never a look's
        }

        static void DestroyObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
    }
}
