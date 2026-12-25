using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// What the cards do to every spell that is not the ball of fire. A card is one idea (it is cut in five, it pulls, it holds a thread...), said here once; the family lends its matter:
    /// a point of ice, a broken stroke, a drop, a slab, a thread of air, a scrap of ink (<see cref="Bit"/>, <see cref="Link"/>, <see cref="Burst"/>, <see cref="Shine"/>).
    /// No card knows a spell, no spell knows a card: a mix is the sum of its marks. The marks of the ball itself are in MagicView.Builds.cs.
    /// </summary>
    public sealed partial class MagicView
    {
        /// <summary>What a card needs to know of the thing it marks.</summary>
        struct Form
        {
            public Track T;
            public AugTag Family;
            /// <summary>Feet, way, and the axis it is wide along (zero: it is round).</summary>
            public Vector3 P, D, X;
            /// <summary>Half its width, its height, its size against the bare spell.</summary>
            public float Half, High, K;
            public int Owner, Seed;
            /// <summary>It stands where it is: what a card shows along the way is shown around it.</summary>
            public bool Still, Small;
            /// <summary>Rebounds left (-1: not a shot) and the side of the next seed (0: counted here).</summary>
            public int Bounces, Sow;
            public Vector3 Middle => new Vector3(P.x, P.y + High * 0.5f, P.z);
        }

        static readonly int Splits = BitOf("AUG_PROJ_SPLIT"), Bounces_ = BitOf("AUG_PROJ_BOUNCE"), Forks = BitOf("AUG_PROJ_MULTI"), Echoes = BitOf("AUG_PRISM_ECHO"), Seeks = BitOf("AUG_PROJ_SEEK"),
            Returns = BitOf("AUG_PROJ_BOOMERANG"), Heavies = BitOf("AUG_PROJ_BIG"), Rolls = BitOf("AUG_PROJ_AVALANCHE"), Sows = BitOf("AUG_PROJ_SOW");

        int _forms, _formsNow;

        /// <summary>Once, when it is first seen. <paramref name="size"/> = drawn width against the one of the bare spell: under 0.75 it was born from another one.</summary>
        void ReadCards(Track t, int owner, Carrier carrier, ulong lineage, float size, bool child)
        {
            ref var b = ref t.Build; var trace = b.Trace;
            b = new Build { Trace = trace, Known = t.Radius, Nose = t.D, Base = size, Child = child || size < 0.75f, Bounces = -1, Last = -1f };
            t.Owner = owner;
            var cards = Carriers.IsSpell(carrier) ? _world.GetPlayer(owner)?.Kit?.Loadout(carrier)?.Instances : null;
            if (cards == null) return;
            for (int i = 0; i < cards.Count; i++)
            {
                bool acted = (cards[i].Bit & lineage) != 0 || lineage == 0 && b.Child; // a state that does not carry its lineage yet: its size says it
                for (int m = 0; m < Marks.Length; m++)
                    if (cards[i].Definition != null && cards[i].Definition.id == Marks[m].Card && !(Marks[m].Promise && acted)) b.Marks |= 1 << m;
            }
        }

        /// <summary>Width of the bare spell of this carrier (its radius), to know how big this one is.</summary>
        float Bare(int owner, Carrier carrier, float otherwise)
        {
            var spell = Carriers.IsSpell(carrier) ? _world.GetPlayer(owner)?.Kit?.Spell(Carriers.SpellSlot(carrier)) : null;
            return spell != null && spell.radius > 0.01f ? spell.radius : otherwise;
        }

        /// <summary>A screen already full: what is born from a cast is drawn with fewer pieces.</summary>
        bool Crowded => _forms > 10;

        // ---- the matter of each family ----

        static readonly Color WindPale = new Color(0.82f, 0.92f, 0.88f, 0.80f), WaterPale = new Color(0.70f, 0.97f, 0.90f, 0.95f), InkViolet = new Color(0.075f, 0.045f, 0.16f, 0.90f);

        /// <summary>One piece of the matter, pointing along <paramref name="d"/>. For this image only.</summary>
        void Bit(in Form f, Vector3 p, Vector3 d, float size, int seed)
        {
            if (size < 0.03f) return;
            var a = f.Family; size *= (a & AugTag.WATER) != 0 ? 1.40f : (a & (AugTag.STONE | AugTag.WIND)) != 0 ? 1.35f : (a & AugTag.FROST) != 0 ? 1.25f : 1.15f; // what is soft or the colour of the street needs more of itself to be seen
            if ((a & AugTag.FROST) != 0) Tusk(p - d * (size * 0.45f), p + d * (size * 0.65f), size * 0.46f, seed);
            else if ((a & AugTag.SHOCK) != 0) Spike(p - d * (size * 0.5f), d, size * 1.25f, size * 0.30f, 1f);
            else if ((a & AugTag.WATER) != 0) { _motes.Put(Mote.WaterDrop, p, d, size * 0.62f, 1.5f, WaterPale, seed * 0.13f); _motes.Put(Mote.WaterDrop, p - d * (size * 0.40f), d, size * 0.34f, 1.6f, DropColor, seed * 0.17f); }
            else if ((a & AugTag.STONE) != 0) _pool.Draw(size > 0.30f ? Look.StoneA + Mathf.Abs(seed) % 3 : Look.Pebble, Up(p, -0.3f * size), Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d : Vector3.forward) * Quaternion.Euler(seed * 40f, seed * 67f, 14f), new Vector3(size * 0.85f, size * 0.62f, size * 0.9f), 0, new Vector4(Mathf.Abs(seed) % 23, 1f, 0f, size > 0.30f ? 1f : 0f));
            else if ((a & AugTag.WIND) != 0)
            {
                _motes.Put(Mote.Spark, p, d, Mathf.Min(0.24f, size * 0.32f), 5f, WindPale, seed * 0.1f);
                if (seed % 3 == 0) _motes.Put(Mote.Leaf, Up(p, 0.05f), d + Vector3.up * Mathf.Sin(_time * 9f + seed), Mathf.Min(0.34f, size * 0.55f), 1f, LeafColor(seed), seed * 0.2f);
            }
            else if ((a & AugTag.SHADOW) != 0) _motes.Put(Mote.InkDrop, p, d, size * 0.72f, 1.9f, InkViolet, seed * 0.13f); // one flat scrap, no rim
            else _motes.Put(Mote.FireDrop, p, d, size * 0.75f, 1.9f, Ember, seed * 0.1f, 0.12f);
        }

        /// <summary>What holds two places together. <paramref name="worn"/> 0-1: it comes undone from its start.</summary>
        void Link(in Form f, Vector3 a, Vector3 b, float thick, float worn, int seed)
        {
            var way = b - a; float l = way.magnitude; if (l < 0.25f || worn >= 0.98f) return;
            var d = way / l; var side = Side(Planar(d)); var kind = f.Family; int n = Mathf.Clamp(Mathf.CeilToInt(l / 0.42f), 2, f.Small ? 6 : 13);
            if ((kind & AugTag.SHOCK) != 0)
            {
                float beat = Beat(15f); _strokes.Open(); n = Mathf.Clamp(Mathf.CeilToInt(l / 0.30f), 3, 24);
                for (int i = 0; i <= n; i++) { float u = i / (float)n, hold = Mathf.Min(1f, 5f * Mathf.Min(u, 1f - u)); _strokes.To(a + way * u + (side * ((i % 2 == 0 ? 1f : -1f) * (0.05f + 0.10f * Chance(seed + i * 3.1f + beat))) + Vector3.up * (0.10f * (Chance(seed + i * 7.3f + beat) - 0.5f))) * hold, thick * (0.20f + 0.16f * Chance(seed + i * 5f))); }
                _strokes.Lay(_strokes.Length * worn, _strokes.Length, 1f, 1f, 0.2f, 0.15f); return;
            }
            if ((kind & AugTag.SHADOW) != 0)
            {   // on the ground, like any shadow
                var mid = (a + b) * 0.5f; mid.y = f.P.y + Floor; float flat = Planar2(way).magnitude * (1f - worn);
                if (flat > 0.2f) _pool.Draw(Look.Shade, mid + d * (l * 0.5f * worn), Along(Planar(way)), new Vector3(0.62f * thick + 0.12f, 1f, flat), 0, new Vector4(0.24f, 0.16f, 0.44f, 0.85f), new Vector4(4f, 0f, seed % 13));
            }
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n; if (u < worn) continue;
                var p = a + way * u; float s = thick * (0.75f + 0.45f * Chance(seed + i * 2.7f)), wave = Mathf.Sin(u * l * 2.6f - _time * 13f + seed);
                if ((kind & AugTag.FROST) != 0) { var foot = p; foot.y = Mathf.Lerp(f.P.y, p.y, 0.15f); Tusk(foot + side * (0.10f * (i % 2 == 0 ? 1f : -1f)), foot + (Vector3.up * 0.8f + d * 0.65f + side * (i % 2 == 0 ? 0.35f : -0.35f)) * (0.62f * s), 0.30f * s, seed + i); }
                else if ((kind & AugTag.WATER) != 0) Bit(in f, p - Vector3.up * (0.5f * u * (1f - u)) + side * (0.09f * wave), d + side * (0.5f * wave), 0.72f * s * (0.8f + 0.3f * wave), seed + i);
                else if ((kind & AugTag.STONE) != 0) { p.y = f.P.y + 0.08f + 0.16f * Mathf.Max(0f, wave); Bit(in f, p + side * (0.12f * (Chance(seed + i) - 0.5f)), d, 0.28f * s, seed + i); }
                else if ((kind & AugTag.WIND) != 0) Bit(in f, p + side * (0.22f * wave) + Vector3.up * (0.12f * Mathf.Cos(u * 9f - _time * 9f)), d + side * (0.6f * Mathf.Cos(u * l * 2.6f - _time * 13f + seed)), 0.40f * s, seed + i);
                else if ((kind & AugTag.SHADOW) != 0) { if (i % 2 == 0) { p.y = f.P.y + 0.12f; Bit(in f, p + side * (0.10f * wave), d, 0.24f * s, seed + i); } }
                else Bit(in f, p, d, 0.30f * s, seed + i);
            }
            if ((kind & AugTag.STONE) != 0) { var mid = (a + b) * 0.5f; mid.y = f.P.y + Floor; _pool.Draw(Look.Shade, mid, Along(Planar(way)), new Vector3(0.55f * thick, 1f, Planar2(way).magnitude), 0, new Vector4(0.34f, 0.29f, 0.36f, 0.75f * (1f - worn)), new Vector4(3f, 1f, seed % 13, 0.4f)); }
        }

        /// <summary>The matter thrown out at once.</summary>
        void Burst(in Form f, Vector3 p, Vector3 d, float size) => Burst(f.Family, p, d, size, f.P.y);

        void Burst(AugTag a, Vector3 p, Vector3 d, float size, float floor)
        {
            int n = Mathf.RoundToInt(9f * Mathf.Clamp(size, 0.4f, 1.6f)); var foot = new Vector3(p.x, floor, p.z);
            if ((a & AugTag.FROST) != 0) { Rubble(true, p, d * 0.6f, n, 3.6f * size + 0.8f, 0.14f * size + 0.03f, floor); Chips(p, d * 1.6f, n, 0.14f); Streaks(p, d * 0.5f, n, 0.9f * size, 0.12f, new Color(0.55f, 0.86f, 1f, 0.95f), 0.6f); Add(Fx.Frost, foot, Vector3.zero, 1.3f, 0.8f * size); }
            else if ((a & AugTag.SHOCK) != 0) { ref var e = ref Add(Fx.Turn, foot, d.sqrMagnitude > 0.01f ? d : Vector3.forward, 0.6f, 0.8f * size); e.Data = new Vector4(-e.D.x, 0f, -e.D.z, 0f); Crack(foot, 0.8f * size, 1.2f, HotCrack, 0.4f); }
            else if ((a & AugTag.WATER) != 0) { Splashes(foot, 0.45f * size, 1.1f * size, 0.5f); Drops(p, d * 2f, n + 3, 3.4f * size + 0.6f, floor); Blow(p, d * 1.6f + Vector3.up * 0.6f, 3, 0.5f * size + 0.1f, Spray, 0.45f); }
            else if ((a & AugTag.STONE) != 0) { Rubble(false, p, d * 0.6f, n, 3.6f * size + 0.6f, 0.17f * size + 0.03f, floor); Roll(foot, 0.25f * size, n, 3.2f * size + 0.6f, 0.65f * size + 0.1f, Billow(), 0.6f); Crack(foot, 0.9f * size, 1.4f); }
            else if ((a & AugTag.WIND) != 0) { ref var g = ref Add(Fx.Gust, foot, d.sqrMagnitude > 0.01f ? d : Vector3.forward, 0.4f, 1.1f * size); g.Extra = 0f; Leaves(p, d * 3f, n / 2 + 2); Roll(foot, 0.25f, n, 3.6f * size + 0.4f, 0.6f * size + 0.1f, Billow(0.6f), 0.5f); }
            else if ((a & AugTag.SHADOW) != 0) { InkBurst(p, d, n + 5, floor); Splashes(foot, 0.35f * size, 0.75f * size, 0.45f, true); Blot(foot, 0.55f * size, 1.3f); Streaks(p, d * 0.5f, n, 0.8f * size, 0.12f, InkFlash, 0.5f); }
            else for (int i = 0; i < n + 5; i++) _motes.Emit(Mote.FireDrop, p, _motes.Around(1f) * (3.2f * size + 1f) + d * 1.5f, 0.15f * size + 0.04f, _motes.Rand(0.18f, 0.40f), Ember, 2.3f, 3f, 2.5f);
        }

        /// <summary>Its light on the stones. Stone gives none, wind hardly any: the street only darkens under them.</summary>
        void Shine(in Form f, Vector3 foot, float reach, float force)
        {
            var a = f.Family; if (force <= 0.02f || f.Small && _forms > 18) return;
            if ((a & AugTag.FIRE) != 0) { FireGlow(foot, reach, force); return; }
            if ((a & (AugTag.STONE | AugTag.WIND)) != 0) { _pool.Draw(Look.Shade, Up(foot, Floor), Quaternion.identity, Flat(reach * 1.7f), 0, new Vector4(0.42f, 0.37f, 0.46f, Mathf.Min(0.85f, 0.7f * force)), new Vector4(0f, 0f, 0f, 0.8f)); return; }
            var c = (a & AugTag.FROST) != 0 ? IceLight : (a & AugTag.SHOCK) != 0 ? LineLight : (a & AugTag.WATER) != 0 ? WaterLight : InkLight;
            _pool.Draw(Look.Light, Up(foot, Floor), Quaternion.identity, Flat(reach * 2f), 0, c * (force * (FeelOptions.ReducedFlashes ? 0.5f : 1f)), new Vector4(reach, 0f));
        }

        // ---- the cards ----

        /// <summary>Every mark of the cards of this thing. After the thing itself is drawn.</summary>
        void Wear(ref Form f)
        {
            _formsNow++;
            var t = f.T; ref var s = ref t.Build; int m = s.Marks;
            f.Small |= s.Child || Crowded; f.Seed = t.Id; f.Owner = t.Owner;
            float step = Planar2(f.P - s.Fall).magnitude; if (t.Age <= 0f || step > 3f) step = 0f;
            s.Fall = f.P; s.Walked += f.Still ? _dt * 2.5f : step; s.Turn += _dt * 5f;
            if (_forms > 10) m = Told(m, t.Id, _forms > 18 ? 1 : 2); // a crowd: each one tells one of its cards, all of them together tell the build
            if (m != 0)
            {
                if ((m & Splits) != 0) WearFive(in f);
                if ((m & Hollow) != 0) WearHollow(in f);
                if ((m & Bounces_) != 0) WearBounce(in f);
                if ((m & Forks) != 0) WearFork(in f);
                if ((m & Seeks) != 0) WearSeek(in f);
                if ((m & Returns) != 0) WearCrescent(in f);
                if ((m & Heavies) != 0) WearHeavy(in f, step);
                if ((m & Rolls) != 0) WearRoll(in f, step);
                if ((m & Sows) != 0) WearSow(in f, step);
                if ((m & Orbit) != 0) WearOrbit(in f);
                if ((m & Leashed) != 0) WearLeash(in f);
                if ((m & Rain) != 0) WearRain(in f);
                if ((m & Fuse) != 0) WearFuse(in f);
            }
            s.Known = f.K;
        }

        static int Told(int marks, int id, int most)
        {
            int count = 0; for (int m = marks; m != 0; m &= m - 1) count++;
            if (count <= most) return marks;
            int kept = 0, first = Mathf.Abs(id) % count, at = 0;
            for (int m = marks; m != 0; m &= m - 1, at++) if ((at - first + count) % count < most) kept |= m & -m;
            return kept;
        }

        // Division: it is already in five, held together, and they pull apart.
        void WearFive(in Form f)
        {
            float pull = 0.5f + 0.5f * Mathf.Sin(f.T.Age * 9f), size = (f.Small ? 0.46f : 0.76f) * Mathf.Clamp(f.K, 0.5f, 1.6f);
            for (int i = 0; i < 5; i++)
            {
                if (f.X != Vector3.zero)
                {   // five heads along its crest
                    float u = (i - 2) * 0.42f * (1f + 0.10f * pull); var up = (Vector3.up + f.X * (0.5f * u) + f.D * 0.2f).normalized;
                    Bit(in f, Up(f.P, f.High + size * (0.18f + 0.14f * pull)) + f.X * (u * f.Half), up, size, f.Seed + i);
                    continue;
                }
                float a = i * 1.2566f + f.T.Build.Turn * 0.35f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bool ink = (f.Family & AugTag.SHADOW) != 0; // ink lies on the ground, in five thin scraps: standing up it would make a flower
                Bit(in f, Up(f.P, ink ? 0.10f : Mathf.Min(0.75f, f.High * 0.45f)) + o * (f.Half + (ink ? 0.45f : 0.20f) + 0.16f * pull), ink ? o : (o + Vector3.up * 0.55f).normalized, ink ? size * 0.65f : size, f.Seed + i);
            }
        }

        // Charge creuse: it draws everything in, faster and faster. The street goes dark under it, then beats.
        void WearHollow(in Form f)
        {
            float age = Mathf.Repeat(f.T.Age, 2.4f), beat = 0.5f + 0.5f * Mathf.Sin(age * 14f + age * age * 9f), reach = Mathf.Min(2.0f, 0.8f + 0.7f * f.Half); beat *= beat; int n = f.Small ? 4 : 9;
            if ((f.Family & AugTag.FIRE) == 0) _hollows[Mathf.Abs(f.T.Id) % _hollows.Length] = (f.P, f.Family, _time); // fire keeps the explosion of the ball
            var wide = f.X != Vector3.zero; var look = wide ? Along(f.X) : Quaternion.identity;
            _pool.Draw(Look.Shade, Up(f.P, Floor), look, wide ? new Vector3(1.9f, 1f, f.Half * 2f + 1.2f) : Flat(reach * 2f), 0, new Vector4(0.20f, 0.17f, 0.24f, 0.50f + 0.35f * (1f - beat)), new Vector4(0f, 0f, 0f, 0.85f));
            Shine(in f, f.P, reach * 0.9f, 1.5f * beat * ((f.Family & (AugTag.STONE | AugTag.WIND)) != 0 ? 0f : 1f));
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Repeat(f.T.Age * (1.5f + 0.5f * Chance(i)) + i * 0.618f, 1f), a = i * 2.4f + f.Seed, r = Mathf.Lerp(reach + 0.35f, 0.25f, u * u); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var from = wide ? f.X * (f.Half * (((i + 0.5f) / n) * 2f - 1f)) : Vector3.zero; if (wide) o = f.D * (i % 2 == 0 ? 1f : -1f);
                Bit(in f, Up(f.P + from + o * r, 0.10f + f.High * 0.35f * u), -o + Vector3.up * 0.25f, 0.50f * Mathf.Min(1f, u * 5f) * (1f - 0.55f * u), f.Seed + i);
            }
            if (!f.Small && _motes.Rand() < _dt * 14f) { var o = Planar(_motes.Around(0f)); _motes.Emit(Mote.Billow, Up(f.P, 0.1f) + o * reach, -o * 3.4f, 0.42f, 0.34f, Billow(0.5f), 0f, 0f, 1f, -1000f, 0.5f); }
        }

        readonly (Vector3 At, AugTag Family, float When)[] _hollows = new (Vector3, AugTag, float)[64];

        /// <summary>The explosion event has no family: it is the one of the hollow charge that was just here. None: the ball of fire, or a weapon.</summary>
        AugTag HollowOf(Vector3 p)
        {
            var found = AugTag.None; float best = 2.6f * 2.6f;
            for (int i = 0; i < _hollows.Length; i++)
            {
                ref var h = ref _hollows[i]; if (h.Family == AugTag.None || _time - h.When > 0.20f || _time < h.When) continue;
                float far = Planar2(h.At - p).sqrMagnitude; if (far < best) { best = far; found = h.Family; }
            }
            return found;
        }

        /// <summary>The hollow charge goes off in the matter of its spell. The ring that opens stops at the exact radius of the damage.</summary>
        void HollowBurst(Vector3 p, float r, AugTag a)
        {
            ref var e = ref Add(Fx.HollowBlast, p, Vector3.zero, 1.2f, r); e.Tags = a;
            Burst(a, Up(p, 0.4f), Vector3.zero, Mathf.Clamp(r * 0.75f, 0.7f, 1.6f), p.y); Crack(p, r * 0.85f, 1.5f, Heat(a), 0.4f);
            var c = Heat(a); if (c != default) Sweep(p, Vector3.zero, c * 1.3f, r, 0.24f);
            if (!Crowded) Roll(p, r * 0.5f, 7, r * 1.4f, r * 0.30f, Billow(0.6f), 0.45f); Kick(Vector3.zero, 0.5f);
        }

        void PlayHollowBurst(ref Effect e)
        {
            float t = e.T, r = e.Size, open = 1f - Mathf.Exp(-(t + 0.01f) / 0.05f), gone = Smooth(0.14f, 0.42f, t); int n = Crowded ? 6 : 12;
            _pool.Draw(Look.Shade, Up(e.P, Floor), Quaternion.identity, Flat(r * 2f), 0, new Vector4(0.30f, 0.26f, 0.34f, 0.8f * (1f - Smooth(0.5f, 1f, t / e.Life))), new Vector4(3f, 1f, e.Seed % 31f, 0.45f));
            if (gone >= 1f) return;
            var f = new Form { Family = e.Tags, P = e.P, D = Vector3.forward, High = 0.9f, K = 1f, Half = r, Seed = e.Seed };
            Shine(in f, e.P, r * 1.2f, 1.3f * (1f - gone) * ((e.Tags & (AugTag.STONE | AugTag.WIND)) != 0 ? 0f : 1f));
            for (int i = 0; i < n; i++)
            {
                float a = 6.283f * i / n + e.Seed, big = (i % 2 == 0 ? 0.62f : 0.38f) * Mathf.Clamp(r * 0.7f, 0.6f, 1.3f) * (1f - gone); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Bit(in f, Up(e.P, 0.18f + 0.30f * (1f - open) + (i % 2) * 0.1f) + o * Mathf.Max(0.1f, r * open - big * 0.65f), (o + Vector3.up * 0.25f).normalized, big, i);
            }
        }

        // Ricochet: what it loses goes off in hops; and each time it strikes a wall the wall gives its matter back.
        void WearBounce(in Form f)
        {
            ref var s = ref f.T.Build; int n = f.Small ? 4 : 7; float hop = 1.7f;
            if (f.Bounces >= 0) { if (s.Bounces >= 0 && f.Bounces < s.Bounces) { Burst(in f, Up(f.P, 0.4f) - f.D * 0.3f, f.D, 1.15f * f.K); Shine(in f, f.P, 2.4f, 1.6f); Kick(f.D, 0.4f); } s.Bounces = f.Bounces; }
            for (int i = 0; i < n; i++)
            {
                float left = 1f - i / (float)n, along = 0.25f + i * 0.36f, arc = Mathf.Abs(Mathf.Sin((s.Walked - along) * Mathf.PI / hop)), slope = Mathf.Cos((s.Walked - along) * Mathf.PI / hop) * Mathf.Sign(Mathf.Sin((s.Walked - along) * Mathf.PI / hop));
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 p, d;
                    if (f.Still) { float a = s.Walked * 1.1f + i * 0.32f + (k > 0 ? 0f : Mathf.PI); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); p = f.P + (f.X != Vector3.zero ? f.X * (o.x * (f.Half + 0.35f)) + f.D * (o.z * 0.65f) : o * (f.Half + 0.45f)); d = new Vector3(o.z, 0f, -o.x); }
                    else { p = f.P - f.D * along + Side(f.D) * (k * (Mathf.Min(f.Half, 1.4f) * 0.8f + 0.18f)); d = f.D; }
                    Bit(in f, Up(p, 0.08f + 1.15f * arc), d + Vector3.up * (0.9f * slope), (0.18f + 0.36f * left) * Mathf.Clamp(f.K, 0.6f, 1.3f), f.Seed + i);
                    if (arc < 0.16f && i < 3) Shine(in f, p, 0.45f, 0.7f * left);
                }
            }
        }

        // Fourche: all of them still hold to the place they left from.
        void WearFork(in Form f)
        {
            float worn = Smooth(0.30f, 0.95f, f.T.Age); if (worn >= 1f || f.T.Build.Child || f.T.Kind == Thing.Line) return;
            var owner = _world.GetPlayer(f.Owner); var root = f.Still && owner != null ? owner.Position : f.T.Start - f.D * 0.3f;
            if (Planar2(root - f.P).sqrMagnitude > 90f) return;
            Link(in f, Up(root, 0.25f), Up(f.P, 0.25f) - Planar(f.P - root) * Mathf.Min(0.5f, f.Half), 1.15f, worn, f.Seed);
        }

        // Tête chercheuse: it reaches for the nearest one; without anyone it looks left and right.
        void WearSeek(in Form f)
        {
            ref var s = ref f.T.Build; var want = Quaternion.AngleAxis(40f * Mathf.Sin(f.T.Age * 7f), Vector3.up) * f.D; float best = 81f; s.Found = false;
            var players = _world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == f.Owner || players[i].State != PlayerLifeState.Alive) continue;
                var to = Planar2(players[i].Position - f.P); float far = to.sqrMagnitude;
                if (far > best || far < 0.2f || !f.Still && Vector3.Dot(to, f.D) < 0f) continue;
                best = far; want = to / Mathf.Sqrt(far); s.Found = true;
            }
            s.Nose = Planar(Vector3.Slerp(s.Nose, want, 1f - Mathf.Exp(-_dt * 16f)));
            float from = f.X != Vector3.zero ? 0.35f : Mathf.Min(0.6f, f.Half), reach = Mathf.Min((s.Found ? 1.9f : 1.2f) * Mathf.Clamp(f.K, 0.6f, 1.4f), Mathf.Sqrt(best) - 0.4f), beat = 0.85f + 0.15f * Mathf.Sin(_time * 22f);
            if (reach < 0.3f) return;
            Vector3 a = Up(f.P, 0.30f) + s.Nose * from, tip = a + s.Nose * reach;
            Link(in f, a, tip, 0.95f, 0f, f.Seed + 3);
            Bit(in f, tip, (s.Nose + Vector3.up * 0.12f).normalized, (s.Found ? 0.86f : 0.56f) * beat, f.Seed); // its point
            if (s.Found) Shine(in f, tip, 0.8f, 0.8f * beat);
        }

        // Boomerang: a crescent. Round things carry it spinning flat, wide ones bend their two ends back.
        void WearCrescent(in Form f)
        {
            ref var s = ref f.T.Build; int n = f.Small ? 5 : 9; float big = Mathf.Clamp(f.K, 0.6f, 1.5f);
            if (f.X != Vector3.zero)
            {
                for (int k = -1; k <= 1; k += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 0.35f + i * 0.42f; var hook = f.X * (k * Mathf.Sin(a) * 0.95f) - f.D * ((1f - Mathf.Cos(a)) * 1.25f); var d = f.X * (k * Mathf.Cos(a)) - f.D * Mathf.Sin(a);
                        Bit(in f, Up(f.P, Mathf.Max(0.22f, f.High * (0.55f - 0.12f * i))) + f.X * (k * (f.Half - 0.15f)) + hook, d, (0.80f - 0.14f * i) * big, f.Seed + i + k + 2);
                    }
                return;
            }
            float spin = s.Turn * 1.9f, r = f.Half + 0.38f * big;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), a = spin + (u - 0.5f) * 3.5f, fat = Mathf.Sin(u * Mathf.PI); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Bit(in f, Up(f.P, Mathf.Min(0.6f, 0.2f + f.High * 0.3f)) + o * r, new Vector3(-o.z, 0.08f, o.x), (0.22f + 0.52f * fat) * big, f.Seed + i);
            }
        }

        // Gros calibre: the street bends under it.
        void WearHeavy(in Form f, float step)
        {
            ref var s = ref f.T.Build; var side = Side(f.D);
            _pool.Draw(Look.Shade, Up(f.P, Floor), f.X != Vector3.zero ? Along(f.X) : Quaternion.identity, new Vector3(f.X != Vector3.zero ? 1.7f : f.Half * 3.2f + 0.8f, 1f, f.Half * 2f + 1.2f), 0, new Vector4(0.34f, 0.29f, 0.38f, 0.75f), new Vector4(0f, 0f, 0f, 0.8f));
            if (f.Small) return;
            if (f.Still && f.T.Kind != Thing.Line)
                for (int i = 0; i < 9; i++)
                {   // the paving has given way under it: its slabs stand up all around
                    float a = i * 0.698f + 0.3f, grow = Smooth(0f, 0.12f, f.T.Age - 0.02f); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var at = f.X != Vector3.zero ? f.X * (o.x * (f.Half + 0.30f)) + f.D * (o.z * 0.85f) : o * (f.Half + 0.40f); var way = at.sqrMagnitude > 0.01f ? at.normalized : o;
                    _pool.Draw(Look.StoneA + i % 3, Up(f.P + at, -0.12f), Along(way) * Quaternion.Euler(-34f * grow - 8f * Chance(i), 0f, 8f * (Chance(i * 3f) - 0.5f)), new Vector3(0.50f, 0.24f, 0.46f) * (0.8f + 0.5f * Chance(i * 7f)), 0, new Vector4(i * 5 % 23, 1f, 0f, 1f));
                }
            if (f.T.Age <= 0f || step > 0f && Mathf.FloorToInt(s.Walked / 1.1f) != Mathf.FloorToInt((s.Walked - step) / 1.1f))
            {
                Crack(f.P, Mathf.Clamp(f.Half + 0.6f, 0.8f, 1.8f), 1.3f, (f.Family & AugTag.SHOCK) != 0 ? HotCrack : (f.Family & AugTag.FROST) != 0 ? IceLight : default, 0.35f);
                for (int k = -1; k <= 1; k += 2) Rubble(false, Up(f.P, 0.05f) + side * (k * Mathf.Min(1.2f, f.Half)), side * (k * 0.7f), 3, 3.4f, 0.16f, f.P.y);
                Roll(f.P, Mathf.Min(1f, f.Half), 5, 2.8f, 0.7f, Billow(0.6f), 0.55f);
            }
        }

        // Avalanche: it takes the street with it, more and more of it, and leaves a furrow.
        void WearRoll(in Form f, float step)
        {
            ref var s = ref f.T.Build; int n = Mathf.Min(f.Small ? 6 : 18, 4 + (int)(s.Walked * 2.6f)); var side = f.X != Vector3.zero ? f.X : Side(f.D); float wide = Mathf.Max(0.35f, f.Half);
            for (int i = 0; i < n; i++)
            {
                float u = ((i * 0.618f) % 1f) * 2f - 1f, a = s.Walked * 3.4f + i * 2.1f, r = 0.24f + 0.16f * Chance(i * 3f), big = (0.15f + 0.20f * Chance(i * 7f)) * Mathf.Clamp(f.K, 0.6f, 1.3f); // rolling in front of it
                var p = f.P + side * (u * wide) + f.D * (0.30f + 0.28f * Mathf.Cos(a)) + Vector3.up * (0.14f + r * (0.55f + 0.55f * Mathf.Sin(-a)) + ((f.Family & AugTag.WATER) != 0 && i % 2 == 0 ? 0.75f * f.High : 0f)); // water carries them up to its crest

                if (i % 3 == 2) Bit(in f, p, (f.D * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a)).normalized, big * 1.5f, f.Seed + i);
                else _pool.Draw(big > 0.27f ? Look.StoneC : Look.Pebble, p, Quaternion.AngleAxis(a * 57f, side) * Quaternion.Euler(i * 71f, i * 133f, 0f), Vector3.one * big, 0, new Vector4(i % 23, 1f, 0f, big > 0.27f ? 1f : 0f));
            }
            if (f.Still) return;
            float long_ = Mathf.Min(s.Walked, 3.6f);
            if (long_ > 0.4f) _pool.Draw(Look.Shade, Up(f.P - f.D * (long_ * 0.5f), Floor), Along(f.D), new Vector3(wide * 1.7f, 1f, long_), 0, new Vector4(0.30f, 0.25f, 0.30f, 0.75f), new Vector4(3f, 1f, f.Seed % 17, 0.4f));
            if (_motes.Rand() < _dt * (f.Small ? 7f : 26f)) _motes.Emit(Mote.Billow, Up(f.P, 0.15f) + side * (_motes.Rand(-1f, 1f) * wide), f.D * 2.2f + Vector3.up * 0.7f, _motes.Rand(0.35f, 0.65f), 0.5f, Billow(0.65f), 0f, 0f, 2.5f, -1000f, 1.8f);
        }

        // Semis: one swells on a side, comes off, and the next swells on the other.
        void WearSow(in Form f, float step)
        {
            ref var s = ref f.T.Build; float u = Mathf.Repeat(s.Walked / 2f, 1f); int count = f.Sow > 0 ? f.Sow - 1 : Mathf.FloorToInt(s.Walked / 2f); float side = (count & 1) == 0 ? 1f : -1f; var across = f.X != Vector3.zero ? f.X : Side(f.D); float big = Mathf.Clamp(f.K, 0.6f, 1.4f);
            for (int k = 0; k < 2; k++)
            {
                float grown = k == 0 ? 0.35f + 0.65f * u : 0.35f * u; if (grown < 0.1f) continue;
                var at = Up(f.P, Mathf.Max(0.32f, f.High * 0.4f)) + across * ((k == 0 ? side : -side) * (f.Half + 0.12f + 0.32f * grown));
                for (int i = 0; i < 3; i++) { float a = i * 2.094f + f.T.Age * 5f; Bit(in f, at + (f.D * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * (0.15f * grown), (across * ((k == 0 ? side : -side) * 0.8f) + f.D * (0.6f * Mathf.Cos(a)) + Vector3.up * (0.4f + 0.5f * Mathf.Sin(a))).normalized, 0.86f * grown * big, f.Seed + i); }
                if (k == 0) Shine(in f, at, 0.7f, 0.8f * grown);
            }
            if (u < 0.1f && s.Walked > 1.9f && Mathf.Repeat((s.Walked - Mathf.Max(step, f.Still ? _dt * 2.5f : 0f)) / 2f, 1f) > 0.5f) Burst(in f, Up(f.P, 0.35f) - across * (side * (f.Half + 0.4f)), -across * side, 0.5f); // it has just come off, on the side before
        }

        // Satellites: two of them go round it, each with its tail.
        void WearOrbit(in Form f)
        {
            ref var s = ref f.T.Build; int tail = f.Small ? 2 : 5; float big = Mathf.Clamp(f.K, 0.6f, 1.4f), r = f.Half + 0.45f * big;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < tail; i++)
                {
                    float a = s.Turn * 1.15f + k * Mathf.PI - i * 0.24f, left = 1f - i / (float)tail; Vector3 x = f.X != Vector3.zero ? f.X * r : Vector3.right * r, y = f.X != Vector3.zero ? f.D * 0.8f : Vector3.forward * r;
                    var way = (y * Mathf.Cos(a) - x * Mathf.Sin(a)).normalized;
                    Bit(in f, Up(f.P, 0.35f + 0.22f * Mathf.Sin(a + k * 1.6f) + 0.2f * f.High) + x * Mathf.Cos(a) + y * Mathf.Sin(a), way, (i == 0 ? 0.88f : 0.46f * left) * big, f.Seed + i + k * 5);
                }
        }

        // Laisse: a thread from the hand.
        void WearLeash(in Form f)
        {
            var owner = _world.GetPlayer(f.Owner); if (owner == null || owner.State != PlayerLifeState.Alive || f.T.Build.Child) return;
            var hand = Up(owner.Position, 0.9f); var to = Up(f.P, Mathf.Min(0.6f, f.High * 0.5f)); var way = Planar(to - hand); float far = Planar2(to - hand).magnitude; if (far < 0.9f) return;
            Link(in f, hand + way * 0.35f, to - way * Mathf.Min(0.5f, f.X != Vector3.zero ? 0.3f : f.Half), 1.20f, 0f, f.Seed + 7);
        }

        // Pluie: the same matter comes down around it.
        void WearRain(in Form f)
        {
            int n = f.Small ? 3 : 7; float reach = f.Half + 0.70f;
            for (int i = 0; i < n; i++)
            {
                float run = f.T.Age * (1.7f + 0.5f * Chance(i * 3f)) + i * 0.37f, u = Mathf.Repeat(run, 1f), a = Mathf.Floor(run) * 2.4f + i * 2.1f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (reach * (0.45f + 0.55f * Chance(a)));
                if (f.X != Vector3.zero) o = f.X * (Mathf.Cos(a) * f.Half) + f.D * (0.6f * Mathf.Sin(a));
                var foot = f.P + o; float r = 0.34f * u;
                if (!f.Small) _pool.Draw(Look.Shade, Up(foot, Floor), Quaternion.identity, Flat(r * 2f), 0, new Vector4(0.36f, 0.32f, 0.44f, 0.7f * u), new Vector4(0f, 0f, 0f, 0.7f));
                Bit(in f, Up(foot, 0.1f + 3.4f * (1f - u * u)), Vector3.down, (f.Small ? 0.45f : 0.66f) * Mathf.Min(1f, 4f * u), f.Seed + i);
                if (u > 0.93f && _motes.Rand() < _dt * 30f) Shine(in f, foot, 0.6f, 1f);
            }
        }

        // Fusion: two cores going round each other, what is around is wound into them; it reaches for the nearest of its own.
        void WearFuse(in Form f)
        {
            ref var s = ref f.T.Build; float w = s.Turn * 1.3f, big = Mathf.Clamp(f.K, 0.6f, 1.6f), deep = 0.34f * big; int n = f.Small ? 3 : 7; var across = f.X != Vector3.zero ? f.X : Side(f.D);
            var core = Up(f.P, f.X != Vector3.zero ? f.High + 0.45f * big : Mathf.Max(0.35f, f.High * 0.55f)); // over a crest: inside, nobody would see it
            for (int k = -1; k <= 1; k += 2) Bit(in f, core + (across * Mathf.Cos(w) + (f.D * 0.6f + Vector3.up * 0.7f) * Mathf.Sin(w)) * (k * deep), (-across * Mathf.Sin(w) + Vector3.up * Mathf.Cos(w)) * k, 0.98f * big, f.Seed + k + 1);
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Repeat(f.T.Age * 1.4f + i / (float)n, 1f), a = i * 6.283f / n + u * 4f, r = Mathf.Lerp(f.Half + 0.7f, 0.25f, u); var o = across * Mathf.Cos(a) + f.D * Mathf.Sin(a);
                Bit(in f, core + o * r, f.D * Mathf.Cos(a) - across * Mathf.Sin(a) - o * 0.6f, 0.48f * Mathf.Min(1f, 4f * u) * (1f - 0.4f * u) * big, f.Seed + i);
            }
            Track other = null; float best = 3.4f * 3.4f;
            for (int i = 0; i < MaxTracks; i++)
            {
                var o = _tracks[i]; if (o == f.T || !o.On || o.Kind != f.T.Kind || o.Owner != f.Owner || (o.Tags & f.Family) == 0 && o.Kind == Thing.Shot) continue;
                float far = Planar2(o.P - f.P).sqrMagnitude; if (far > 0.05f && far < best) { best = far; other = o; }
            }
            if (other != null) { float far = Mathf.Sqrt(best); var way = Planar2(other.P - f.P) / far; Link(in f, core + way * 0.2f, core + way * (far * 0.5f + 0.1f), 1.2f * (1f - 0.5f * far / 3.4f), 0f, f.Seed + 11); } // each makes its half of the way
            if (s.Known > 0f && f.K > s.Known * 1.08f && f.T.Age > 0.05f && f.T.Kind != Thing.Shot) Gulp(f.Family, f.P, f.D, f.K);
        }

        // ---- two become one ----

        /// <summary>The instant two of them become one: what was around falls in, one image of silence, then it opens. The same for the ball of fire, whose drawing does not change.</summary>
        void Gulp(AugTag family, Vector3 feet, Vector3 d, float size, Vector3 eaten = default)
        {
            ref var e = ref Add(Fx.Gulp, feet, d, 0.42f, Mathf.Clamp(size, 0.7f, 2f)); e.Tags = family; e.Data = eaten;
        }

        void PlayGulp(ref Effect e)
        {
            const float Shut = 0.085f; float t = e.T, s = e.Size; bool fire = (e.Tags & AugTag.FIRE) != 0; float high = fire ? ShotHeight : 0.45f; var core = Up(e.P, high);
            var f = new Form { Family = e.Tags, P = e.P, D = e.D, High = 0.9f, K = s, Half = 0.4f, Seed = e.Seed };
            if (t < Shut)
            {   // everything runs to the middle
                float k = t / Shut, r = Mathf.Lerp(1.7f, 0.25f, k * k) * s;
                _pool.Draw(Look.Shade, Up(e.P, Floor), Quaternion.identity, Flat(3.4f * s), 0, new Vector4(0.24f, 0.19f, 0.26f, 0.75f * k), new Vector4(0f, 0f, 0f, 0.8f));
                for (int i = 0; i < 12; i++) { float a = i * 0.5236f + e.Seed + 1.4f * k; var o = new Vector3(Mathf.Cos(a), 0.10f * Mathf.Sin(i * 2f), Mathf.Sin(a)); Bit(in f, core + o * r, -o, (0.5f - 0.2f * k) * s, i); }
                return;
            }
            if (t - _dt < Shut)
            {   // it opens
                Burst(e.Tags, core, Vector3.zero, 1.3f * s, e.P.y); Crack(e.P, 1.35f * s, 1.5f, Heat(e.Tags), 0.5f); Roll(e.P, 0.4f, 12, 5f, 0.75f, Billow(0.7f), 0.55f); Rubble(false, Up(e.P, 0.05f), Vector3.zero, 7, 4f, 0.14f, e.P.y);
                var c = Heat(e.Tags); if (c != default) Sweep(e.P, Vector3.zero, c * 1.7f, 3.6f * s, 0.30f);
                if (fire) Streaks(core, Vector3.zero, 14, 1.9f * s, 0.17f, new Color(1f, 0.70f, 0.28f, 1f), 0.6f);
                Kick(e.D, 0.55f);
            }
            float x = (t - Shut) / (e.Life - Shut), open = 1f - Mathf.Exp(-(t - Shut) / 0.05f), ring = (0.5f + 1.35f * open) * s;
            for (int i = 0; i < 12; i++) { float a = i * 0.5236f + e.Seed; var o = new Vector3(Mathf.Cos(a), 0.04f, Mathf.Sin(a)); Bit(in f, Up(e.P, 0.22f + high * 0.45f * (1f - open)) + o * ring, o, 0.62f * s * (1f - x) * (1f - x), i); } // a ring of its matter, open: whoever is there is seen
        }

        /// <summary>The light a family leaves in the ground it breaks.</summary>
        static Vector4 Heat(AugTag a) => (a & AugTag.FIRE) != 0 ? FireLight * 1.4f : (a & AugTag.FROST) != 0 ? IceLight : (a & AugTag.SHOCK) != 0 ? HotCrack : (a & AugTag.WATER) != 0 ? WaterLight : (a & AugTag.SHADOW) != 0 ? InkLight : default;
    }
}
