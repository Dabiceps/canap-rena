using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// A spell that stays in play takes the element of another one of its caster: it keeps its shape and changes matter. Fire burns the air and heats the stone from inside, ice stops things and cuts them into blocks,
    /// lightning splits the stone and holds it up, and runs through water and wind. Drawing only: the rule says when, by <see cref="Take"/>.
    /// </summary>
    public sealed partial class MagicView
    {
        /// <summary>Numbers read by the shaders (Wind, Stone, Wave).</summary>
        enum Stuff { None = 0, Fire = 1, Ice = 2, Volt = 3 }

        const float TrailStep = 0.55f;

        /// <summary>
        /// This spell has taken this element. To be called once, when a shot, a strike... of the same caster touches it. The last one taken stays.
        /// </summary>
        /// <param name="spellId">Id of the TornadoState, WallState, WaveState or SliderState.</param>
        /// <param name="element">FIRE, FROST or SHOCK.</param>
        /// <param name="from">Where it was touched: the new matter spreads from there.</param>
        /// <returns>False when nothing changes: spell unknown (or not drawn yet), already of this element, element without matter.</returns>
        public bool Take(int spellId, AugTag element, Vector3 from)
        {
            var of = (element & AugTag.FIRE) != 0 ? Stuff.Fire : (element & AugTag.FROST) != 0 ? Stuff.Ice : (element & AugTag.SHOCK) != 0 ? Stuff.Volt : Stuff.None;
            var t = Find(Thing.Tornado, spellId) ?? Find(Thing.Wall, spellId) ?? Find(Thing.Wave, spellId) ?? Find(Thing.Slider, spellId);
            if (!Ready || _world == null || of == Stuff.None || t == null || t.Of == of) return false;
            t.Of = of; t.TakenAt = _time; t.From = from; t.Laid = t.P;
            Catches(of, from, t.P.y);
            return true;
        }

        /// <summary>Tests: this spell is drawn in another matter than its own.</summary>
        public bool HasTaken(int spellId) { for (int i = 0; i < MaxTracks; i++) if (_tracks[i].On && _tracks[i].Id == spellId && _tracks[i].Of != Stuff.None) return true; return false; }

        // The instant it takes: brief, at the place it was touched.
        void Catches(Stuff of, Vector3 at, float ground)
        {
            var foot = at; foot.y = ground;
            if (of == Stuff.Fire) { Add(Fx.FireHit, foot, Vector3.zero, FireLife, 0.80f); Kick(Vector3.zero, 0.25f); }
            else if (of == Stuff.Ice) { Add(Fx.Frost, foot, Vector3.zero, 1.5f, 1.1f); Roll(foot, 0.4f, 9, 3.2f, 0.60f, Rimy, 0.5f); Chips(Up(foot, 0.7f), Vector3.zero, 12, 0.16f); Sweep(foot, Vector3.zero, IceLight * 0.6f, 2.0f, 0.24f); }
            else { Add(Fx.Spark, Up(foot, 0.7f), Vector3.zero, 0.26f, 1.2f); Sweep(foot, Vector3.zero, ShockLight * 0.45f, 2.2f, 0.22f); }
        }

        /// <summary>How much of the new matter there is here, 0-1: it runs from the place that was touched.</summary>
        float Taken(Track t, Vector3 p) => t.Of == Stuff.None ? 0f : Smooth(0f, 0.45f, (_time - t.TakenAt) * 7f - Planar2(p - t.From).magnitude * 0.8f + 0.05f);

        /// <summary>All that is drawn until <see cref="Plain"/> is made of what this spell took.</summary>
        void Made(Stuff of, float much) => _pool.Taken = of == Stuff.None || much <= 0.01f ? default : new Vector4((float)of, much, _time, FeelOptions.ReducedFlashes ? 1f : 0f);
        void Plain() => _pool.Taken = default;

        // The dust a spell carries: soot, snow, the dark of a storm.
        Vector4 DustOf(Stuff of, float much) => Vector4.Lerp(_dust, of == Stuff.Fire ? new Vector4(0.15f, 0.075f, 0.065f, 1f) : of == Stuff.Ice ? new Vector4(0.55f, 0.74f, 0.88f, 1f) : of == Stuff.Volt ? new Vector4(0.13f, 0.105f, 0.24f, 1f) : _dust, much);

        /// <summary>Flames standing on something, seen from the front: the fire of the ball, that stays in place.</summary>
        void Hearth(Vector3 root, float high, float half, float seed, float strength, int order, float worn = 0f)
        {
            if (strength <= 0.02f) return;
            var look = FacingEye(root); root += (_eye - root).normalized * 0.30f; /* in front of what it stands on */ high *= 0.55f + 0.45f * strength; // it grows, it does not fade in
            _pool.Draw(Look.Fire, root + look * new Vector3(0f, high * 0.46f, 0f), look, new Vector3(half * 3.4f, high * 1.3f, 1f), order, new Vector4(11f + Thin, _time + seed * 0.37f, 1f, Mathf.Clamp01(strength * 2f)), new Vector4(1f, high, half), new Vector4(0f, seed % 17f, worn, 0f), new Vector4(1f, 0f, 0f));
        }

        /// <summary>A thin stroke that jumps between two points, another one each instant.</summary>
        void Leap(Vector3 a, Vector3 b, float bow, float wide, float seed, float strength, float rate = 15f)
        {
            var way = b - a; float l = way.magnitude; if (l < 0.12f || strength <= 0.03f) return;
            float beat = seed + Beat(rate); var d = way / l; var side = Vector3.Cross(d, (a - _eye).normalized).normalized; int n = Mathf.Clamp(Mathf.CeilToInt(l / 0.22f), 3, 14); _strokes.Open();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, hold = Mathf.Min(1f, 4f * u * (1f - u) + 0.05f), off = i == 0 || i == n ? 0f : (i % 2 == 0 ? 1f : -1f) * (0.04f + 0.11f * Chance(beat + i * 3.1f)) * Mathf.Min(1f, l);
                _strokes.To(a + way * u + side * (off + bow * hold * (Chance(beat + 31f) - 0.5f) * 2f) + Vector3.up * (Mathf.Abs(bow) * hold * 0.5f), wide * (0.7f + 0.8f * Chance(beat + i * 7.7f)));
            }
            _strokes.Lay(0f, _strokes.Length, 1f, strength, 0.12f, 0.12f);
        }

        /// <summary>1 while the stroke is there, less between two: a light that jumps with it, held steady with reduced flashes.</summary>
        float Jump(float seed) => FeelOptions.ReducedFlashes ? 0.6f : 0.45f + 0.55f * Chance(Mathf.Floor(_time * 13f) + seed);

        // What it sheds on the street: true light, in the colour of the matter.
        void MatterLight(Stuff of, Vector3 at, float reach, float much, float seed, float high = 1f)
        {
            if (much <= 0.02f) return;
            if (of == Stuff.Fire) { float blink = 0.90f + 0.10f * Mathf.Sin(_time * 23f + seed) * Mathf.Sin(_time * 9f + seed); FireGlow(at, reach, 0.95f * much * blink); _pool.Lamp(Up(at, high), FireLamp, 6f * much * blink, reach + 1f, true); }
            else if (of == Stuff.Ice) { _pool.Draw(Look.Light, Up(at, Floor), Quaternion.identity, Flat(reach * 2f), 0, IceLight * (0.24f * much), new Vector4(reach, 0f)); _pool.Lamp(Up(at, high), IceLamp, 0.8f * much, reach); }
            else if (of == Stuff.Volt) { float j = Jump(seed); _pool.Draw(Look.Light, Up(at, Floor), Quaternion.identity, Flat(reach * 2f), 0, ShockLight * (0.42f * much * j), new Vector4(reach, 0f)); _pool.Lamp(Up(at, high), ShockLamp, 2.4f * much * j, reach + 0.6f); }
        }

        // ---- what moves leaves its matter on the street ----

        /// <summary>Lays a patch each half metre of its way.</summary>
        void Leave(Track t, Vector3 at, float radius, float life)
        {
            if (t.Of == Stuff.None) return;
            float far = Planar2(at - t.Laid).magnitude; if (far < TrailStep) return;
            if (far < 3f) { ref var e = ref Add(Fx.Left, at, t.D, life, radius); e.Subject = (int)t.Of; }
            t.Laid = at;
        }

        void PlayLeft(ref Effect e)
        {
            var of = (Stuff)e.Subject; float k = e.T / e.Life, seen = Smooth(0f, 0.10f, e.T) * (1f - Smooth(0.55f, 1f, k)), r = e.Size; var at = Up(e.P, Floor + 0.004f);
            if (of == Stuff.Fire)
            {
                _pool.Draw(Look.Shade, Up(e.P, Floor), Quaternion.Euler(0f, e.Seed * 47f, 0f), Flat(r * 2.3f), 0, new Vector4(0.34f, 0.24f, 0.24f, 0.55f * (1f - Smooth(0.7f, 1f, k))), new Vector4(3f, 1f, e.Seed % 31, 0.6f));
                var side = Side(e.D);
                for (int n = 0; n < 2; n++)
                {   // it still burns, low, here and there
                    float c = Chance(e.Seed + n * 7.3f), high = (0.30f + 0.26f * c) * (1f - Smooth(0.15f + 0.3f * c, 0.6f + 0.35f * c, k));
                    if (high > 0.08f) Hearth(e.P + side * ((n - 0.5f + 0.7f * (c - 0.5f)) * r * 1.1f) + e.D * ((Chance(e.Seed + n * 3.9f) - 0.5f) * 0.5f), high, 0.10f + 0.10f * c, e.Seed + n * 5f, seen, 2, 0.4f * k);
                }
                FireGlow(e.P, r * 1.5f, 0.35f * seen);
            }
            else if (of == Stuff.Ice) _pool.Draw(Look.Ground, at, Quaternion.Euler(0f, e.Seed * 40f, 0f), Flat(r * 2.2f), 1, new Vector4(0f, _time, 0.95f, 0.60f * seen), new Vector4(r, 0f, e.Seed % 31, 0f));
            else
            {
                for (int n = 0; n < 2; n++)
                {   // what is left of the charge crawls on the paving
                    float beat = e.Seed + n * 11f + Beat(7f), a = Chance(beat) * 6.283f; if (Chance(beat + 5f) > 0.35f + 0.65f * seen) continue; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    Leap(at - o * 0.8f, at + o * (0.5f + 0.5f * Chance(beat + 3f)), 0.05f, 0.08f, e.Seed + n * 5f, 0.8f * seen, 7f);
                }
                _pool.Draw(Look.Light, Up(e.P, Floor), Quaternion.identity, Flat(r * 3f), 0, ShockLight * (0.30f * seen * Jump(e.Seed)), new Vector4(r * 1.5f, 0f));
            }
        }

        // ---- the tornado ----

        void DressTornado(Track t, Vector3 at, float core, float pull, float much, bool small)
        {
            float high = FunnelHeight * TallOf(core), rise = Mathf.Clamp01(much * 1.4f);
            MatterLight(t.Of, at, core * 1.4f + 1.9f, much, t.Id, 1.3f);
            Leave(t, at, core * 0.85f, t.Of == Stuff.Fire ? 1.6f : 1.3f);
            int few = small ? 1 : 2;
            if (t.Of == Stuff.Fire)
            {
                for (int n = 0; n < 3 * few; n++)
                {   // tongues thrown off the column, the way it turns
                    float id = n * 0.618f % 1f, run = Mathf.Repeat(_time * 1.15f + id * 3f, 1f), h = 0.12f + 0.80f * run, a = _time * 6f + n * 6.283f / (3 * few), b = a + 0.95f, r = core * (0.60f + 0.85f * h * h), r2 = r * 1.22f;
                    Tongue(at + new Vector3(Mathf.Cos(a) * r, high * h, Mathf.Sin(a) * r), at + new Vector3(Mathf.Cos(b) * r2, high * Mathf.Min(1.12f, h + 0.24f), Mathf.Sin(b) * r2), 0.17f * core / 0.8f, false, _time, n * 3f + t.Id % 7, 1f - Mathf.Sin(run * Mathf.PI), 0f, rise, Mathf.Sin(a) > 0f ? 2 : 7);
                }
                float foot = core * 0.80f, tall = 0.85f * TallOf(core) * rise; // the same curtain of flames as under an explosion, low, all round its foot
                _pool.Draw(Look.FireWall, Up(at, Floor), Quaternion.Euler(0f, _time * 130f, 0f), Vector3.one, 3, new Vector4(2f + Thin, _time, 0.10f, rise), new Vector4(foot, 0.30f, tall, 11f), new Vector4(t.Id % 40, 1f, 0f));
                _pool.Draw(Look.FireWall, Up(at, Floor), Quaternion.Euler(0f, _time * 130f, 0f), Vector3.one, 7, new Vector4(2f + Thin, _time, 0.10f, rise), new Vector4(foot * 1.05f, 0.30f, tall * 0.9f, 13f), new Vector4(t.Id % 40 + 20f, -1f, 0.55f));
                for (t.Arm += _dt * 22f * few * much; t.Arm >= 1f; t.Arm--)
                {
                    float a = _motes.Rand(0f, 6.28f), h = _motes.Rand(); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    _motes.Emit(Mote.FireDrop, Up(at, high * h) + o * (core * (0.6f + 0.8f * h)), new Vector3(-o.z, 0f, o.x) * 3.4f + o * 0.9f + Vector3.up * _motes.Rand(1f, 2.8f), _motes.Rand(0.08f, 0.15f), _motes.Rand(0.35f, 0.75f), Ember, 1.9f, -1.5f, 1.4f);
                }
            }
            else if (t.Of == Stuff.Ice)
            {
                _pool.Draw(Look.Ground, Up(at, Floor + 0.004f), Quaternion.identity, Flat(core * 3.4f), 1, new Vector4(0f, _time, 1.1f * much, 0.75f), new Vector4(core * 1.55f, 0f, t.Id % 31, 0f));
                for (int n = 0; n < 7 * few; n++)
                {   // blades of ice carried round, points ahead
                    float id = n * 0.618f % 1f, h = 0.08f + 0.80f * id + 0.04f * Mathf.Sin(_time * 2.6f + n), a = _time * (5.6f - 1.8f * h) + n * 2.4f, r = core * (0.80f + 0.85f * h * h), s = (0.16f + 0.17f * Chance(n * 3.3f)) * rise; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var way = new Vector3(-o.z, 0.35f, o.x);
                    _pool.Draw(n % 3 == 0 ? Look.TuskA : n % 3 == 1 ? Look.TuskB : Look.TuskC, at + o * r + Vector3.up * (0.08f + high * h), Quaternion.FromToRotation(Vector3.up, way.normalized), new Vector3(s * 0.75f, s * 2.1f, s * 0.75f), 0, new Vector4(n % 17, 0f, 0f, 0f));
                }
                for (t.Arm += _dt * 9f * few * much; t.Arm >= 1f; t.Arm--) { float a = _motes.Rand(0f, 6.28f); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Chips(Up(at, high * _motes.Rand()) + o * core, new Vector3(-o.z, 0.2f, o.x) * 3f + o, 1, 0.13f); }
            }
            else
            {
                for (int n = 0; n < 1 + few; n++)
                {   // the stroke winds down the column, then finds the street
                    float beat = Beat(11f) + n * 41f, a = Chance(beat) * 6.283f, turn = 2.2f + 1.6f * Chance(beat + 5f), top = 0.95f - 0.25f * Chance(beat + 9f); if (Chance(beat + 17f) > 0.82f) continue;
                    _strokes.Open(); const int Parts = 13;
                    for (int i = 0; i <= Parts; i++)
                    {
                        float u = i / (float)Parts, h = top * (1f - u), w = a + turn * u, r = core * (0.55f + 0.85f * h * h) * (1.02f + 0.16f * (i % 2 == 0 ? 1f : -1f) * Chance(beat + i * 3f));
                        _strokes.To(at + new Vector3(Mathf.Cos(w) * r, 0.08f + high * h, Mathf.Sin(w) * r), (n == 0 ? 0.17f : 0.10f) * (0.6f + 0.8f * Chance(beat + i * 7f)));
                    }
                    _strokes.Lay(0f, _strokes.Length, 1f, 0.95f * much, 0.25f, 0.10f);
                    float end = a + turn, far = core * (1.3f + 0.9f * Chance(beat + 21f)); var from = at + new Vector3(Mathf.Cos(end) * core * 0.55f, 0.08f, Mathf.Sin(end) * core * 0.55f);
                    Leap(from, at + new Vector3(Mathf.Cos(end + 0.35f) * far, 0.05f, Mathf.Sin(end + 0.35f) * far), 0.10f, 0.10f, n * 13f, 0.9f * much, 11f);
                }
                for (t.Arm += _dt * 10f * few * much; t.Arm >= 1f; t.Arm--) { var o = _motes.Around(0f).normalized; _motes.Emit(Mote.Spark, Up(at, high * _motes.Rand(0.05f, 0.9f)) + o * core, o * _motes.Rand(1.5f, 3.5f) + Vector3.up, 0.08f, _motes.Rand(0.14f, 0.30f), SparkViolet, 3.2f, 6f, 1f, at.y); }
            }
        }

        // It lets go: what it held is thrown around.
        void TornadoLets(Stuff of, Vector3 at, float core)
        {
            if (of == Stuff.Fire) { for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.4f; Add(Fx.FireHit, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (core * 1.25f), Vector3.zero, FireLife, 0.55f); } }
            else if (of == Stuff.Ice) { Rubble(true, Up(at, 0.9f), Vector3.zero, 16, 5f, 0.19f, at.y); Add(Fx.Frost, at, Vector3.zero, 1.7f, core * 1.8f); Sweep(at, Vector3.zero, IceLight * 0.7f, core + 2f, 0.28f); }
            else if (of == Stuff.Volt) { ref var s = ref Add(Fx.Spark, Up(at, 0.3f), Vector3.zero, 0.3f, core * 1.6f); s.Extra = core * 1.6f; Sweep(at, Vector3.zero, ShockLight * 0.65f, core + 2.2f, 0.26f); }
        }

        // ---- the wall ----

        /// <summary>One cell of the wall that stands: what its new matter adds to the slabs.</summary>
        void DressCell(Track t, Vector3 at, int seed, float much)
        {
            float a = Chance(seed), b = Chance(seed * 1.7f + 3f); var wall = Along(t.D);
            if (t.Of == Stuff.Fire)
            {   // it burns on its crest and through its joints; never higher than what one sees over
                var crest = at + wall * new Vector3((a - 0.5f) * 0.25f, 0.92f * BlockHeight + 0.14f * b, 0.02f);
                Hearth(crest, 0.78f + 0.34f * a, 0.38f, seed % 13 + 1f, much, 4);
                Hearth(at + wall * new Vector3((b - 0.5f) * 0.6f, 0.34f, -0.40f), 0.56f + 0.24f * b, 0.26f, seed % 11 + 5f, much, 5);
                Hearth(at + wall * new Vector3((0.5f - a) * 0.6f, 0.20f, 0.46f), 0.50f + 0.24f * a, 0.25f, seed % 7 + 9f, much, 5);
                MatterLight(t.Of, at, 2.0f, 0.75f * much, seed, 0.9f);
                if (_motes.Rand() < _dt * 7f * much) _motes.Emit(Mote.FireDrop, crest + _motes.Around(0.3f) * 0.3f, new Vector3(_motes.Rand(-0.4f, 0.4f), _motes.Rand(0.9f, 2f), _motes.Rand(-0.4f, 0.4f)), _motes.Rand(0.07f, 0.12f), _motes.Rand(0.5f, 0.9f), Ember, 1.6f, -0.8f, 0.8f);
                if (_motes.Rand() < _dt * 2.2f * much && Clear(Up(crest, 0.9f))) _motes.Emit(Mote.Billow, Up(crest, 0.55f), Vector3.up * 0.9f, 0.34f, 0.8f, Soot * new Color(1f, 1f, 1f, 0.55f), 0f, 0f, 0.4f, -1000f, 1.9f);
            }
            else if (t.Of == Stuff.Ice)
            {   // points grown out of its foot and off its crest
                for (int n = 0; n < 4; n++)
                {
                    float c = Chance(seed + n * 5.3f), side = n < 2 ? -1f : 1f, s = (0.30f + 0.26f * c) * Back(much); if (s < 0.03f) continue;
                    var foot = at + wall * new Vector3((n % 2 - 0.5f) * 0.50f + 0.16f * (c - 0.5f), -0.04f, side * 0.46f);
                    _pool.Draw(n % 2 == 0 ? Look.TuskA : Look.TuskB, foot, wall * Quaternion.Euler(side * (30f + 16f * c), 0f, (c - 0.5f) * 40f), new Vector3(s * 0.62f, s * 1.35f, s * 0.62f), 0, new Vector4((seed + n) % 17, 0f, 0f, 0f));
                }
                _pool.Draw(Look.Ground, Up(at, Floor + 0.004f), Quaternion.Euler(0f, seed * 40f, 0f), Flat(2.1f), 1, new Vector4(0f, _time, 1.1f * much, 0.80f), new Vector4(0.95f, 0f, seed % 31, 0f));
                MatterLight(t.Of, at, 1.7f, 0.55f * much, seed, 0.8f);
                if (_motes.Rand() < _dt * 2.5f * much) _motes.Emit(Mote.Billow, at + _motes.Around(0.2f) * 0.6f, _motes.Around(0f) * 0.5f, 0.45f, 0.9f, Rimy * new Color(1f, 1f, 1f, 0.40f), 0f, 0f, 0.8f, -1000f, 1.7f); // the cold runs down
            }
            else if (t.Of == Stuff.Volt)
            {
                Leap(at + wall * new Vector3(-0.30f, 0.44f, -0.30f), at + wall * new Vector3(0.28f, 0.52f, -0.34f), 0.05f, 0.10f, seed, 0.95f * much);
                if (Chance(seed + Beat(9f)) > 0.45f) Leap(at + wall * new Vector3((a - 0.5f) * 0.5f, 0.46f, 0.30f), at + wall * new Vector3((b - 0.5f) * 1.2f, 0.04f, 0.95f), 0.08f, 0.08f, seed + 19f, 0.85f * much, 9f);
                MatterLight(t.Of, at, 1.8f, 0.55f * much, seed, 0.5f);
                if (_motes.Rand() < _dt * 5f * much) _motes.Emit(Mote.Spark, Up(at, 0.5f) + _motes.Around(0f) * 0.4f, _motes.Around(1f) * 2.2f, 0.07f, 0.22f, SparkViolet, 3.2f, 7f, 1f, at.y);
            }
        }

        // The stroke runs along the whole wall, over the gap it holds open.
        void WallThread(WallLine w, float much)
        {
            for (int n = 0; n < 2; n++) Leap(Up(w.At - w.Side * w.Half, 0.55f + 0.55f * n), Up(w.At + w.Side * w.Half, 0.50f + 0.60f * n), 0.12f, n == 0 ? 0.12f : 0.08f, w.Seed + n * 37f, (n == 0 ? 0.95f : 0.75f) * much, 12f);
        }

        struct WallLine { public Vector3 At, Side; public float Half; public int Seed; }

        /// <summary>The slab on its way down, then on the ground.</summary>
        void DressFall(Track t, Vector3 foot, Vector3 up, Vector3 side, float half, float tall)
        {
            for (int n = -1; n <= 1; n++)
            {
                var p = foot + side * (n * half * 0.62f) + up * (tall * 0.55f); float much = Taken(t, foot); int seed = t.Id * 3 + n + 20;
                if (t.Of == Stuff.Fire) { Hearth(p, 0.90f, 0.46f, seed % 13 + 1f, much, 4); Hearth(p - up * (tall * 0.35f), 0.7f, 0.36f, seed % 11 + 6f, much, 5); MatterLight(t.Of, Planar2(p) + Vector3.up * foot.y, 2.0f, 0.75f * much, seed, 0.9f); }
                else if (t.Of == Stuff.Ice) MatterLight(t.Of, Planar2(p) + Vector3.up * foot.y, 1.7f, 0.5f * much, seed);
                else if (t.Of == Stuff.Volt) { Leap(p - side * (half * 0.35f), p + side * (half * 0.35f), 0.12f, 0.12f, seed, much); MatterLight(t.Of, Planar2(p) + Vector3.up * foot.y, 1.8f, 0.5f * much, seed); }
            }
        }

        void WallBreaks(Stuff of, Vector3 at, Vector3 d, Vector3 side, float half)
        {
            for (int n = -1; n <= 1; n++)
            {
                var p = at + side * (n * half * 0.70f);
                if (of == Stuff.Fire) { Add(Fx.FireHit, p + d * 0.3f, d, FireLife, 0.72f); ref var e = ref Add(Fx.Left, p, d, 1.9f, 0.80f); e.Subject = (int)of; }
                else if (of == Stuff.Ice) { Rubble(true, Up(p, 0.25f), d * 0.7f, 8, 4.8f, 0.20f, at.y); Add(Fx.Frost, p, d, 1.7f, 0.95f); Roll(p, 0.4f, 5, 3.4f, 0.7f, Rimy, 0.55f); }
                else if (of == Stuff.Volt) { Add(Fx.Spark, Up(p, 0.3f), d, 0.28f, 1.1f); ref var e = ref Add(Fx.Left, p, d, 0.9f, 0.85f); e.Subject = (int)of; }
            }
            if (of == Stuff.Ice) Sweep(at, side, IceLight * 0.7f, 2.4f, 0.28f, half); else if (of == Stuff.Volt) Sweep(at, side, ShockLight * 0.6f, 2.5f, 0.24f, half);
        }

        // ---- the wave ----

        void DressWave(Track t, Vector3 at, Vector3 d, Vector3 side, float half, float high, float speed, bool[] open, float much)
        {
            var look = Along(d); int count = Mathf.Max(5, Mathf.CeilToInt(half * 2f / 0.42f));
            MatterLight(t.Of, at + side * (half * 0.5f), 2.1f, 0.75f * much, t.Id, 0.8f); MatterLight(t.Of, at - side * (half * 0.5f), 2.1f, 0.75f * much, t.Id + 5, 0.8f);
            if (Planar2(at - t.Laid).magnitude >= TrailStep) { var was = t.Laid; for (int n = -1; n <= 1; n++) { t.Laid = was + side * (n * half * 0.62f); Leave(t, at + side * (n * half * 0.62f) - d * 0.3f, half * 0.42f, t.Of == Stuff.Fire ? 1.5f : 1.2f); } t.Laid = at; }
            for (int i = 0; i < count; i++)
            {
                float x = ((i + 0.5f) / count * 2f - 1f) * 0.94f, c = Chance(i * 3.7f + t.Id), crest = high * (1f - 0.28f * x * x), back = 0.16f * x * x; if (!open[Mathf.Clamp((int)((x + 1f) * 2.5f), 0, 4)]) continue;
                var p = at + side * (x * half) - d * back;
                if (t.Of == Stuff.Fire) Hearth(p + d * 0.02f + Vector3.up * (crest * 0.78f), 0.50f + 0.26f * c, 0.28f, i * 2.3f + t.Id % 7, much, i % 2 == 0 ? 4 : 6);
                else if (t.Of == Stuff.Ice)
                {   // points torn forward by its run
                    float s = high * (0.52f + 0.38f * c) * Back(much); if (s < 0.05f) continue;
                    _pool.Draw(i % 3 == 0 ? Look.TuskA : i % 3 == 1 ? Look.TuskB : Look.TuskC, p + d * (0.04f + 0.10f * (i % 2)) + Vector3.up * (crest * (i % 2 == 0 ? 0.42f : 0.02f)), look * Quaternion.Euler(44f + 20f * c, 0f, (Chance(i * 5.1f) - 0.5f) * 34f), new Vector3(s * 0.46f, s * 1.35f, s * 0.46f), 0, new Vector4(i % 17, 0f, 0f, 0f));
                }
            }
            if (t.Of == Stuff.Volt)
            {
                for (int n = 0; n < 2; n++)
                {
                    float beat = Beat(12f) + n * 23f, from = Chance(beat) * 1.2f - 1f, to = Mathf.Min(0.95f, from + 0.7f + 0.5f * Chance(beat + 3f));
                    Leap(at + side * (from * half) + Vector3.up * (high * 0.96f), at + side * (to * half) + Vector3.up * (high * 0.94f), 0.14f, 0.13f, n * 7f, 0.95f * much, 12f);
                }
                float w = Chance(Beat(9f) + 3f) * 1.8f - 0.9f; Leap(at + side * (w * half) + d * 0.2f + Vector3.up * (high * 0.6f), at + side * ((w + 0.25f) * half) + d * 0.95f + Vector3.up * 0.04f, 0.08f, 0.09f, 3f, 0.9f * much, 9f); // it reaches ahead
                float z = Chance(Beat(8f) + 9f) * 1.6f - 0.8f; Leap(at + side * (z * half) - d * 0.5f + Vector3.up * 0.05f, at + side * ((z - 0.3f) * half) - d * 1.7f + Vector3.up * 0.05f, 0.06f, 0.09f, 11f, 0.7f * much, 8f); // and back over the wet street
            }
        }

        /// <summary>The wave that is here burns or is frozen: what it hits is not splashed. False = plain water.</summary>
        bool DryWave(Vector3 at, Vector3 d)
        {
            Stuff of = Stuff.None; float best = 6f; foreach (var t in _tracks) if (t.On && t.Kind == Thing.Wave && t.Of != Stuff.None) { float far = Planar2(t.P - at).sqrMagnitude; if (far < best) { best = far; of = t.Of; } }
            if (of == Stuff.Fire) Add(Fx.FireHit, at, d, FireLife, 0.65f);
            else if (of == Stuff.Ice) { Rubble(true, Up(at, 0.4f), d * 0.7f, 7, 4f, 0.17f, at.y); Add(Fx.Frost, at, d, 1.4f, 0.75f); }
            else return false;
            Kick(d, 0.4f); return true;
        }

        // What flies off its lip.
        void Fling(Stuff of, Vector3 lip, Vector3 d, float speed, float floor)
        {
            if (of == Stuff.Fire) _motes.Emit(Mote.FireDrop, lip, d * speed * _motes.Rand(0.4f, 1f) + _motes.Around(1f) * 0.8f + Vector3.up * _motes.Rand(0.6f, 2f), _motes.Rand(0.08f, 0.15f), _motes.Rand(0.25f, 0.5f), Ember, 2f, -1f, 1.5f);
            else if (of == Stuff.Ice) { if (_motes.Rand() < 0.4f) Chips(lip, d * speed * 0.7f, 1, 0.13f); else if (_motes.Rand() < 0.3f) _motes.Emit(Mote.Billow, Up(lip, -0.4f), d * speed * 0.6f, 0.34f, 0.45f, Rimy * new Color(1f, 1f, 1f, 0.6f), 0f, 0f, 2f, -1000f, 1.6f); }
        }

        // ---- the big stone ----

        void DressSlider(Track t, Vector3 at, Vector3 d, float radius, float fast, float much)
        {
            float k = radius / 0.6f; var side = Side(d); MatterLight(t.Of, at, 2.4f * k, much, t.Id, 0.9f);
            if (fast > 0.02f) Leave(t, at - d * (radius * 0.5f), radius * 0.62f, t.Of == Stuff.Fire ? 1.6f : 1.3f); else t.Laid = at;
            if (t.Of == Stuff.Fire)
            {
                for (int n = 0; n < 5; n++)
                {   // it burns where it stands; once it slides, the flames lie down behind it
                    float a = n * 1.2566f + 0.5f, c = Chance(n * 3f + t.Id); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (radius * (n == 4 ? 0.1f : 0.66f)); float up = n == 4 ? 0.52f * k : 0.30f * k;
                    var root = Up(at, up) + o; if (fast < 0.3f) Hearth(root, (0.52f + 0.26f * c) * k, 0.27f * k, n * 2.7f + 1f, much * (1f - fast * 2.5f), n % 2 == 0 ? 4 : 6);
                    if (fast > 0.1f) Tongue(root + d * (radius * 0.35f), root - d * (radius * (1.3f + 1.0f * c)) + Vector3.up * (0.10f + 0.14f * c), 0.24f * k, false, _time, n * 2.7f, 0.1f, 0f, much * Mathf.Min(1f, fast * 2f), 4 + n % 3);
                }
                if (_motes.Rand() < _dt * (12f + 30f * fast) * much) _motes.Emit(Mote.FireDrop, Up(at, 0.45f * k) + _motes.Around(0.2f) * radius, -d * (fast * 3f) + _motes.Around(1f) * 0.6f + Vector3.up * _motes.Rand(0.8f, 2f), _motes.Rand(0.08f, 0.14f), _motes.Rand(0.35f, 0.7f), Ember, 1.8f, -1f, 1f);
            }
            else if (t.Of == Stuff.Ice)
            {
                _pool.Draw(Look.Ground, Up(at, Floor + 0.004f), Quaternion.Euler(0f, t.Id * 40f, 0f), Flat(radius * 3.3f), 1, new Vector4(0f, _time, 1.1f * much, 0.80f * (1f - 0.6f * fast)), new Vector4(radius * 1.5f, 0f, t.Id % 31, 0f));
                for (int n = 0; n < 5; n++)
                {
                    float a = (t.Lean + n * 72f) * Mathf.Deg2Rad, c = Chance(n * 5f + t.Id), s = (0.34f + 0.22f * c) * k * Back(much); if (s < 0.03f) continue; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    _pool.Draw(n % 2 == 0 ? Look.TuskA : Look.TuskB, at + o * (radius * 0.78f), Quaternion.FromToRotation(Vector3.up, (o + Vector3.up * (0.75f + 0.6f * c)).normalized), new Vector3(s * 0.62f, s * 1.3f, s * 0.62f), 0, new Vector4(n + 2f, 0f, 0f, 0f));
                }
                if (fast > 0.1f && _motes.Rand() < _dt * 40f) { float s = _motes.Rand() < 0.5f ? -1f : 1f; _motes.Emit(Mote.Billow, Up(at, 0.1f) - d * radius * 0.6f + side * (s * radius * 0.7f), side * (s * 1.6f), 0.42f, 0.5f, Rimy * new Color(1f, 1f, 1f, 0.7f), 0f, 0f, 3f, -1000f, 1.7f); }
            }
        }

        /// <summary>Lightning broke the stone: its pieces turn around the stroke that holds them together, off the ground.</summary>
        void SplitStone(Track t, Vector3 at, Vector3 d, float radius, Quaternion turn, float much, int seed)
        {
            float k = radius / 0.6f, lift = 0.24f * k * Back(much); var heart = Up(at, 0.36f * k + lift);
            for (int n = 0; n < 5; n++)
            {
                float a = n * 1.2566f, c = Chance(n * 3.1f + seed); bool top = n == 4; var o = top ? new Vector3(0f, 0.34f * k, 0f) : new Vector3(Mathf.Cos(a * 1.25f), 0f, Mathf.Sin(a * 1.25f)) * (radius * (0.60f + 0.10f * Mathf.Sin(_time * 5f + n * 2f)));
                var p = Up(at, lift * (0.7f + 0.5f * c) + 0.03f * Mathf.Sin(_time * 6f + n * 1.9f)) + turn * o; float s = radius * (top ? 0.95f : 1.02f + 0.20f * c);
                _pool.Draw(Look.StoneC, p, turn * Quaternion.Euler((c - 0.5f) * 24f, a * 57.3f + 20f * c, 10f * (n % 2 == 0 ? 1f : -1f)), new Vector3(s, 0.50f * k * (0.8f + 0.4f * c), s * 0.82f), 0, new Vector4((seed + n * 3) % 23, 1f, 0f, 0f));
                Leap(heart, Up(p, 0.24f * k) + (turn * o).normalized * (top ? 0f : 0.10f), 0.06f, 0.11f, n * 9f + seed, 0.9f * much);
                if (n < 3 && Chance(n + Beat(9f)) > 0.4f) Leap(Up(p, 0.05f), at + turn * o * 1.65f + Vector3.up * 0.04f, 0.06f, 0.09f, n * 17f, 0.85f * much, 9f); // down to the street
            }
            if (_motes.Rand() < _dt * 12f * much) _motes.Emit(Mote.Spark, heart, _motes.Around(0.8f) * 3.2f, 0.08f, 0.22f, SparkViolet, 3.2f, 6f, 1f, at.y);
        }

        void SliderBursts(Stuff of, Vector3 at, Vector3 d, float k)
        {
            if (of == Stuff.Fire) { Add(Fx.FireHit, at, d, FireLife, 0.95f * k); }
            else if (of == Stuff.Ice) { Rubble(true, Up(at, 0.35f), d * 0.7f, 14, 4.6f, 0.20f * k, at.y); Add(Fx.Frost, at, d, 1.7f, 1.1f * k); Sweep(at, Vector3.zero, IceLight * 0.7f, 2.2f, 0.26f); }
            else if (of == Stuff.Volt) { Add(Fx.Spark, Up(at, 0.4f), d, 0.30f, 1.6f * k); Sweep(at, Vector3.zero, ShockLight * 0.6f, 2.3f, 0.24f); }
        }
    }
}
