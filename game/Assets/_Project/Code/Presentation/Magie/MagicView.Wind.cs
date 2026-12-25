using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Wind: a column of the dust of the street, dark behind and bright on its crests, that tears the paving off and turns it. Whoever is inside stands out against its back wall.</summary>
    public sealed partial class MagicView
    {
        const float FunnelHeight = 2.45f;

        void DrawTornadoes()
        {
            var list = _world.Tornadoes;
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i]; var at = w.Position + w.Direction * (w.Speed * _ahead);
                var t = Follow(Thing.Tornado, w.Id, at, w.Direction, out bool fresh);
                if (t == null) continue;
                if (fresh) ReadCards(t, w.OwnerId, w.Carrier, w.Lineage, w.CoreRadius / Bare(w.OwnerId, w.Carrier, w.CoreRadius), w.Scale < 0.7f);
                if (fresh)
                {   // the air falls on the street, then takes hold
                    Crack(at, w.CoreRadius * 1.5f, 1.4f); Roll(at, 0.35f, 14, 5.2f, 0.95f, Billow(), 0.65f); Rubble(false, Up(at, 0.05f), Vector3.zero, 9, 4f, 0.15f, at.y);
                    Leaves(Up(at, 0.3f), Vector3.up * 2.5f, 10); Kick(Vector3.zero, 0.4f);
                }
                t.Radius = w.CoreRadius; t.Extra = w.PullRadius;
                float much = Taken(t, t.From); var street = _dust; if (much > 0f) { Made(t.Of, much); _dust = DustOf(t.Of, much); _windOf = much > 0.4f ? t.Of : Stuff.None; }
                if ((t.Build.Marks & Echoes) != 0) { var late = at - w.Direction * 1.5f; _pool.Draw(Look.Wind, late, Quaternion.identity, Vector3.one, 4, new Vector4(_time * 0.9f + t.Id + 3f, w.CoreRadius * 0.9f, FunnelHeight * 0.85f * TallOf(w.CoreRadius), 0.45f), new Vector4(0.60f, 0.20f), _dust); Threads(late, w.CoreRadius * 0.9f, FunnelHeight * 0.8f * TallOf(w.CoreRadius), 0.4f, t.Id + 5, 2); } // its echo follows
                if (!t.Build.Child && !Crowded) Whirls(t, at, w.CoreRadius);
                Funnel(at, w.CoreRadius, w.PullRadius, Smooth(0f, 0.30f, t.Age + 0.03f), 1f, t.Id, t.Build.Child || Crowded);
                if (much > 0f) { _dust = street; _windOf = Stuff.None; Plain(); DressTornado(t, at, w.CoreRadius, w.PullRadius, much, t.Build.Child || Crowded); }
                var f = new Form { T = t, Family = AugTag.WIND, P = at, D = w.Direction, Half = w.CoreRadius, High = 1.5f, K = w.CoreRadius / Bare(w.OwnerId, w.Carrier, w.CoreRadius), Bounces = w.BouncesLeft }; Wear(ref f);
                if (_motes.Rand() < _dt * 16f)
                {   // dust and stones left behind
                    if (_motes.Rand() < 0.35f) { var o = _motes.Around(0f).normalized; Throw(Look.Pebble, Up(at, 0.1f) + o * (w.CoreRadius * 0.8f), new Vector3(-o.z, 0f, o.x) * 3.6f + o * 1.2f + Vector3.up * _motes.Rand(1.5f, 3.5f), _motes.Rand(0.09f, 0.17f), at.y, 0.9f); }
                    var a = _motes.Around(0f); Puffs(Up(at, 0.12f) + a * (w.CoreRadius * 0.7f), new Vector3(-a.z, 0.3f, a.x) * 2.4f, 1, 0.75f, 0.4f);
                }
            }
        }

        // The cards change the column itself: five small ones hold its foot (Division), two are winding into one (Fusion), it carries half the street (Avalanche).
        void Whirls(Track t, Vector3 at, float core)
        {
            int m = t.Build.Marks; float grown = Smooth(0.05f, 0.30f, t.Age);
            int n = (m & Splits) != 0 ? 5 : (m & Fuse) != 0 ? 2 : 0; float far = n == 5 ? core * 1.35f + 0.10f * Mathf.Sin(t.Age * 9f) : core * 0.95f, small = core * (n == 5 ? 0.42f : 0.72f), high = FunnelHeight * TallOf(core) * (n == 5 ? 0.55f : 1.05f) * grown;
            for (int i = 0; i < n; i++)
            {
                float a = t.Age * (n == 5 ? 2.2f : 4.5f) + i * 6.283f / n; var foot = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
                _pool.Draw(Look.Wind, foot, Quaternion.identity, Vector3.one, 5, new Vector4(_time * 1.2f + i * 3f, small, high, 0.85f), new Vector4(0.60f, 0.16f), _dust); Threads(foot, small * 1.1f, high, 0.95f, t.Id + i * 3, 2);
            }
            if ((m & Rolls) != 0)
                for (int i = 0; i < Mathf.Min(16, 4 + (int)(t.Build.Walked * 3f)); i++)
                {
                    float id = i * 0.618f % 1f, climb = 0.08f + 0.80f * id, a = _time * (6.5f - 2f * climb) + i * 2.4f, r = core * (0.95f + 0.85f * climb), s = (0.30f + 0.26f * Chance(i * 3f)) * grown;
                    _pool.Draw(Look.StoneA + i % 3, at + new Vector3(Mathf.Cos(a) * r, 0.05f + FunnelHeight * climb * grown, Mathf.Sin(a) * r), Quaternion.Euler(_time * 170f + i * 80f, _time * 210f, i * 40f), new Vector3(s, s * 0.55f, s * 0.85f), 0, new Vector4(i % 23, 1f, 0f, 1f));
                }
        }

        /// <summary>A small whirl is lower too.</summary>
        static float TallOf(float core) => Mathf.Clamp(0.35f + 0.65f * core / 0.8f, 0.45f, 1.35f);

        /// <summary>Fine pale threads wound round the column: the sign of the wind, what one reads from far.</summary>
        void Threads(Vector3 at, float core, float high, float strength, int seed, int count)
        {
            const int Parts = 11;
            for (int k = 0; k < count; k++)
            {
                float run = Mathf.Repeat(_time * 0.62f + k / (float)count + seed * 0.13f, 1f), a0 = _time * 8.5f + k * 6.283f / count + seed;
                for (int i = 0; i < Parts; i++)
                {
                    float u = i / (Parts - 1f), h = run * 0.80f + 0.20f * u, a = a0 - (1f - u) * 2.7f, r = core * (0.62f + 0.95f * h * h + 0.25f * h), seen = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(run * Mathf.PI) * strength; if (seen < 0.06f) continue;
                    var p = at + new Vector3(Mathf.Cos(a) * r, 0.10f + high * h, Mathf.Sin(a) * r); var v = new Vector3(-Mathf.Sin(a), 0.10f, Mathf.Cos(a));
                    _motes.Put(Mote.Spark, p, v, 0.16f * (0.4f + 0.6f * seen), Mathf.Max(3f, 2.7f * r / 0.16f / Parts * 2.3f), ThreadColor(seen), u);
                }
            }
        }

        Stuff _windOf; // what the whirl being drawn is made of

        Color ThreadColor(float seen) => _windOf == Stuff.Fire ? new Color(1f, 0.36f, 0.03f, 0.85f * seen) : _windOf == Stuff.Ice ? new Color(0.74f, 0.94f, 1f, 0.95f * seen) : _windOf == Stuff.Volt ? new Color(0.50f, 0.42f, 0.78f, 0.55f * seen) : new Color(0.90f, 1f, 0.97f, 0.95f * seen);

        // The leaves burn, or are covered with frost.
        Color LeafOf(int i) => _windOf == Stuff.Fire ? new Color(1f, 0.30f + 0.12f * (i % 3), 0.03f, 1f) : _windOf == Stuff.Ice ? new Color(0.62f, 0.84f, 0.95f, 1f) : LeafColor(i);

        void Funnel(Vector3 at, float core, float pull, float grown, float strength, int seed, bool small = false)
        {
            var foot = Up(at, Floor);
            float FunnelHeight = MagicView.FunnelHeight * TallOf(core);
            Threads(at, core, FunnelHeight * grown, grown * strength, seed, small ? 2 : 4);
            if (small)
            {   // forty of them must hold: the column, its threads, a little dust
                _pool.Draw(Look.Shade, foot, Quaternion.identity, Flat(core * 3.2f), 0, new Vector4(0.30f, 0.27f, 0.36f, 0.88f * grown * strength), new Vector4(0f, 0f, 0f, 0.75f));
                _pool.Draw(Look.Wind, at, Quaternion.identity, Vector3.one, 5, new Vector4(_time + seed, core * (0.7f + 0.3f * grown), FunnelHeight * grown, 0.9f * strength), new Vector4(0.60f, 0.24f * TallOf(core)), _dust);
                _pool.Draw(Look.Funnel, at, Quaternion.identity, Vector3.one, 3, new Vector4(_time + seed, core * (0.7f + 0.3f * grown), FunnelHeight * grown, strength), new Vector4(-1f, 0f, 1f), _dust);
                for (int n = 0; n < 6; n++) { float a = _time * 6f + n * 1.047f, r = core * (1f + 0.25f * (n % 2)); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); if (n % 2 == 0) _motes.Put(Mote.Billow, Up(at + o * r, 0.12f), Vector3.zero, 0.42f * grown, 1f, Dust(0.7f, 1.1f), n * 0.17f, 0.3f); else _motes.Put(Mote.Leaf, Up(at + o * r, 0.3f + 0.25f * n * TallOf(core)), new Vector3(-o.z, 0.2f, o.x), 0.20f * grown, 1f, LeafOf(n / 2), n * 0.2f); }
                return;
            }
            _pool.Draw(Look.Shade, foot, Quaternion.identity, Flat(core * 3.2f), 0, new Vector4(0.30f, 0.27f, 0.36f, 0.88f * grown * strength), new Vector4(0f, 0f, 0f, 0.75f));
            _pool.Draw(Look.Ground, foot, Quaternion.identity, Flat(pull * 2f), 1, new Vector4(3f, _time, 1f, grown * strength * (_windOf == Stuff.Fire ? 0.35f : 1f)), new Vector4(pull, core), _dust);
            _pool.Draw(Look.Wind, at, Quaternion.identity, Vector3.one, 5, new Vector4(_time + seed, core * (0.7f + 0.3f * grown), FunnelHeight * grown, 0.8f * strength), new Vector4(0.60f, 0.24f), _dust);
            var air = new Vector4(_time + seed, core * (0.7f + 0.3f * grown), FunnelHeight * grown, strength);
            _pool.Draw(Look.Funnel, at, Quaternion.identity, Vector3.one, 3, air, new Vector4(-1f, 0f, 1f), _dust); // its back wall, then the front one, torn open
            _pool.Draw(Look.Funnel, at, Quaternion.identity, Vector3.one, 6, air, new Vector4(1f, 0f, 1f), _dust);
            for (int n = 0; n < 4; n++)
            {   // slabs torn off the street, their raw side showing
                float climb = 0.16f + 0.19f * n + 0.05f * Mathf.Sin(_time * 2.3f + n * 1.7f), a = _time * (6.2f - 1.6f * climb) + n * 1.75f, r = core * (0.82f + 0.62f * climb), s = (0.40f - 0.045f * n) * grown * strength;
                _pool.Draw(Look.StoneC, at + new Vector3(Mathf.Cos(a) * r, 0.05f + FunnelHeight * climb * grown, Mathf.Sin(a) * r), Quaternion.Euler(_time * 150f + n * 80f, _time * 210f, n * 40f), new Vector3(s, s * 0.42f, s * 0.85f), 0, new Vector4(n + 3f, 1f, 0f, 1f));
            }
            for (int n = 0; n < 9; n++)
            {   // stones it carries: real ones, with their shadow
                float id = n * 0.618f % 1f, climb = 0.10f + 0.62f * id + 0.07f * Mathf.Sin(_time * 3f + n * 2f), a = _time * (7.5f - 2.5f * climb) + n * 2.4f, r = core * (0.72f + 0.62f * climb);
                _pool.Draw(Look.Pebble, at + new Vector3(Mathf.Cos(a) * r, 0.05f + FunnelHeight * climb * grown, Mathf.Sin(a) * r), Quaternion.Euler(_time * 310f + n * 50f, _time * 190f, n * 77f), Vector3.one * ((0.11f + 0.13f * (n * 0.755f % 1f)) * grown * strength), 0, new Vector4(n, 1f, 0f, 0f));
            }
            for (int n = 0; n < 9; n++)
            {   // a skirt of dust turning at its foot, low: one sees who is inside
                float id = n * 0.618f % 1f, a = _time * 5.2f + n * 0.785f, r = core * (1.02f + 0.36f * id), life = Mathf.Repeat(_time * 1.5f + id * 7f, 1f); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _motes.Put(Mote.Billow, Up(at + o * r, 0.08f + 0.24f * life), Vector3.zero, (0.42f + 0.40f * life) * Mathf.Min(1f, life * 8f) * grown * strength, 1f, Dust(0.80f * strength, 0.80f + 0.55f * id), id + Mathf.Floor(_time * 1.5f + id * 7f) * 0.31f % 1f, life);
            }
            for (int n = 0; n < 34; n++)
            {   // what it holds, turning with it
                float id = n * 0.618f % 1f, climb = Mathf.Repeat(_time * (0.35f + 0.25f * id) + id * 5f, 1f), a = _time * 7f - 2.5f * climb + n * 2.4f, r = core * (0.45f + 0.22f * id + 0.80f * climb);
                var p = at + new Vector3(Mathf.Cos(a) * r, 0.08f + FunnelHeight * grown * climb, Mathf.Sin(a) * r); var v = new Vector3(-Mathf.Sin(a), 0.15f, Mathf.Cos(a)); float seen = strength * Mathf.Clamp01(climb * 8f) * Mathf.Clamp01((1f - climb) * 5f);
                if (n % 3 == 0) { var c = LeafOf(n / 3); _motes.Put(Mote.Leaf, p, v + Vector3.up * Mathf.Sin(a * 3f), 0.24f * seen, 1f, c, id); }
                else if (n % 3 == 1) _motes.Put(Mote.Grit, p, v, (0.08f + 0.05f * id) * seen, 1f, Dust(1f, 0.6f), id);
                else if (climb < 0.35f && n % 2 == 0 && _windOf != Stuff.Fire) { var c = Dust(0.35f * seen, 1.15f); _motes.Put(Mote.Dust, p, Vector3.zero, 0.45f, 1f, c, id, climb); } // little of it: the threads and the leaves are read, not a cloud
            }
            for (int n = 0; n < 10; n++)
            {   // what it draws in, from the edge of its reach
                float id = n * 0.618f % 1f, k = Mathf.Repeat(_time * 0.55f + id, 1f), a = n * 0.628f - _time * 0.7f - k * 1.6f, r = Mathf.Lerp(pull, core, k);
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float seen = strength * grown * Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 6f);
                if (n % 2 == 0) _motes.Put(Mote.Leaf, Up(at + o * r, 0.12f + 0.1f * Mathf.Sin(_time * 9f + n)), new Vector3(o.z, 0.3f * Mathf.Sin(_time * 7f + n), -o.x) - o * 0.6f, 0.20f * seen, 1f, LeafOf(n / 2), id);
                else if (_windOf != Stuff.Fire) _motes.Put(Mote.Dust, Up(at + o * r, 0.12f), Vector3.zero, 0.5f, 1f, Dust(0.35f * seen, 1.2f), id, 0.3f);
            }
        }

        void TornadoGone(Track t)
        {
            ref var e = ref Add(Fx.WindEnd, t.P, t.D, 0.55f, t.Radius); e.Extra = t.Extra; e.Subject = t.Id; e.Data = new Vector4((float)t.Of, 0f);
        }

        void PlayWindEnd(ref Effect e)
        {
            const float Pinch = 0.12f; float shut = Smooth(0f, Pinch, e.T), k = Mathf.Clamp01((e.T - Pinch) / (e.Life - Pinch)), open = 1f - (1f - k) * (1f - k); // it closes on itself, then lets go of everything
            var of = (Stuff)(int)e.Data.x; var street = _dust; Made(of, 1f); _dust = DustOf(of, 1f);
            if (k < 0.5f) for (int n = -1; n <= 1; n += 2) _pool.Draw(Look.Funnel, e.P, Quaternion.identity, Vector3.one, n < 0 ? 3 : 6, new Vector4(_time * 1.25f + e.Subject, e.Size * (1f - 0.50f * shut + 1.6f * open), FunnelHeight * (1f + 0.30f * shut - 0.6f * open), 1f - 2f * k), new Vector4(n, 0f, 1f), _dust);
            _pool.Draw(Look.Wind, e.P, Quaternion.identity, Vector3.one, 5, new Vector4(_time * 1.25f + e.Subject, e.Size * (1f - 0.50f * shut + 1.9f * open), FunnelHeight * (1f + 0.30f * shut - 0.95f * open), 1f - k), new Vector4(0.62f, 0.25f * (1f - 0.4f * k)), _dust);
            Plain(); _dust = street;
            if (e.T >= Pinch || e.T + _dt < Pinch) return;
            TornadoLets(of, e.P, e.Size);
            Roll(e.P, 0.30f, 16, 6.4f, 1.0f, Billow(), 0.7f); Rubble(false, Up(e.P, 0.7f), Vector3.zero, 13, 5.2f, 0.17f, e.P.y); Leaves(Up(e.P, 0.9f), Vector3.up * 2f, 14); Grit(Up(e.P, 0.6f), Vector3.zero, 14, 5f, e.P.y);
            Streaks(Up(e.P, 0.5f), Vector3.zero, 16, 2.6f, 0.16f, new Color(0.86f, 0.98f, 0.94f, 1f), 0.12f); Crack(e.P, e.Size * 1.3f, 1.3f); Kick(Vector3.zero, 0.5f);
        }

        // A blow of wind: strokes going the way of the push.
        void PlayGust(ref Effect e)
        {
            float k = e.T / e.Life; var side = Side(e.D);
            if (e.T == 0f) Puffs(Up(e.P, 0.15f), e.D * 3f, 5, 0.7f, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 0.22f * e.Size, own = Mathf.Clamp01(k * 1.3f - 0.05f * (i % 3)); var p = Up(e.P + side * x + e.D * Mathf.Lerp(-0.4f, 1.5f * e.Size, 1f - (1f - own) * (1f - own)), 0.35f + 0.26f * (i % 3));
                _motes.Put(Mote.Spark, p, e.D, 0.11f * Mathf.Sin(own * 3.14f), 5f, new Color(0.80f, 0.90f, 0.86f, 0.55f), i * 0.1f);
                _motes.Put(Mote.Spark, Up(p, -0.05f), e.D, 0.11f * Mathf.Sin(own * 3.14f), 5f, new Color(_dust.x * 0.2f, _dust.y * 0.2f, _dust.z * 0.2f, 0.5f), i * 0.1f);
            }
        }

        void DrawGustShot(Track t)
        {
            var o = Up(t.P, ShotHeight); float r = Mathf.Max(0.25f, t.Radius); var side = Side(t.D);
            for (int i = 0; i < 6; i++) { float a = _time * 14f + i * 1.047f; _motes.Put(Mote.Spark, o + (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * r - t.D * (0.12f * i), t.D * 0.8f + side * -Mathf.Sin(a) + Vector3.up * Mathf.Cos(a), 0.16f, 5f, new Color(0.82f, 0.92f, 0.88f, 0.9f), i * 0.1f); }
            if (_motes.Rand() < _dt * 20f) Leaves(o, -t.D, 1);
        }
    }
}
