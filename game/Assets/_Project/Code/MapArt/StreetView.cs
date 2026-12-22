using System.Collections.Generic;
using System.Threading.Tasks;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Draws a map of <see cref="MapTheme"/>: one object per sudden-death zone (ground, houses, objects, lights), kept in step with the
    /// terrain (broken walls, fallen roofs). An announced zone trembles and glows red, then slides away when the terrain drops it.
    /// Presentation only: reads the terrain, the world and the round events, never writes to them.
    /// </summary>
    [DefaultExecutionOrder(60)] // after the GroupCamera: the windows open along the real line of sight
    public sealed class StreetView : MonoBehaviour
    {
        const float SlideSeconds = 2.6f, TorsoHeight = 1f;

        sealed class Zone
        {
            public Transform Root;
            public Material GroundPaint, HousePaint, ObjectPaint;
            public Light[] Lights;
            public float[] Intensities;
            public Vector3 Pivot;
            public Vector2Int Cell;             // any cell of the zone
            public bool Announced, Fallen;
            public float Alarm, SlideTime;
        }

        sealed class Piece
        {
            public GroundPiece Def;
            public MeshFilter View;
            public Mesh Whole, Live;            // Whole = as at the start of a round; Live = rebuilt when a block or a neighbour goes
            public Task<MeshBuffer> Next;       // ground to show when the announced zone goes
            public Task<MeshBuffer> Redraw;     // a block broke: ready within a frame or two
            public bool Dirty;
        }

        sealed class PropView
        {
            public StreetProp Def;
            public MeshFilter House, Objects;   // House = null for a crate or a bell
            public int Signature;
        }

        struct Chunk { public Transform T; public Vector3 Velocity, Spin; public float Life; }

        ArenaMap _map;
        /// <summary>The map drawn here (the sound of the steps reads its floors).</summary>
        public ArenaMap Map => _map;
        GridTerrain _terrain;
        StreetMeshes _meshes;
        MapTheme _theme;
        Zone[] _zones;
        Piece[] _pieces;
        bool[] _start;                          // cells with a block at the start of a round
        int _announced = -1;
        readonly List<Vector4> _covers = new List<Vector4>();
        readonly List<PropView> _props = new List<PropView>();
        readonly Vector4[] _heads = new Vector4[4];
        Texture2D _heights;
        float[] _heightData;
        bool[] _solid, _roofed;
        int _version = int.MinValue;
        Chunk[] _chunks;
        int _nextChunk;
        const int Slat = 16, Iron = 17;         // below: a Paint
        Mesh[] _chunkMeshes;
        Material _chunkPaint, _chunkObjectPaint;
        VolumeProfile _profile;
        Camera _cam;
        readonly System.Random _random = new System.Random(7);

        /// <summary>True for the maps drawn here; the others are plain blocks (ArenaBuilder).</summary>
        public static bool Draws(string view) => MapTheme.Get(view) != null;

        public static StreetView Create(ArenaMap map, GridTerrain terrain, Transform parent)
        {
            var v = new GameObject("StreetView").AddComponent<StreetView>();
            v.transform.SetParent(parent, false);
            v.Build(map, terrain);
            return v;
        }

        void Build(ArenaMap map, GridTerrain terrain)
        {
            _map = map;
            _terrain = terrain;
            _theme = MapTheme.Get(map.View);
            _meshes = new StreetMeshes(map, _theme);
            StreetPalette.Push(_theme);
            Shader.SetGlobalVector("_StreetOrigin", map.Origin);
            _start = new bool[map.Width * map.Depth];
            for (int i = 0; i < _start.Length; i++) _start[i] = Solid(i);

            int n = _meshes.ZoneCount;
            var all = new bool[n];
            for (int i = 0; i < n; i++) all[i] = true;
            var grounds = new Task<MeshBuffer>[_meshes.Pieces.Count];
            for (int i = 0; i < grounds.Length; i++) { var def = _meshes.Pieces[i]; grounds[i] = Task.Run(() => _meshes.Ground(def, all, _start)); }
            _zones = new Zone[n];
            for (int i = 0; i < n; i++) _zones[i] = BuildZone(i);
            _pieces = new Piece[grounds.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                var def = _meshes.Pieces[i];
                var zone = _zones[def.Zone];
                var whole = grounds[i].Result.ToMesh("Ground" + i);
                _pieces[i] = new Piece { Def = def, Whole = whole, View = Part("Ground", zone.Root, whole, zone.GroundPaint) };
            }
            foreach (var def in _meshes.Props)
            {
                var p = new PropView { Def = def, Signature = Signature(def) };
                var zone = _zones[def.Zone];
                if (def.Roof >= 0) p.House = Part(def.Look, zone.Root, _meshes.House(def, terrain).ToMesh(def.Look), zone.HousePaint);
                p.Objects = Part(def.Look + "Objects", zone.Root, _meshes.Objects(def, terrain).ToMesh(def.Look + "Objects"), zone.ObjectPaint);
                _props.Add(p);
            }
            BuildScenery();

            _heightData = new float[map.Width * map.Depth];
            _heights = new Texture2D(map.Width, map.Depth, TextureFormat.RFloat, false, true)
                { name = "StreetHeight", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Shader.SetGlobalTexture("_StreetHeight", _heights);
            Shader.SetGlobalVector("_StreetSize", new Vector4(map.Width, map.Depth, 0f, 0f));
            _solid = (bool[])_start.Clone();
            _roofed = new bool[_heightData.Length];
            for (int i = 0; i < _roofed.Length; i++) _roofed[i] = terrain.HasRoof(i % map.Width, i / map.Width);
            BuildChunks();
            SetLight();
            Sync();
        }

        // What nobody reaches: painted picture far below, hills and trees, still waters.
        void BuildScenery()
        {
            var far = StreetPalette.Create("Street_Far");
            far.SetFloat("_Far", 1f);
            var scenery = Part("Scenery", transform, MapScenery.Build(_map, _theme).ToMesh("Scenery"), far);
            scenery.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (_theme.Backdrop != Backdrop.City) Picture("Backdrop", transform, MapScenery.Plane(_map, _theme.BackdropY), _theme.Backdrop);
            if (_theme.Backdrop == Backdrop.Valley) Picture("Lake", transform, MapScenery.Lake(_map), Backdrop.Lake);
            foreach (var t in _map.Things)
            {
                StreetObjects.Shape(t, _covers);
                if (t.Kind == "honey") Picture("Honey", _zones[t.Zone].Root, MapScenery.Pool(t), Backdrop.Honey);
            }
        }

        static void Picture(string name, Transform parent, MeshBuffer shape, Backdrop kind)
        {
            var paint = StreetPalette.Create("Street_" + kind, StreetPalette.BackdropShaderName);
            paint.SetFloat("_Kind", (int)kind);
            var r = Part(name, parent, shape.ToMesh(name), paint).GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        Zone BuildZone(int k)
        {
            var z = new Zone { Root = new GameObject("Zone" + k).transform };
            z.Root.SetParent(transform, false);
            z.GroundPaint = StreetPalette.Create("Street_Ground" + k);
            if (_theme.OpenGround) z.GroundPaint.SetFloat("_Window", 2f);
            z.HousePaint = StreetPalette.Create("Street_Houses" + k);
            z.HousePaint.SetFloat("_Window", 1f);
            z.ObjectPaint = StreetPalette.Create("Street_Objects" + k, StreetPalette.ObjectShaderName);
            z.ObjectPaint.SetFloat("_Window", 1f);
            Part("Decor", z.Root, _meshes.Lanterns(k).ToMesh("Decor" + k), z.ObjectPaint);

            int count = 0;
            for (int cz = 0; cz < _map.Depth; cz++)
                for (int cx = 0; cx < _map.Width; cx++)
                {
                    if (_map.RingOf(cx, cz) != k) continue;
                    z.Cell = new Vector2Int(cx, cz);
                    z.Pivot += new Vector3(cx + 0.5f, _map.GetCell(cx, cz).Level, cz + 0.5f);
                    count++;
                }
            z.Pivot /= Mathf.Max(count, 1);

            var lights = new List<Light>();
            foreach (var p in _map.Props)
            {
                if (p.Zone != k) continue;
                var l = new GameObject(p.Garland ? "GarlandLight" : "LampLight").AddComponent<Light>();
                l.transform.SetParent(z.Root, false);
                l.transform.localPosition = p.Garland ? StreetMeshes.GarlandPoint(p, 0.5f) + Vector3.down * 0.5f : p.A + Vector3.up * 2.9f;
                l.type = LightType.Point;
                l.color = StreetPalette.LanternLight;
                l.intensity = p.Garland ? StreetPalette.GarlandIntensity : StreetPalette.LampIntensity;
                l.range = p.Garland ? StreetPalette.GarlandRange : StreetPalette.LampRange;
                l.shadows = LightShadows.None;
                lights.Add(l);
            }
            z.Lights = lights.ToArray();
            z.Intensities = lights.ConvertAll(l => l.intensity).ToArray();
            return z;
        }

        static MeshFilter Part(string name, Transform parent, Mesh mesh, Material paint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            var f = go.AddComponent<MeshFilter>();
            f.sharedMesh = mesh;
            return f;
        }

        // ---- light, glow ----

        bool Night => _theme.Backdrop == Backdrop.City; // the street: its own light and its own slope

        void SetLight()
        {
            Light moon = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional) continue;
                if (moon == null) moon = l; else l.enabled = false;
            }
            if (moon == null)
            {
                moon = new GameObject("Moon").AddComponent<Light>();
                moon.transform.SetParent(transform, false);
                moon.type = LightType.Directional;
            }
            moon.transform.rotation = Quaternion.LookRotation(Night ? _theme.KeyDirection : Quaternion.Euler(0f, _map.CameraYawDegrees, 0f) * _theme.KeyDirection);
            moon.color = _theme.Key;
            moon.intensity = _theme.KeyIntensity;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            RenderSettings.ambientMode = AmbientMode.Flat; // the characters (toon shader) read it
            RenderSettings.ambientLight = _theme.Sky * (_theme.Ambient * 1.8f);

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.hideFlags = HideFlags.DontSave;
            var bloom = _profile.Add<Bloom>(true);
            bloom.threshold.value = 1f;
            bloom.intensity.value = _theme.Bloom;
            bloom.scatter.value = 0.6f;
            var volume = new GameObject("MapVolume").AddComponent<Volume>();
            volume.transform.SetParent(transform, false);
            volume.isGlobal = true;
            volume.sharedProfile = _profile;
        }

        void OnEnable() => RoundEventBus.Raised += OnRoundEvent;

        void OnDisable() => RoundEventBus.Raised -= OnRoundEvent;

        void OnDestroy()
        {
            if (_profile != null) Destroy(_profile);
            if (_heights != null) Destroy(_heights);
            if (_zones == null) return;
            foreach (var z in _zones) { Destroy(z.GroundPaint); Destroy(z.HousePaint); Destroy(z.ObjectPaint); }
            foreach (var p in _pieces) { Destroy(p.Whole); if (p.Live != null) Destroy(p.Live); }
            foreach (var p in _props)
            {
                if (p.House != null) Destroy(p.House.sharedMesh);
                if (p.Objects != null) Destroy(p.Objects.sharedMesh);
            }
            foreach (var m in _chunkMeshes) Destroy(m);
            Destroy(_chunkPaint);
            Destroy(_chunkObjectPaint);
        }

        // ---- sudden death ----

        void OnRoundEvent(RoundEvent e)
        {
            if (_zones == null) return;
            if (e.Kind == RoundEventKind.RoundStarted || e.Kind == RoundEventKind.RoundWon || e.Kind == RoundEventKind.RoundDrawn)
            {
                foreach (var z in _zones) z.Announced = false;
                _announced = -1;
            }
            if (e.Kind != RoundEventKind.RingAnnounced || e.Ring < 0 || e.Ring >= _zones.Length) return;
            _zones[e.Ring].Announced = true;
            _announced = e.Ring;
            // The grounds after the fall are built on worker threads during the announcement: no hitch when it goes.
            foreach (var p in _pieces) if (!_zones[p.Def.Zone].Fallen && Touches(p.Def, e.Ring)) p.Next = AfterTheFall(p.Def);
        }

        bool[] Standing(int except = -1)
        {
            var standing = new bool[_zones.Length];
            for (int i = 0; i < standing.Length; i++) standing[i] = !_zones[i].Fallen && i != except;
            return standing;
        }

        Task<MeshBuffer> AfterTheFall(GroundPiece p)
        {
            bool goes = p.Zone == _announced;
            var around = goes ? new bool[_zones.Length] : Standing(_announced); // what goes is closed on all its sides
            return Draw(p, around);
        }

        Task<MeshBuffer> Draw(GroundPiece p, bool[] standing)
        {
            var solid = (bool[])_solid.Clone();
            return Task.Run(() => _meshes.Ground(p, standing, solid));
        }

        // Less than two cells apart: their grounds share the smoothed joint.
        bool Touches(GroundPiece p, int zone)
        {
            if (p.Zone == zone) return true;
            for (int z = p.Z0 - 2; z <= p.Z1 + 2; z++)
                for (int x = p.X0 - 2; x <= p.X1 + 2; x++)
                    if (_map.RingOf(x, z) == zone) return true;
            return false;
        }

        void Drop(int k)
        {
            _zones[k].Fallen = true;
            _zones[k].Announced = false;
            _zones[k].SlideTime = 0f;
            if (_announced == k) _announced = -1;
            foreach (var p in _pieces)
            {
                if (p.Next == null) continue;
                if (p.Def.Zone == k || !_zones[p.Def.Zone].Fallen) Show(p, p.Next.Result);
                p.Next = p.Redraw = null;
            }
        }

        static void Show(Piece p, MeshBuffer ground)
        {
            p.Live = ground.ToMesh("GroundLive", p.Live);
            p.View.sharedMesh = p.Live;
        }

        // Blocks of the ground broke, or came back with a new round.
        void RedrawGround()
        {
            foreach (var p in _pieces)
            {
                if (p.Redraw != null && p.Redraw.IsCompleted)
                {
                    Show(p, p.Redraw.Result);
                    p.Redraw = null;
                }
                if (!p.Dirty || p.Redraw != null) continue;
                p.Dirty = false;
                if (_zones[p.Def.Zone].Fallen) continue;
                if (p.Next != null) p.Next = AfterTheFall(p.Def);
                if (Untouched(p.Def)) p.View.sharedMesh = p.Whole;
                else p.Redraw = Draw(p.Def, Standing());
            }
        }

        bool Untouched(GroundPiece p)
        {
            for (int z = Mathf.Max(p.Z0 - 2, 0); z <= p.Z1 + 2 && z < _map.Depth; z++)
                for (int x = Mathf.Max(p.X0 - 2, 0); x <= p.X1 + 2 && x < _map.Width; x++)
                {
                    int i = z * _map.Width + x, zone = _map.RingOf(x, z);
                    if (_solid[i] != _start[i] || (zone >= 0 && _zones[zone].Fallen)) return false;
                }
            return true;
        }

        void Touch(int x, int z)
        {
            foreach (var p in _pieces)
                if (x >= p.Def.X0 - 2 && x <= p.Def.X1 + 2 && z >= p.Def.Z0 - 2 && z <= p.Def.Z1 + 2) p.Dirty = true;
        }

        void Restore(Zone z)
        {
            z.Fallen = z.Announced = false;
            z.Alarm = 0f;
            z.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            z.Root.gameObject.SetActive(true);
            for (int i = 0; i < z.Lights.Length; i++) z.Lights[i].intensity = z.Intensities[i];
        }

        // ---- every frame ----

        void LateUpdate()
        {
            if (_terrain == null) return;
            if (_version != _terrain.Version) Sync();
            RedrawGround();
            float dt = Time.deltaTime;
            for (int i = 0; i < _zones.Length; i++) Animate(_zones[i], i, dt);
            MoveChunks(dt);
            OpenWindows(Time.unscaledDeltaTime);
            PlayerLook.Tick();
        }

        void Animate(Zone z, int index, float dt)
        {
            if (!z.Fallen && !z.Announced && z.Alarm <= 0f) return;
            z.Alarm = Mathf.MoveTowards(z.Alarm, z.Announced ? 1f : 0f, dt * 4f);
            z.GroundPaint.SetFloat("_Alarm", z.Alarm);
            z.HousePaint.SetFloat("_Alarm", z.Alarm);
            z.ObjectPaint.SetFloat("_Alarm", z.Alarm);
            if (!z.Fallen)
            {
                float t = Time.time * 31f + index * 7f;
                z.Root.localPosition = new Vector3(Mathf.Sin(t) * 0.035f, Mathf.Sin(t * 1.31f) * 0.03f, Mathf.Cos(t * 0.83f) * 0.035f) * z.Alarm;
                return;
            }
            if (!z.Root.gameObject.activeSelf) return;
            z.SlideTime += dt;
            float s = z.SlideTime, u = s / SlideSeconds;
            var turn = Quaternion.Euler(-16f * u * u, 0f, (index % 2 == 0 ? 4f : -4f) * u * u);
            var slide = new Vector3(0f, -2.5f, -2.9f) * (s * s); // downhill, then into the night
            if (!Night)
            {
                var away = z.Pivot - new Vector3(_map.Width * 0.5f, z.Pivot.y, _map.Depth * 0.5f);
                away = away.sqrMagnitude > 4f ? away.normalized : Vector3.back;
                turn = Quaternion.AngleAxis(14f * u * u, Vector3.Cross(Vector3.up, away));
                slide = (away * 1.3f + Vector3.down * 3f) * (s * s);
            }
            z.Root.SetLocalPositionAndRotation(z.Pivot + slide - turn * z.Pivot, turn);
            for (int i = 0; i < z.Lights.Length; i++) z.Lights[i].intensity = z.Intensities[i] * Mathf.Clamp01(1f - u * 1.4f);
            if (u >= 1f) z.Root.gameObject.SetActive(false);
        }

        // The terrain moved: zones first (a falling zone keeps its houses), then broken walls and roofs, then the height map.
        void Sync()
        {
            _version = _terrain.Version;
            bool back = false;
            for (int i = 0; i < _zones.Length; i++)
            {
                bool gone = _terrain.IsCollapsed(_zones[i].Cell.x, _zones[i].Cell.y);
                if (gone && !_zones[i].Fallen) Drop(i);
                else if (!gone && _zones[i].Fallen) back = true;
            }
            if (back)
            {
                foreach (var z in _zones) Restore(z);
                foreach (var p in _pieces) { p.Next = p.Redraw = null; p.Dirty = true; }
            }

            foreach (var p in _props)
            {
                if (_zones[p.Def.Zone].Fallen) continue;
                int s = Signature(p.Def);
                if (s == p.Signature) continue;
                p.Signature = s;
                if (p.House != null) p.House.sharedMesh = _meshes.House(p.Def, _terrain).ToMesh(p.Def.Look, p.House.sharedMesh);
                p.Objects.sharedMesh = _meshes.Objects(p.Def, _terrain).ToMesh(p.Def.Look + "Objects", p.Objects.sharedMesh);
            }

            int w = _map.Width;
            for (int i = 0; i < _heightData.Length; i++)
            {
                int x = i % w, z = i / w;
                _heightData[i] = _terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float y) ? y : -99f;
                bool solid = Solid(i), roofed = _terrain.HasRoof(x, z), fell = _terrain.IsCollapsed(x, z);
                var cell = _map.GetCell(x, z);
                if (_solid[i] && !solid && !fell)
                {
                    var at = new Vector3(x + 0.5f, cell.Level + cell.Height * 0.5f, z + 0.5f);
                    if (_meshes.IsGroundBlock(i)) Break(at, (int)_meshes.GroundPaint(i), 6);
                    else if (cell.Look == "crate" || cell.Look == "jar") { Break(at, Slat, 5); Break(at, Iron, 3); }
                    else Break(at, (int)Paint.Plaster, 6);
                }
                if (_solid[i] != solid && _meshes.IsGroundBlock(i)) Touch(x, z);
                if (_roofed[i] && !roofed && !fell) Break(new Vector3(x + 0.5f, cell.Level + 3f, z + 0.5f), (int)Paint.RoofBlue, 2);
                _solid[i] = solid;
                _roofed[i] = roofed;
            }
            _heights.SetPixelData(_heightData, 0);
            _heights.Apply(false, false);
        }

        bool Solid(int i)
        {
            int x = i % _map.Width, z = i / _map.Width;
            return _terrain.KindAt(x, z) == TerrainCellKind.Block && _terrain.TemporaryAt(x, z) == TemporaryKind.None;
        }

        int Signature(StreetProp p)
        {
            int h = 17;
            foreach (int i in p.Cells)
                h = unchecked(h * 31 + (Solid(i) ? 1 : 0) + (_terrain.HasRoof(i % _map.Width, i / _map.Width) ? 2 : 0));
            return h;
        }

        // ---- windows in front of hidden players ----

        void OpenWindows(float dt)
        {
            if (_cam == null)
            {
                _cam = Camera.main;
                if (_cam == null) return;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = _theme.Void;
                _cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
            var players = GameplayWorldHost.Instance.World.Players;
            for (int i = 0; i < _heads.Length; i++)
            {
                bool hidden = false;
                if (i < players.Count && players[i] != null && !players[i].IsRemoved && players[i].State == PlayerLifeState.Alive)
                {
                    var torso = players[i].Position + Vector3.up * TorsoHeight;
                    hidden = Hidden(torso, _cam.transform.position);
                    _heads[i] = new Vector4(torso.x, torso.y, torso.z, _heads[i].w);
                }
                _heads[i].w = Mathf.MoveTowards(_heads[i].w, hidden ? 1f : 0f, dt * 6f);
            }
            Shader.SetGlobalVectorArray("_StreetHeads", _heads);
        }

        /// <summary>A wall, a roof, a round thing, a terrace or a bone between the point and the eye (marched through the terrain, 8 m up at most).</summary>
        public bool Hidden(Vector3 point, Vector3 eye)
        {
            var d = (eye - point).normalized;
            for (float t = 0.5f; t * d.y < 8f && t < 14f; t += 0.2f)
            {
                var p = point + d * t;
                if (_terrain.IsBlockedAt(p.x, p.z, p.y - 0.05f, p.y + 0.05f, out _)) return true;
                if (_theme.OpenGround && _terrain.TryGetGroundHeight(p.x, p.z, out float ground) && ground > p.y + 0.05f) return true;
            }
            foreach (var c in _covers)
            {
                var to = (Vector3)c - point;
                float along = Vector3.Dot(to, d);
                if (along > 0.3f && (to - d * along).sqrMagnitude < c.w * c.w) return true;
            }
            return false;
        }

        // ---- broken walls ----

        void BuildChunks()
        {
            _chunkMeshes = new Mesh[18];
            for (int i = 0; i < Slat; i++)
            {
                var b = new MeshBuffer();
                b.Box(new Vector3(-0.16f, -0.12f, -0.14f), new Vector3(0.16f, 0.12f, 0.14f), (Paint)i);
                _chunkMeshes[i] = b.ToMesh("Chunk" + i);
            }
            _chunkMeshes[Slat] = StreetObjects.Splinter(_theme.Skin, false).ToMesh("ChunkSlat");
            _chunkMeshes[Iron] = StreetObjects.Splinter(_theme.Skin, true).ToMesh("ChunkIron");
            _chunkPaint = StreetPalette.Create("Street_Chunks");
            _chunkObjectPaint = StreetPalette.Create("Street_ObjectChunks", StreetPalette.ObjectShaderName);
            _chunks = new Chunk[64];
            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i].T = Part("Chunk", transform, _chunkMeshes[0], _chunkPaint).transform;
                _chunks[i].T.gameObject.SetActive(false);
            }
        }

        void Break(Vector3 at, int kind, int count)
        {
            float R(float a, float b) => a + (b - a) * (float)_random.NextDouble();
            for (int i = 0; i < count; i++)
            {
                ref var c = ref _chunks[_nextChunk];
                _nextChunk = (_nextChunk + 1) % _chunks.Length;
                c.T.GetComponent<MeshFilter>().sharedMesh = _chunkMeshes[kind];
                c.T.GetComponent<MeshRenderer>().sharedMaterial = kind >= Slat ? _chunkObjectPaint : _chunkPaint;
                c.T.position = at + new Vector3(R(-0.4f, 0.4f), R(-0.4f, 0.4f), R(-0.4f, 0.4f));
                c.T.localScale = Vector3.one * R(0.7f, 1.6f);
                c.Velocity = new Vector3(R(-3f, 3f), R(2f, 6f), R(-3f, 3f));
                c.Spin = new Vector3(R(-500f, 500f), R(-500f, 500f), R(-500f, 500f));
                c.Life = R(0.9f, 1.4f);
                c.T.gameObject.SetActive(true);
            }
        }

        void MoveChunks(float dt)
        {
            for (int i = 0; i < _chunks.Length; i++)
            {
                ref var c = ref _chunks[i];
                if (c.Life <= 0f) continue;
                c.Life -= dt;
                if (c.Life <= 0f) { c.T.gameObject.SetActive(false); continue; }
                c.Velocity.y -= 20f * dt;
                var p = c.T.position + c.Velocity * dt;
                if (c.Velocity.y < 0f && _terrain.TryGetGroundHeight(p.x, p.z, out float ground) && p.y < ground + 0.1f && p.y > ground - 0.6f)
                {
                    p.y = ground + 0.1f;
                    c.Velocity = new Vector3(c.Velocity.x * 0.5f, -c.Velocity.y * 0.3f, c.Velocity.z * 0.5f);
                    c.Spin *= 0.5f;
                }
                c.T.position = p;
                c.T.Rotate(c.Spin * dt, Space.Self);
                if (c.Life < 0.25f) c.T.localScale *= Mathf.Clamp01(1f - dt * 8f);
            }
        }
    }
}
