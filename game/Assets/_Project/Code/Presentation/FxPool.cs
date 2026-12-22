using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Fixed pools of short effects (particles, expanding flashes, sword arcs): built once, reused, no allocation per
    /// frame. A full pool silently drops the new effect. Colliders are removed so effects never touch the ground probe.
    /// </summary>
    public sealed class FxPool
    {
        const int ParticleCount = 96;
        const int FlashCount = 16;
        const int ArcCount = 8;
        const float Gravity = 9f;

        struct Item
        {
            public Transform T;
            public Renderer R;
            public float Age, Life;
            public Vector3 Vel, StartScale, EndScale;
            public bool Active;
        }

        readonly Item[] _particles = new Item[ParticleCount];
        readonly Item[] _flashes = new Item[FlashCount];
        readonly Item[] _arcs = new Item[ArcCount];
        uint _seed = 12345u;

        public FxPool(Transform parent)
        {
            for (int i = 0; i < ParticleCount; i++) _particles[i] = Make(PrimitiveType.Cube, parent, null);
            for (int i = 0; i < FlashCount; i++) _flashes[i] = Make(PrimitiveType.Sphere, parent, null);
            var arc = BuildArcMesh();
            for (int i = 0; i < ArcCount; i++) _arcs[i] = Make(PrimitiveType.Quad, parent, arc);
        }

        static Item Make(PrimitiveType type, Transform parent, Mesh mesh)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            if (mesh != null) go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.SetActive(false);
            return new Item { T = go.transform, R = go.GetComponent<Renderer>() };
        }

        float Rand()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return (_seed >> 8) / 16777216f;
        }

        static int Free(Item[] items)
        {
            for (int i = 0; i < items.Length; i++) if (!items[i].Active) return i;
            return -1;
        }

        static void Activate(ref Item it, Vector3 pos, Color color, float life, Vector3 s0, Vector3 s1)
        {
            it.Active = true;
            it.Age = 0f;
            it.Life = life;
            it.StartScale = s0;
            it.EndScale = s1;
            it.T.position = pos;
            it.T.localScale = s0;
            it.R.sharedMaterial = FxMaterials.Get(color);
            it.T.gameObject.SetActive(true);
        }

        public void Burst(Vector3 pos, Color color, int count, float speed, float size, float life)
        {
            for (int n = 0; n < count; n++)
            {
                int i = Free(_particles);
                if (i < 0) return;
                var dir = new Vector3(Rand() * 2f - 1f, Rand() * 0.8f + 0.2f, Rand() * 2f - 1f).normalized;
                Activate(ref _particles[i], pos, color, life * (0.7f + 0.6f * Rand()), Vector3.one * size, Vector3.zero);
                _particles[i].Vel = dir * speed * (0.5f + Rand());
                _particles[i].T.rotation = Random.rotationUniform;
            }
        }

        /// <summary>Sphere that grows to <paramref name="diameter"/> then vanishes (flash on a hit, blast ring).</summary>
        public void Flash(Vector3 pos, Color color, float diameter, float life)
        {
            int i = Free(_flashes);
            if (i < 0) return;
            Activate(ref _flashes[i], pos, color, life, Vector3.one * (diameter * 0.4f), Vector3.one * diameter);
            _flashes[i].Vel = Vector3.zero;
        }

        /// <summary>A flat ring that spreads from the body outwards (the flash of an elimination: it never hides the body).</summary>
        public void Ring(Vector3 pos, Color color, float diameter, float life)
        {
            int i = Free(_flashes);
            if (i < 0) return;
            Activate(ref _flashes[i], pos, color, life, new Vector3(diameter * 0.4f, 0.04f, diameter * 0.4f), new Vector3(diameter, 0.04f, diameter));
            _flashes[i].Vel = Vector3.zero;
        }

        /// <summary>Flat sword arc in front of <paramref name="pos"/>, facing <paramref name="dir"/>, in the player's colour.</summary>
        public void Arc(Vector3 pos, Vector3 dir, Color color, float reach = 1.6f)
        {
            int i = Free(_arcs);
            if (i < 0) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            float k = Mathf.Max(0.3f, reach / 1.6f); // the real reach of the weapon (the light sword = 1)
            Activate(ref _arcs[i], pos, color, 0.10f, new Vector3(0.8f, 1f, 0.8f) * k, new Vector3(1.4f, 1f, 1.4f) * k);
            _arcs[i].T.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            _arcs[i].Vel = Vector3.zero;
        }

        public void Tick(float dt)
        {
            Tick(_particles, dt, true);
            Tick(_flashes, dt, false);
            Tick(_arcs, dt, false);
        }

        static void Tick(Item[] items, float dt, bool ballistic)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (!items[i].Active) continue;
                ref var it = ref items[i];
                it.Age += dt;
                if (it.Age >= it.Life)
                {
                    it.Active = false;
                    it.T.gameObject.SetActive(false);
                    continue;
                }
                float k = it.Age / it.Life;
                it.T.localScale = Vector3.Lerp(it.StartScale, it.EndScale, k);
                if (ballistic)
                {
                    it.Vel.y -= Gravity * dt;
                    it.T.position += it.Vel * dt;
                }
            }
        }

        /// <summary>Flat coloured ring under a player (about 0.7 m radius), parented so it follows.</summary>
        public static void CreateGroundRing(Transform parent, Material mat)
        {
            var go = new GameObject("PlayerRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh _ring;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _ring = null;

        static Mesh RingMesh()
        {
            if (_ring != null) return _ring;
            _ring = SectorMesh(0.55f, 0.78f, 0f, 360f, 32, "PlayerRing");
            return _ring;
        }

        // Quad primitive is replaced by an arc mesh: 130 degrees, radius 0.5..1 in local space, centred on +Z.
        static Mesh BuildArcMesh() => SectorMesh(0.9f, 1f, -65f, 65f, 12, "SwordArc"); // a thin line at the end of the reach: the weapon and the legs stay visible;

        static Mesh SectorMesh(float r0, float r1, float a0, float a1, int segs, string name)
        {
            var v = new Vector3[(segs + 1) * 2];
            var tri = new int[segs * 6];
            for (int s = 0; s <= segs; s++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (float)s / segs);
                float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                v[s * 2] = new Vector3(sin * r0, 0f, cos * r0);
                v[s * 2 + 1] = new Vector3(sin * r1, 0f, cos * r1);
            }
            for (int s = 0; s < segs; s++)
            {
                int b = s * 2, t = s * 6;
                // Up-facing only (the camera looks down).
                tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 3;
                tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
            }
            var m = new Mesh { name = name, vertices = v, triangles = tri };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
