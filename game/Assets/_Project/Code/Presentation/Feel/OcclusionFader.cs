using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Makes the blocks that hide a living player from the main camera see-through. One shared transparent material
    /// per block material (created once), the per-block alpha goes through one reused MaterialPropertyBlock.
    /// Walls and covers only (floors and ramps never hide anyone). No per-frame allocation once set up.
    /// </summary>
    public sealed class OcclusionFader : MonoBehaviour
    {
        const float ScanInterval = 2f; // a rescan allocates (FindObjectsByType): rare, never per frame
        /// <summary>Optional transparent material asset under Resources (created by the CanapRena menu), see GhostOf.</summary>
        public const string GhostTemplate = "GhostBlock";
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        sealed class Entry
        {
            public ArenaBlock Block;
            public Renderer Renderer;
            public Material Original;
            public Material Ghost;
            public Color Base;
            public float Alpha = 1f;
        }

        readonly List<Entry> _entries = new List<Entry>();
        readonly List<Bounds> _bounds = new List<Bounds>();
        readonly List<Vector3> _players = new List<Vector3>();
        readonly List<int> _selected = new List<int>();
        readonly Dictionary<Material, Material> _ghosts = new Dictionary<Material, Material>();
        readonly List<ArenaBlock> _scratch = new List<ArenaBlock>();
        /// <summary>The director's id to agent map (read each frame, never modified here).</summary>
        public Dictionary<int, PlayerAgent> Agents;
        bool[] _mark = new bool[0];
        MaterialPropertyBlock _mpb;
        FeelTuning _tuning;
        float _nextScan;
        int _cachedCount = -1;

        void Awake()
        {
            _tuning = FeelTuning.Load();
            _mpb = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                Rescan();
            }
            var cam = Camera.main;
            if (cam == null || _entries.Count == 0) return;

            _players.Clear();
            if (Agents != null)
                foreach (var kv in Agents)
                {
                    var a = kv.Value;
                    if (a == null || a.Simulation == null || a.Simulation.IsRemoved || a.Simulation.State != PlayerLifeState.Alive) continue;
                    _players.Add(a.transform.position);
                }

            // Pooled temporary blocks (pillars) move when reused: their cached bounds follow (a struct copy, no allocation).
            for (int i = 0; i < _entries.Count; i++)
            {
                var te = _entries[i];
                if (te.Block != null && te.Block.Temporary && te.Renderer != null) _bounds[i] = te.Renderer.bounds;
            }
            OcclusionSelector.Select(cam.transform.position, _players, _bounds, _selected);
            if (_mark.Length < _entries.Count) _mark = new bool[_entries.Count]; // only after a rescan
            System.Array.Clear(_mark, 0, _mark.Length);
            for (int i = 0; i < _selected.Count; i++) _mark[_selected[i]] = true; // O(1) lookup instead of List.Contains per block

            float step = Time.unscaledDeltaTime / Mathf.Max(_tuning.occluderFadeSeconds, 0.001f);
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Block == null) continue;
                if (!e.Block.gameObject.activeInHierarchy)
                {
                    // A pooled pillar hidden while faded comes back opaque on its next use.
                    if (e.Block.Temporary && e.Alpha < 1f) { e.Alpha = 1f; Apply(e); }
                    continue;
                }
                float target = _mark[i] ? _tuning.occluderAlpha : 1f;
                if (Mathf.Approximately(e.Alpha, target) && (target < 1f || e.Renderer.sharedMaterial == e.Original)) continue;
                e.Alpha = Mathf.MoveTowards(e.Alpha, target, step * (1f - _tuning.occluderAlpha));
                Apply(e);
            }
        }

        void Apply(Entry e)
        {
            if (e.Alpha >= 0.999f)
            {
                e.Alpha = 1f;
                e.Renderer.sharedMaterial = e.Original;
                e.Renderer.SetPropertyBlock(null);
                return;
            }
            if (e.Renderer.sharedMaterial != e.Ghost) e.Renderer.sharedMaterial = e.Ghost;
            var c = e.Base;
            c.a = e.Alpha;
            _mpb.SetColor(BaseColorId, c);
            e.Renderer.SetPropertyBlock(_mpb);
        }

        void Rescan()
        {
            var all = FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            // Same block count is not enough: a rebuilt arena (rematch, same map) has new blocks, the old ones are destroyed.
            if (all.Length == _cachedCount && !HasDestroyedEntry()) return;
            _cachedCount = all.Length;
            ReleaseEntries();
            _entries.Clear();
            _bounds.Clear();
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                if (b.Kind != CellKind.Wall && b.Kind != CellKind.Cover) continue;
                var r = b.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial == null) continue;
                var orig = r.sharedMaterial;
                var e = new Entry { Block = b, Renderer = r, Original = orig, Ghost = GhostOf(orig) };
                e.Base = orig.HasProperty(BaseColorId) ? orig.GetColor(BaseColorId) : orig.color;
                _entries.Add(e);
                _bounds.Add(r.bounds);
            }
        }

        bool HasDestroyedEntry()
        {
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Block == null || _entries[i].Renderer == null) return true;
            return false;
        }

        void ReleaseEntries()
        {
            // Blocks that survive go back to their own material; destroyed ones are skipped.
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null) continue;
                e.Renderer.sharedMaterial = e.Original;
                e.Renderer.SetPropertyBlock(null);
            }
        }

        void OnDestroy()
        {
            ReleaseEntries();
            foreach (var kv in _ghosts) if (kv.Value != null) Destroy(kv.Value);
            _ghosts.Clear();
        }

        Material GhostOf(Material orig)
        {
            if (_ghosts.TryGetValue(orig, out var g) && g != null) return g;
            // The Resources template is a real material asset with the transparent keyword enabled: it keeps the URP
            // transparent shader variant in player builds (a keyword set only at runtime can be stripped).
            var template = Resources.Load<Material>(GhostTemplate);
            if (template != null)
            {
                g = new Material(template) { name = orig.name + "_See" };
                if (orig.HasProperty(BaseColorId)) g.SetColor(BaseColorId, orig.GetColor(BaseColorId));
                _ghosts[orig] = g;
                return g;
            }
            g = new Material(orig) { name = orig.name + "_See" };
            g.SetFloat("_Surface", 1f);
            g.SetFloat("_Blend", 0f);
            g.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            g.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            g.SetFloat("_ZWrite", 0f);
            g.SetOverrideTag("RenderType", "Transparent");
            g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            g.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            _ghosts[orig] = g;
            return g;
        }
    }
}
