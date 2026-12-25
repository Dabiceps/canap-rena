using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Déménagement: a square of the street comes up whole, paving on top, earth and roots of stone hanging under it, with whoever stands on it. A real pit stays behind.</summary>
    public sealed partial class MagicView
    {
        const float ChunkThick = 0.62f;
        const int MaxPits = 48;
        struct Pit { public int X, Z; public float Y; public Vector4 Walls; }
        readonly Pit[] _pits = new Pit[MaxPits], _floats = new Pit[MaxPits];
        readonly Vector4[] _landed = new Vector4[8]; // where pieces came down lately (x, z, half), and until when they may float
        int _pitCount, _floatCount, _pitVersion = int.MinValue, _landedAt;
        ITerrain _pitTerrain;
        ArenaBlock[] _slabs; Renderer[] _slabSkins;

        /// <param name="phase">0 the crack, 1 carried, 2 thrown.</param>
        void DrawChunk(int id, Vector3 centre, Vector3 way, float half, float height, float ground, int phase, float progress, int owner, int marks)
        {
            var d = Planar(way); var t = Follow(Thing.Chunk, id, centre, d, out bool fresh); if (t == null) return;
            float k = half;
            if (fresh) { t.Owner = owner; t.Build.Marks = marks; t.Corners = -1; Kick(Vector3.zero, 0.3f); }
            t.Radius = half; t.Extra = ground; t.Lean = height;
            var low = new Vector3(centre.x, ground, centre.z);
            if (phase != t.Corners)
            {
                t.Corners = phase;
                if (phase == 1)
                {   // it tears off
                    for (int i = 0; i < 8; i++) { var o = Rim(i, 8, half); Rubble(false, Up(low + o, 0.1f), o.normalized * 0.4f, 2, 4.2f, 0.20f, ground); }
                    Roll(low, half, 16, 4.4f, 0.85f * Mathf.Sqrt(k), Billow(), 0.7f); Crack(low, half * 1.7f, 2.2f); Grit(Up(low, 0.2f), Vector3.up * 2f, 14, 4f, ground); Kick(Vector3.up, 0.6f * Mathf.Min(1f, k));
                }
                else if (phase == 2) { Streaks(Up(centre, -0.2f), -d * 0.8f, 9, 1.8f, 0.15f, Dust(0.9f, 1.8f), 0.3f); Blow(Up(centre, -0.4f), -d * 3f, 7, 0.75f, Billow(), 0.6f); Kick(d, 0.45f); }
            }
            if (phase == 0)
            {   // the four sides give way, one stroke running round; the dust jumps out of them
                float run = Smooth(0f, 0.9f, progress); _strokes.Open();
                for (int i = 0; i <= 32; i++) { var o = Rim(i, 32, half + 0.05f * Mathf.Sin(i * 2.7f + id)); _strokes.To(Up(low + o, Floor + 0.015f), 0.13f + 0.09f * Mathf.Abs(Mathf.Sin(i * 1.9f + id))); }
                for (int s = 0; s < 2; s++) _strokes.Lay(_strokes.Length * 0.5f * s, _strokes.Length * 0.5f * (s + run), 1f + 0.5f * progress, Powder + 1f, 0.05f, 0.4f);
                for (t.Carry += _dt * 110f; t.Carry >= 1f; t.Carry--)
                {
                    var o = Rim((int)(_motes.Rand() * 63.9f), 64, half); _motes.Emit(Mote.Grit, Up(low + o, 0.05f), Vector3.up * _motes.Rand(1.2f, 4f) + o * 0.6f, _motes.Rand(0.09f, 0.20f), 0.5f, Dust(1f, 0.8f), 0f, 13f, 0f, ground + 0.05f);
                    if (_motes.Rand() < 0.3f) _motes.Emit(Mote.Billow, Up(low + o, 0.08f), o * 0.8f + Vector3.up * 0.8f, 0.42f, 0.45f, Billow(0.6f), 0f, 0f, 3f, -1000f, 1.7f);
                }
                _pool.Draw(Look.Shade, Up(low, Floor), Along(d), new Vector3(half * 2f, 1f, half * 2f), 0, new Vector4(0.55f, 0.50f, 0.58f, 0.7f * progress), new Vector4(5f, progress, id % 41));
                return;
            }
            // its shadow tells where it is and how high
            float high = Mathf.Max(0f, centre.y - ground), soft = Mathf.Clamp(0.25f + 0.28f * high, 0.25f, 0.9f);
            _pool.Draw(Look.Shade, Up(low, Floor), Quaternion.identity, Flat(half * (2.5f + 0.25f * high)), 0, new Vector4(0.24f, 0.20f, 0.32f, 0.85f), new Vector4(0f, 0f, 0f, soft));
            float sway = phase == 1 ? 1.6f * Mathf.Sin(_time * 5.3f + id) : 0f; var lean = Quaternion.AngleAxis(phase == 2 ? -9f * Mathf.Sin(progress * 3.14f) : sway, Side(d));
            Lump(centre, lean, half, id, 1f);
            if (_motes.Rand() < _dt * 26f)
            {   // it goes on losing earth
                var o = Rim((int)(_motes.Rand() * 63.9f), 64, half * _motes.Rand(0.4f, 0.95f)); var from = Up(centre + o, -ChunkThick * k);
                if (_motes.Rand() < 0.3f) Throw(Look.Pebble, from, new Vector3(0f, -0.5f, 0f), _motes.Rand(0.08f, 0.16f), ground, 0.9f); else _motes.Emit(Mote.Grit, from, Vector3.down * 0.5f, _motes.Rand(0.08f, 0.15f), 0.7f, Dust(1f, 0.55f), 0f, 11f, 0f, ground + 0.05f);
            }
            if (phase == 2 && _motes.Rand() < _dt * 40f) _motes.Emit(Mote.Billow, Up(centre, -0.5f) + _motes.Around(0f) * half, -d * 1.5f, 0.6f, 0.45f, Billow(0.6f), 0f, 0f, 2f, -1000f, 1.7f);
            DrawMarks(t.Build.Marks, AugTag.STONE, id, owner, Up(centre, -0.75f * k), 0.35f, d, half * 1.15f, t.Age);
        }

        // Four slabs of paving that hold together, never quite level, and the clods that hang under them. The top of the lump is at its centre: that is where people stand.
        void Lump(Vector3 centre, Quaternion lean, float half, int seed, float whole)
        {
            float thick = ChunkThick * Mathf.Min(1f, half + 0.15f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.5f : 0.5f, z = i < 2 ? -0.5f : 0.5f, h = thick * (0.92f + 0.22f * Chance(seed + i * 3.1f));
                Block(centre + lean * new Vector3(x * half, -h, z * half), lean * Quaternion.Euler(0f, 90f * ((seed + i) & 3), 0f), new Vector3(half * 1.01f, h + 0.02f * i * half, half * 1.01f), seed * 4 + i, 1f - whole, 1f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * 2.4f + seed, r = i == 0 ? 0f : 0.52f * half, s = half * (i == 0 ? 0.95f : 0.42f + 0.22f * Chance(seed + i * 5.3f)), h = thick * (i == 0 ? 0.95f : 0.65f);
                Block(centre + lean * new Vector3(Mathf.Cos(a) * r, -thick * 0.82f - h * 0.55f, Mathf.Sin(a) * r), lean * Quaternion.Euler(9f * Mathf.Sin(a), a * 57f + 45f, 9f * Mathf.Cos(a)), new Vector3(s, h, s * 0.9f), seed * 4 + 7 + i, 1f - whole, 1f);
            }
        }

        // A point of the square outline: i of n, from a corner.
        static Vector3 Rim(int i, int n, float half)
        {
            float u = 4f * (i % n) / n, f = (u - Mathf.Floor(u)) * 2f - 1f;
            return (u < 1f ? new Vector3(f, 0f, -1f) : u < 2f ? new Vector3(1f, 0f, f) : u < 3f ? new Vector3(-f, 0f, 1f) : new Vector3(-1f, 0f, -f)) * half;
        }

        void ChunkGone(Track t)
        {
            var p = new Vector3(t.P.x, t.Extra, t.P.z); _landed[_landedAt = (_landedAt + 1) % _landed.Length] = new Vector4(p.x, p.z, t.Radius, _time + 6f);
            if (t.Corners <= 0) return;
            if (t.Touched) return;
            ChunkLands(p, t.D, t.Radius, t.Id);
        }

        /// <summary>The street comes down on the street. The strongest moment of all the stone.</summary>
        void ChunkLands(Vector3 at, Vector3 way, float half, int seed)
        {
            var d = Planar(way); float k = Mathf.Min(1.2f, half);
            bool ground = _world == null || _world.Terrain == null || _world.Terrain.TryGetGroundHeight(at.x, at.z, out _) && _world.Terrain.TemporaryAt(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z)) != TemporaryKind.Slab;
            if (!ground) { Roll(at, half, 10, 3f, 0.8f, Billow(), 0.6f); Rubble(false, at, Vector3.zero, 8, 2.4f, 0.17f, -1000f); Kick(d, 0.35f); return; } // over the void: it stops there and floats
            ref var e = ref Add(Fx.ChunkBreak, at, d, 1.15f, half); e.Subject = seed;
            Crack(at, 1.95f * half, 2.4f); Crack(at + d * (0.5f * half), 1.2f * half, 2.0f);
            Rubble(false, Up(at, 0.3f), d * 0.5f, 18, 5.4f, 0.27f * k, at.y); Grit(Up(at, 0.3f), d * 0.8f, 24, 4.8f, at.y); Streaks(Up(at, 0.2f), d * 0.3f, 14, 2.4f * half, 0.18f, Dust(0.95f, 1.8f), 0.14f);
            for (int i = 0; i < 22; i++) { var o = Rim(i, 22, half); _motes.Emit(Mote.Billow, Up(at + o, 0.14f), o.normalized * _motes.Rand(3.8f, 6.8f) + Vector3.up * _motes.Rand(0.3f, 0.9f), _motes.Rand(0.8f, 1.35f) * k, _motes.Rand(0.6f, 0.95f), Billow(), 0f, 0f, 4f, -1000f, 1.8f); }
            Kick(d, Mathf.Min(1f, half));
        }

        // The four slabs come apart, tip outward and drive into the street: the rings of the players show again at once.
        void PlayChunkBreak(ref Effect e)
        {
            float fall = 1f - Mathf.Exp(-e.T / 0.07f), sunk = Smooth(0.12f, 0.45f, e.T), gone = Smooth(0.55f, 1f, e.T / e.Life);
            _pool.Draw(Look.Shade, Up(e.P, Floor), Along(e.D), Flat(e.Size * 3.4f), 0, new Vector4(0.30f, 0.26f, 0.34f, 0.9f * (1f - gone)), new Vector4(2f, 0.5f + 0.7f * fall, e.Seed % 41, 0.3f));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1f : 1f, z = i < 2 ? -1f : 1f; var o = new Vector3(x, 0f, z).normalized; var tip = Quaternion.AngleAxis((16f + 12f * Chance(e.Subject + i * 2.7f)) * fall, Side(o));
                Block(e.P + new Vector3(x, 0f, z) * (e.Size * (0.5f + 0.20f * fall)) + Vector3.up * (-0.28f * e.Size - 0.42f * e.Size * sunk), tip * Quaternion.Euler(0f, 90f * ((e.Subject + i) & 3), 0f), new Vector3(e.Size * 0.96f, 0.52f * e.Size, e.Size * 0.96f), e.Subject * 4 + i, gone, 1f);
            }
        }

        // ---- what stays: pits, and pieces floating over the void ----

        void DrawPits()
        {
            var terrain = _world.Terrain; if (terrain == null) { _pitCount = _floatCount = 0; return; }
            if (terrain != _pitTerrain || terrain.Version != _pitVersion) ReadPits(terrain);
            for (int i = 0; i < _pitCount; i++)
            {
                ref var p = ref _pits[i]; var at = new Vector3(p.X + 0.5f, p.Y + 0.012f, p.Z + 0.5f);
                _pool.Draw(Look.Ground, at, Quaternion.identity, Vector3.one, -6, new Vector4(11f, _time, 1f, 1f), new Vector4(ChunkThick + 0.25f, 0f, (p.X * 7 + p.Z * 13) % 23), p.Walls);
                if (_pitCount > 24) continue;
                for (int s = 0; s < 4; s++)
                {   // stones of the broken edge
                    if (p.Walls[s] <= 0f) continue;
                    var o = s == 0 ? Vector3.right : s == 1 ? Vector3.left : s == 2 ? Vector3.forward : Vector3.back; var a = Side(o); int n = p.X * 5 + p.Z * 11 + s * 3;
                    for (int j = 0; j < 2; j++) { float u = (j - 0.5f) * 0.5f + 0.16f * (Chance(n + j * 1.7f) - 0.5f), big = 0.15f + 0.12f * Chance(n + j * 2.9f); Block(Up(at, -0.06f) + o * (0.51f + 0.05f * Chance(n + j)) + a * u, Quaternion.Euler(12f * Chance(n) - 6f, n * 40f + j * 70f, 8f), new Vector3(big * 1.4f, big * 0.8f, big), n + j, 0f, 0.5f); }
                }
            }
            for (int i = 0; i < _floatCount; i++)
            {
                ref var p = ref _floats[i]; if (!Mine(p.X + 0.5f, p.Z + 0.5f)) continue;
                float bob = 0.035f * Mathf.Sin(_time * 2.1f + (p.X + p.Z) * 0.4f); int seed = p.X * 7 + p.Z * 13; var top = new Vector3(p.X + 0.5f, p.Y + bob, p.Z + 0.5f); float h = ChunkThick * (0.95f + 0.2f * Chance(seed));
                Block(Up(top, -h), Quaternion.Euler(0f, 90f * (seed & 3), 0f), new Vector3(1.01f, h, 1.01f), seed, 0f, 1f);
                Block(Up(top, -h - 0.42f), Quaternion.Euler(6f, seed * 31f, -7f), new Vector3(0.62f, 0.55f, 0.58f), seed + 3, 0f, 1f);
                if (_motes.Rand() < _dt * 6f) _motes.Emit(Mote.Grit, Up(top, -h - 0.3f) + _motes.Around(0f) * 0.4f, Vector3.down * 0.4f, _motes.Rand(0.08f, 0.15f), 0.8f, Dust(1f, 0.6f), 0f, 9f);
            }
            if (_slabs != null) for (int i = 0; i < _slabs.Length; i++) if (_slabs[i] != null) _slabSkins[i].forceRenderingOff = _slabs[i].gameObject.activeSelf && Mine(_slabs[i].X + 0.5f, _slabs[i].Z + 0.5f); // the pooled slab of ice gives its place
        }

        bool Mine(float x, float z)
        {
            for (int i = 0; i < _landed.Length; i++) if (_landed[i].w > _time && Mathf.Abs(_landed[i].x - x) < _landed[i].z + 0.6f && Mathf.Abs(_landed[i].y - z) < _landed[i].z + 0.6f) return true;
            return false;
        }

        void ReadPits(ITerrain terrain)
        {
            _pitTerrain = terrain; _pitVersion = terrain.Version; _pitCount = _floatCount = 0;
            if (_slabs == null || _slabs.Length > 0 && _slabs[0] == null)
            {
                var all = Object.FindObjectsByType<ArenaBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None); int n = 0;
                foreach (var b in all) if (b.Temporary && b.Kind == CellKind.Floor) n++;
                _slabs = new ArenaBlock[n]; _slabSkins = new Renderer[n]; n = 0;
                foreach (var b in all) if (b.Temporary && b.Kind == CellKind.Floor) { _slabs[n] = b; _slabSkins[n++] = b.GetComponent<Renderer>(); }
            }
            for (int z = 0; z < terrain.Depth; z++)
                for (int x = 0; x < terrain.Width; x++)
                {
                    var kind = terrain.TemporaryAt(x, z);
                    if (kind == TemporaryKind.Hole && _pitCount < MaxPits)
                    {   // the height is the one of a neighbour that still stands
                        var p = new Pit { X = x, Z = z, Walls = new Vector4(Edge(terrain, x + 1, z), Edge(terrain, x - 1, z), Edge(terrain, x, z + 1), Edge(terrain, x, z - 1)) };
                        for (int r = 1; r < 4; r++) if (terrain.TryGetGroundHeight(x + 0.5f + r, z + 0.5f, out float y) || terrain.TryGetGroundHeight(x + 0.5f - r, z + 0.5f, out y) || terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f + r, out y) || terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f - r, out y)) { p.Y = Mathf.Floor(y + 0.01f); break; }
                        _pits[_pitCount++] = p;
                    }
                    else if (kind == TemporaryKind.Slab && _floatCount < MaxPits) { terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out float y); _floats[_floatCount++] = new Pit { X = x, Z = z, Y = y }; }
                }
        }

        static float Edge(ITerrain terrain, int x, int z) => terrain.TemporaryAt(x, z) != TemporaryKind.Hole && terrain.TryGetGroundHeight(x + 0.5f, z + 0.5f, out _) ? 1f : 0f;
    }
}
