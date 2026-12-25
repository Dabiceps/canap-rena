using CanapRena.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CanapRena.Presentation
{
    /// <summary>What a spell effect can be drawn with.</summary>
    enum Look { Fire, FireWall, FireGround, Light, Shade, Ground, Bolt, IceA, IceB, IceC, Block, Piece0, Piece1, Piece2, Piece3, Piece4, Piece5, StoneA, StoneB, StoneC, Wave, Wind, Ink, Mirror, Shard0, Shard1, Shard2, Shard3, Shard4, Shard5, Pebble, Flint, TuskA, TuskB, TuskC, Crown, Funnel, FrozenA, FrozenB, FrozenC, Count }

    /// <summary>
    /// Fixed set of renderers, made once and asked again every image: nothing is created or thrown away while playing. A full set drops what comes next.
    /// Also holds the real lights of the spells: four at most, the strongest ones asked for. The ground itself is lit by <see cref="Look.Light"/>, which costs one quad.
    /// </summary>
    sealed class MagicPool
    {
        public const int MaxLamps = 4;
        static readonly int[] Room = { 200, 36, 40, 140, 190, 170, 72, 48, 48, 48, 4, 4, 4, 4, 4, 4, 4, 90, 90, 90, 44, 48, 44, 24, 12, 12, 12, 12, 12, 12, 150, 70, 130, 130, 130, 28, 28, 24, 24, 24 };
        static readonly string[] Shaders = { "Fire", "Fire", "Fire", "Light", "Shade", "Ground", "Bolt", "Ice", "Ice", "Ice", "Glass", "Glass", "Glass", "Glass", "Glass", "Glass", "Glass", "Stone", "Stone", "Stone", "Wave", "Wind", "Ink", "Rime", "Rime", "Rime", "Rime", "Rime", "Rime", "Rime", "Stone", "Rime", "Rime", "Rime", "Rime", "Crown", "Wind", "Rime", "Rime", "Rime" };
        static readonly int A = Shader.PropertyToID("_A"), B = Shader.PropertyToID("_B"), C = Shader.PropertyToID("_C"), D = Shader.PropertyToID("_D"), E = Shader.PropertyToID("_E");

        readonly Transform _root;
        readonly Transform[][] _items = new Transform[(int)Look.Count][];
        readonly MeshRenderer[][] _renderers = new MeshRenderer[(int)Look.Count][];
        readonly int[] _used = new int[(int)Look.Count], _shown = new int[(int)Look.Count];
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Light[] _lamps = new Light[MaxLamps];
        readonly float[] _force = new float[MaxLamps];
        readonly bool[] _shared = new bool[MaxLamps];
        readonly Mesh[] _meshes = new Mesh[(int)Look.Count];
        readonly Material[] _materials = new Material[(int)Look.Count];

        /// <summary>False when a shader is missing: the grey shapes are then drawn instead.</summary>
        public bool Ready { get; }
        /// <summary>Renderers in use this image (tests).</summary>
        public int Drawn { get { int n = 0; foreach (int u in _used) n += u; return n; } }
        public int Created { get; }
        public int DrawnOf(Look look) => _used[(int)look];

        public MagicPool(Transform root)
        {
            _root = root;
            Mesh quad = MagicMeshes.Quad(false), ground = MagicMeshes.Quad(true);
            Ready = true;
            for (int k = 0; k < (int)Look.Count; k++)
            {
                var shader = Resources.Load<Shader>("Magie/Magic" + Shaders[k]);
                if (shader == null || !shader.isSupported) { Ready = false; Debug.LogWarning("[Magie] shader missing: " + Shaders[k]); return; }
                var look = (Look)k;
                _materials[k] = new Material(shader) { name = "Magic_" + look, hideFlags = HideFlags.DontSave, enableInstancing = true }; // a hundred pebbles: one draw
                _meshes[k] = look == Look.FireWall ? MagicMeshes.Tube(40) : look == Look.Crown ? MagicMeshes.Tube(56) : look == Look.FireGround || look == Look.Light || look == Look.Shade || look == Look.Ground ? ground
                    : look == Look.IceA ? MagicMeshes.Crystal(3, 6, 0.42f) : look == Look.IceB ? MagicMeshes.Crystal(11, 5, 0.55f) : look == Look.IceC ? MagicMeshes.Crystal(23, 5, 0.34f) : look == Look.Block ? MagicMeshes.IceBlock() : look >= Look.Piece0 && look <= Look.Piece5 ? MagicMeshes.IcePiece(look - Look.Piece0) : look == Look.Mirror ? MagicMeshes.MirrorSlab() : look >= Look.Shard0 && look <= Look.Shard5 ? MagicMeshes.MirrorPiece(look - Look.Shard0)
                    : look == Look.StoneA || look == Look.FrozenA ? MagicMeshes.Block(2, 0.05f) : look == Look.StoneB || look == Look.FrozenB ? MagicMeshes.Block(9, 0.07f) : look == Look.StoneC || look == Look.FrozenC ? MagicMeshes.Block(31, 0.16f) : look == Look.Pebble ? MagicMeshes.Rock(47) : look == Look.Flint ? MagicMeshes.Rock(53)
                    : look == Look.TuskA ? MagicMeshes.Crystal(5, 6, 0.46f) : look == Look.TuskB ? MagicMeshes.Crystal(17, 5, 0.60f) : look == Look.TuskC ? MagicMeshes.Crystal(29, 5, 0.36f)
                    : look == Look.Wave ? MagicMeshes.Grid(44, 26) : look == Look.Wind ? MagicMeshes.Ribbons(9, 30) : look == Look.Funnel ? MagicMeshes.Funnel(44, 14) : quad;
                if (look == Look.FireGround || look == Look.Funnel) _materials[k].SetFloat("_Under", 6f); // CompareFunction.NotEqual
                if (look == Look.Block) _materials[k].SetVectorArray("_Cuts", MagicMeshes.Cuts);
                if (look == Look.Mirror) _materials[k].SetVectorArray("_Cuts", MagicMeshes.MirrorCuts);
                _items[k] = new Transform[Room[k]];
                _renderers[k] = new MeshRenderer[Room[k]];
                bool solid = Shaders[k] == "Stone" || Shaders[k] == "Rime";
                for (int i = 0; i < Room[k]; i++)
                {
                    var go = new GameObject("Magic" + look);
                    go.transform.SetParent(root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = _meshes[k];
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = _materials[k];
                    r.shadowCastingMode = solid && look != Look.Pebble && look != Look.Flint && look != Look.TuskB && look != Look.TuskC ? /* small pieces: their shadow is not seen, and costs a draw per shadow map */ ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = solid;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.enabled = false;
                    _items[k][i] = go.transform;
                    _renderers[k][i] = r;
                }
                Created += Room[k];
            }
            for (int i = 0; i < MaxLamps; i++)
            {
                _lamps[i] = new GameObject("MagicLamp").AddComponent<UnityEngine.Light>();
                _lamps[i].transform.SetParent(root, false);
                _lamps[i].type = LightType.Point;
                _lamps[i].shadows = LightShadows.None;
                _lamps[i].enabled = false;
            }
        }

        public void Dispose()
        {
            foreach (var m in _materials) if (m != null) Object.Destroy(m);
            foreach (var m in _meshes) if (m != null) Object.Destroy(m);
        }

        public void Begin()
        {
            System.Array.Clear(_used, 0, _used.Length);
            System.Array.Clear(_force, 0, _force.Length);
        }

        /// <summary>Switches off what was not asked for since <see cref="Begin"/>.</summary>
        public void End()
        {
            if (!Ready) return;
            for (int k = 0; k < _used.Length; k++)
            {
                for (int i = _used[k]; i < _shown[k]; i++) _renderers[k][i].enabled = false;
                _shown[k] = _used[k];
            }
            for (int i = 0; i < MaxLamps; i++)
            {   // several fires at the same place: together, hardly more than one
                if (_force[i] <= 0f || !_shared[i]) continue;
                float all = 0f, range = _lamps[i].range;
                for (int j = 0; j < MaxLamps; j++) if (_force[j] > 0f && _shared[j]) all += _force[j] * Mathf.Clamp01(1.4f - (_lamps[j].transform.position - _lamps[i].transform.position).magnitude / range);
                _lamps[i].intensity = _force[i] * Mathf.Min(1f, Mathf.Max(8f, _force[i]) / Mathf.Max(all, 0.01f));
            }
            for (int i = 0; i < MaxLamps; i++) if (_lamps[i].enabled != _force[i] > 0f) _lamps[i].enabled = _force[i] > 0f;
        }

        /// <summary>What the stones, the funnel and the wave are made of until told otherwise: matter (1 fire, 2 ice, 3 lightning), how much 0-1, time, 1 = no flashes. See MagicView.Combos.</summary>
        public Vector4 Taken;

        // Same shape, other matter.
        void Remake(ref Look look, ref Vector4 a, ref Vector4 b, in Vector4 c, ref Vector4 d, ref Vector4 e)
        {
            if (look == Look.Wind || look == Look.Funnel) d = new Vector4(Taken.x, Taken.y, Taken.w);
            else if (look == Look.Wave) { d = Taken; if (Taken.x == 2f) a.z = 3f + c.z * 0.7f; } // ice: it stands still
            else if (look >= Look.StoneA && look <= Look.StoneC || look == Look.Pebble)
            {
                if (Taken.x != 2f || Taken.y < 0.5f) { b = Taken; return; }
                look = look == Look.Pebble ? Look.Flint : Look.FrozenA + (look - Look.StoneA); a = new Vector4(a.x, 0f, 0.7f * (1f - Taken.y), a.z); e = new Vector4(1f, 0f); // white first, then clear
            }
        }

        /// <summary>One shape for this image. <paramref name="order"/> decides what covers what between see-through things. False = no room left.</summary>
        public bool Draw(Look look, Vector3 position, Quaternion rotation, Vector3 scale, int order, Vector4 a, Vector4 b = default, Vector4 c = default, Vector4 d = default, Vector4 e = default)
        {
            if (look == Look.Light || look == Look.Shade || look == Look.Ground || look == Look.FireGround) order -= 5; // on the ground: before all that stands
            if (Taken.y > 0f) Remake(ref look, ref a, ref b, in c, ref d, ref e);
            int k = (int)look, i = _used[k];
            if (i >= _items[k].Length) return false;
            _used[k] = i + 1;
            var t = _items[k][i];
            t.SetPositionAndRotation(position, rotation);
            t.localScale = scale;
            var r = _renderers[k][i];
            _block.SetVector(A, a); _block.SetVector(B, b); _block.SetVector(C, c); _block.SetVector(D, d); _block.SetVector(E, e);
            r.SetPropertyBlock(_block);
            if (r.sortingOrder != order) r.sortingOrder = order;
            if (!r.enabled) r.enabled = true;
            return true;
        }

        /// <summary>A real light, for the bodies and the walls around. <paramref name="shared"/>: with the others like it nearby, it gives no more than one.</summary>
        public void Lamp(Vector3 position, Color color, float force, float range, bool shared = false)
        {
            if (FeelOptions.ReducedFlashes) force *= 0.35f;
            if (force <= 0.05f) return;
            int at = 0;
            for (int i = 1; i < MaxLamps; i++) if (_force[i] < _force[at]) at = i;
            if (_force[at] >= force) return;
            _force[at] = force; _shared[at] = shared;
            _lamps[at].transform.position = position;
            _lamps[at].color = color; _lamps[at].intensity = force; _lamps[at].range = range;
        }
    }
}
