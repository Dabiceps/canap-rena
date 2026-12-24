using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// What makes a blow felt, shared by the families: pieces that fly, land and bounce; billows; cracks in the ground; a front of light that runs over the street; a crown of water or ink.
    /// The force of an effect comes from here (rhythm and matter), not from more glow.
    /// </summary>
    public sealed partial class MagicView
    {
        // ---- the camera ----

        /// <summary>Way and force (0-1) of a blow. The one who owns the camera decides what to do with it (<see cref="FeelController.OnSpell"/>).</summary>
        public System.Action<Vector3, float> Shook;
        float _shookAt = -1f, _shook;

        // Four players: a second blow close behind the first does not shake again, unless it is stronger.
        void Kick(Vector3 way, float force)
        {
            if (_time - _shookAt < 0.22f && force <= _shook) return;
            _shookAt = _time; _shook = force;
            Shook?.Invoke(way, force);
        }

        // ---- pieces: they have a weight ----

        const int MaxChunks = 96;
        struct Chunk { public Look Look; public Vector3 P, V, Axis, Shape; public Quaternion Q; public float Spin, T, Life, Floor; public int Seed; public bool Rest; }
        readonly Chunk[] _chunks = new Chunk[MaxChunks];
        int _flying;
        float _crowd; // 0 = one or two spells on the screen, 1 = four players casting together

        /// <summary>Fewer small things when the screen is already full: four players must still read it, and the image keeps its budget. One spell alone keeps all of them.</summary>
        int Few(int n) => Mathf.Max(1, Mathf.RoundToInt(n * (1f - 0.55f * _crowd)));

        void Throw(Look look, Vector3 p, Vector3 v, float size, float floor, float life)
        {
            int at = _flying;
            if (_flying < MaxChunks) _flying++;
            else { at = 0; for (int i = 1; i < MaxChunks; i++) if (_chunks[i].Life - _chunks[i].T < _chunks[at].Life - _chunks[at].T) at = i; }
            var axis = new Vector3(_motes.Rand(-1f, 1f), _motes.Rand(-0.4f, 0.4f), _motes.Rand(-1f, 1f));
            bool point = look >= Look.TuskA && look <= Look.TuskC;
            _chunks[at] = new Chunk
            {
                Look = look, P = p, V = v, Axis = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector3.right, Spin = _motes.Rand(300f, 820f), Q = Quaternion.Euler(_motes.Rand(0f, 360f), _motes.Rand(0f, 360f), 0f),
                Shape = point ? new Vector3(size * 0.55f, size * _motes.Rand(1.1f, 1.7f), size * 0.55f) : new Vector3(size * _motes.Rand(0.8f, 1.2f), size * _motes.Rand(0.55f, 0.95f), size), Life = life * _motes.Rand(0.8f, 1.2f), Floor = floor, Seed = at,
            };
        }

        /// <summary>A handful thrown around, more on the side of <paramref name="way"/>.</summary>
        void Rubble(bool ice, Vector3 p, Vector3 way, int n, float force, float size, float floor)
        {
            n = Few(n);
            for (int i = 0; i < n; i++)
            {
                float a = 6.2832f * (i + _motes.Rand()) / n, big = _motes.Rand(); big = 0.55f + 0.95f * big * big; // a few large ones, many small ones
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _motes.Rand(0.35f, 1f) + way * _motes.Rand(0.5f, 1.2f);
                Throw(ice ? i % 3 == 0 ? Look.TuskB : Look.Flint : Look.Pebble, p + out_ * 0.12f, out_ * (force * 0.62f / Mathf.Sqrt(big)) + Vector3.up * (force * _motes.Rand(0.55f, 1.15f) / Mathf.Sqrt(big)), size * big, floor, _motes.Rand(0.9f, 1.4f));
            }
        }

        void DrawChunks()
        {
            float dt = Mathf.Min(_dt, 0.05f);
            for (int i = 0; i < _flying; i++)
            {
                ref var c = ref _chunks[i];
                c.T += dt;
                float half = 0.30f * c.Shape.y, k = c.T / c.Life;
                if (k >= 1f || c.P.y < c.Floor - 6f) { _chunks[i--] = _chunks[--_flying]; continue; }
                if (!c.Rest)
                {
                    c.V.y -= 17f * dt; c.P += c.V * dt; c.Q = Quaternion.AngleAxis(c.Spin * dt, c.Axis) * c.Q;
                    if (c.V.y < 0f && c.P.y < c.Floor + half && c.P.y > c.Floor - 0.5f && Holds(ref c))
                    {
                        c.P.y = c.Floor + half;
                        if (c.V.y < -3f && c.Shape.x > 0.13f) _motes.Emit(Mote.Billow, Up(c.P, 0.02f), c.V * 0.12f + Vector3.up * 0.3f, 0.20f + c.Shape.x, 0.34f, Dust(0.55f, 1.25f), 0f, 0f, 2f, -1000f, 1.6f);
                        if (c.V.y > -1.1f) c.Rest = true;
                        c.V = new Vector3(c.V.x * 0.52f, c.V.y * -0.36f, c.V.z * 0.52f); c.Spin *= 0.45f;
                    }
                }
                float gone = Smooth(0.78f, 1f, k); // it sinks and shrinks where it lies
                _pool.Draw(c.Look, Up(c.P, -half * gone), c.Q, c.Shape * (1f - 0.85f * gone), 0, c.Look == Look.Pebble ? new Vector4(c.Seed % 23, 1f, 0f, 0f) : new Vector4(c.Seed % 17, 0f, 0f, 0f));
            }
        }

        // Is there ground where it comes down? Else it goes on falling.
        bool Holds(ref Chunk c)
        {
            if (_world == null || _world.Terrain == null) return true;
            if (!_world.Terrain.TryGetGroundHeight(c.P.x, c.P.z, out float y) || y < c.Floor - 0.4f) { c.Floor = -1000f; return false; }
            return true;
        }

        // ---- billows ----

        /// <summary>A ring of dust that rolls out low over the ground.</summary>
        void Roll(Vector3 p, float radius, int n, float speed, float size, Color color, float life = 0.62f)
        {
            n = Few(n);
            float turn = _motes.Rand(0f, 6.28f);
            for (int i = 0; i < n; i++)
            {
                float a = turn + 6.2832f * (i + _motes.Rand(-0.3f, 0.3f)) / n; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _motes.Emit(Mote.Billow, Up(p, 0.10f) + o * (radius * _motes.Rand(0.75f, 1f)), o * (speed * _motes.Rand(0.7f, 1.15f)) + Vector3.up * _motes.Rand(0.15f, 0.7f), size * _motes.Rand(0.7f, 1.25f), life * _motes.Rand(0.75f, 1.2f), color, 0f, 0f, 4.2f, -1000f, 1.7f);
            }
        }

        /// <summary>A few billows pushed one way.</summary>
        void Blow(Vector3 p, Vector3 way, int n, float size, Color color, float life = 0.55f)
        {
            n = Few(n);
            for (int i = 0; i < n; i++) _motes.Emit(Mote.Billow, p + _motes.Around(0.3f) * 0.18f, way * _motes.Rand(0.35f, 1.1f) + _motes.Around(0.7f) * 0.7f, size * _motes.Rand(0.65f, 1.25f), life * _motes.Rand(0.75f, 1.2f), color, 0f, 0f, 3.6f, -1000f, 1.8f);
        }

        /// <summary>Speed lines: three images, straight out of the blow.</summary>
        void Streaks(Vector3 p, Vector3 way, int n, float reach, float wide, Color color, float up = 0.25f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = 6.2832f * (i + _motes.Rand(-0.35f, 0.35f)) / n; var o = (new Vector3(Mathf.Cos(a), _motes.Rand(0f, up), Mathf.Sin(a)) + way).normalized; float far = reach * _motes.Rand(0.6f, 1.1f);
                _motes.Emit(Mote.Spark, p + o * (far * 0.35f), o * (far * 7f), wide * _motes.Rand(0.7f, 1.2f), 0.13f, color, 9f, 0f, 6f);
            }
        }

        Color Billow(float alpha = 0.80f) => new Color(_dust.x * 1.10f + 0.24f, _dust.y * 1.02f + 0.23f, _dust.z * 1.04f + 0.23f, alpha); // paler than the street it comes from: it reads on it
        static readonly Color Rimy = new Color(0.60f, 0.80f, 0.90f, 0.78f), Soot = new Color(0.085f, 0.060f, 0.080f, 0.78f);

        // ---- light that runs over the ground ----

        void Sweep(Vector3 p, Vector3 d, Vector4 color, float reach, float life, float length = 0f) { ref var e = ref Add(Fx.Sweep, p, d, life, reach); e.Data = color; e.Extra = length; }

        void PlaySweep(ref Effect e)
        {
            float k = (e.T + 0.012f) / e.Life, at = e.Size * (1f - Mathf.Pow(1f - Mathf.Clamp01(k), 2.2f)), quiet = FeelOptions.ReducedFlashes ? 0.35f : 1f; var way = e.D.sqrMagnitude > 0.01f ? Along(e.D) : Quaternion.identity;
            float most = Mathf.Max(0.01f, Mathf.Max(e.Data.x, Mathf.Max(e.Data.y, e.Data.z))); // the walls around take it too
            _pool.Lamp(Up(e.P, 1.1f), new Color(e.Data.x / most, e.Data.y / most, e.Data.z / most), 5f * most * (1f - k) * quiet, e.Size + 1.5f);
            if (e.Data.x > e.Data.z * 2f) _pool.Draw(Look.Shade, Up(e.P, Floor), way, new Vector3(e.Size * 1.8f, 1f, e.Size * 1.8f + e.Extra), 0, new Vector4(1f, 0.84f, 0.50f, 0.75f * (1f - k)), new Vector4(0f, 0f, 0f, 1f)); // fire: less blue under it, else a lilac street turns pink
            _pool.Draw(Look.Light, Up(e.P, Floor), way, new Vector3(e.Size * 2f, 1f, e.Size * 2f + e.Extra), 0, e.Data * ((1f - k) * quiet), new Vector4(e.Size, Mathf.Max(0.05f, at), 0.35f + 0.45f * e.Size * (0.4f + 0.6f * k)));
        }

        // ---- the ground breaks ----

        /// <summary><paramref name="heat"/> = colour of the light left in the cracks for an instant; none = dark at once.</summary>
        void Crack(Vector3 p, float radius, float life, Vector4 heat = default, float hot = 0.35f) { ref var e = ref Add(Fx.Crack, p, Vector3.forward, life, radius); e.Data = heat; e.Extra = hot; }

        void PlayCrack(ref Effect e)
        {
            float open = 1f - Mathf.Exp(-(e.T + 0.02f) / 0.03f), gone = Smooth(0.55f, 1f, e.T / e.Life), seed = e.Seed % 41 * 1.7f; var turn = Quaternion.Euler(0f, e.Seed * 53f % 360f, 0f); var at = Up(e.P, Floor + 0.002f);
            _pool.Draw(Look.Shade, at, turn, Flat(e.Size * 2f), 1, new Vector4(0.20f, 0.17f, 0.25f, 0.88f * (1f - gone)), new Vector4(5f, open, seed));
            float heat = 1f - Smooth(0.60f, 1f, e.T / Mathf.Max(0.01f, e.Extra));
            if (e.Data.sqrMagnitude > 0.001f && heat > 0f) _pool.Draw(Look.Ground, Up(at, 0.002f), turn, Flat(e.Size * 2f), 2, new Vector4(9f, _time, open, heat), new Vector4(e.Size, 0f, seed), e.Data);
        }

        // ---- a crown of water or ink ----

        void Splashes(Vector3 p, float radius, float height, float life, bool ink = false) { ref var e = ref Add(Fx.Crown, p, Vector3.zero, life, radius); e.Extra = height; e.Subject = ink ? 1 : 0; }

        void PlayCrown(ref Effect e)
        {
            float t = e.T + 0.012f, k = t / e.Life, out_ = 1f - Mathf.Exp(-t / 0.08f), high = e.Extra * Mathf.Min(1f, 1.15f * (1f - Mathf.Exp(-t / 0.045f))) * (1f - 0.75f * Smooth(0.35f, 1f, k)); // up at once, held, then it falls
            _pool.Draw(Look.Crown, e.P, Quaternion.Euler(0f, e.Seed * 47f % 360f, 0f), Vector3.one, 4, new Vector4(e.Subject, _time, Mathf.Clamp01(k), 1f), new Vector4(e.Size * (0.35f + 0.40f * out_), e.Size * (0.45f + 0.62f * out_), high, e.Seed % 29));
        }

        void Blot(Vector3 p, float radius, float life) => Add(Fx.Blot, p, Vector3.zero, life, radius);

        /// <summary>What is left on the stones: a pool of ink with its drops, that dries.</summary>
        void PlayBlot(ref Effect e)
        {
            float k = e.T / e.Life, open = 1f - Mathf.Exp(-(e.T + 0.02f) / 0.05f), dry = 1f - Smooth(0.35f, 1f, k);
            for (int i = 0; i < 6; i++)
            {
                float a = 6.2832f * (i + 0.5f * Chance(e.Seed + i)) / 5f, far = i == 0 ? 0f : e.Size * (0.75f + 0.75f * Chance(e.Seed + i * 3f)), r = e.Size * (i == 0 ? 0.62f : 0.13f + 0.15f * Chance(e.Seed + i * 5f));
                var at = e.P + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (far * open);
                _pool.Draw(Look.Ground, Up(at, Floor + 0.002f), Quaternion.Euler(0f, a * 57f, 0f), Flat(r * 2.6f), 1, new Vector4(4f, 0f, open * (0.7f + 0.3f * dry), 0.95f * dry), new Vector4(r, 0f, (e.Seed + i * 7) % 29));
            }
        }

        static float Back(float x) { x = Mathf.Clamp01(x) - 1f; return 1f + 2.9f * x * x * x + 1.9f * x * x; } // goes past, comes back
    }
}
