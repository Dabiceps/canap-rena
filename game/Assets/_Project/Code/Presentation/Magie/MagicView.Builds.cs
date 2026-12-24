using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// What the cards of a spell do to its ball of fire, seen while it flies. Each card is one line of <see cref="Marks"/>: it changes the ball about to be drawn, or adds something of its own around it.
    /// No card knows another: any mix is the sum of its marks. Without a card, the validated ball (<see cref="DrawBall"/>) is drawn, untouched.
    /// </summary>
    public sealed partial class MagicView
    {
        /// <summary>The ball about to be drawn, changed by each mark in turn.</summary>
        struct Ball
        {
            public Vector3 Feet, D, Aside;
            /// <summary>Where its eye looks; w = 0: no eye.</summary>
            public Vector4 Eye;
            public float Size, High, Age, Force;
            /// <summary>0-1: tail cut short, smooth and hard, heavy, burnt black, light in its cracks, made of five, pale, spinning crescent.</summary>
            public float Cut, Firm, Heavy, Hollow, Beat, Five, Pale, Crescent;
            /// <summary>Flattened: above 0 against a wall, under 0 against the ground.</summary>
            public float Flat;
            /// <summary>Metres of ground lit, and how much.</summary>
            public float Reach, Light;
            public bool Small;
            public Vector3 Heart => new Vector3(Feet.x, Feet.y + High, Feet.z) + Aside;
        }

        const int TraceLength = 32;

        /// <summary>What is remembered of a ball that carries cards.</summary>
        struct Build
        {
            public int Marks, Bounces, Next, Count;
            public bool Child, Found, Tied;
            public float Base, Flame, Turn, Walked, Dent, Carry, Last;
            public Vector3 Lag, Nose, Way;
            public Vector4[] Trace; // where it was, and when
        }

        delegate void Shape(MagicView v, Track t, ProjectileState p, ref Ball b);
        delegate void Around(MagicView v, Track t, ProjectileState p, in Ball b);

        readonly struct Mark
        {
            public readonly string Card; public readonly bool Promise; public readonly Shape Shape; public readonly Around Around;
            /// <param name="promise">It announces what the shot is about to do: gone once the card has acted on an ancestor. Else it stays on every child.</param>
            public Mark(string card, bool promise, Shape shape, Around around) { Card = card; Promise = promise; Shape = shape; Around = around; }
        }

        static readonly Mark[] Marks =
        {
            new Mark("AUG_PROJ_BIG", false, HeavyShape, HeavyAround),
            new Mark("AUG_PROJ_SPLIT", true, FiveShape, null),
            new Mark("AUG_PROJ_EXPLODE", false, HollowShape, HollowAround),
            new Mark("AUG_PROJ_BOUNCE", false, BounceShape, BounceAround),
            new Mark("AUG_PROJ_BOOMERANG", false, CrescentShape, null),
            new Mark("AUG_PROJ_SEEK", false, SeekShape, SeekAround),
            new Mark("AUG_PROJ_MULTI", false, ForkShape, ForkAround),
            new Mark("AUG_PRISM_ECHO", true, null, EchoAround),
        };

        int _balls, _ballsNow;

        // Read once, when the ball is first seen: what it left with.
        void ReadBuild(Track t, ProjectileState p)
        {
            ref var b = ref t.Build;
            var trace = b.Trace;
            b = new Build { Trace = trace, Lag = t.D, Nose = t.D, Way = t.D, Bounces = p.BouncesLeft, Base = p.Radius, Walked = 0.5f, Turn = p.Id * 1.3f, Last = -1f };
            var kit = Carriers.IsSpell(p.Carrier) ? _world.GetPlayer(p.OwnerId)?.Kit : null;
            if (kit == null) return;
            var spell = kit.Spell(Carriers.SpellSlot(p.Carrier));
            if (spell != null && spell.radius > 0.01f) b.Base = spell.radius;
            b.Child = p.Scale < 0.7f;
            var cards = kit.Loadout(p.Carrier)?.Instances;
            if (cards == null) return;
            for (int i = 0; i < cards.Count; i++)
            {
                bool acted = (cards[i].Bit & p.Lineage) != 0;
                for (int m = 0; m < Marks.Length; m++)
                    if (cards[i].Definition != null && cards[i].Definition.id == Marks[m].Card && !(Marks[m].Promise && acted)) b.Marks |= 1 << m;
            }
            b.Tied = p.Generation == 0 || p.ScaleToMother > 0.75f && p.ScaleToMother < 0.99f; // the first shot and the brothers a fork gives it
        }

        void DrawBuilt(Track t, ProjectileState p)
        {
            _ballsNow++;
            ref var s = ref t.Build;
            float step = (t.P - t.Drawn).magnitude;
            s.Lag = Vector3.Slerp(s.Lag, t.D, 1f - Mathf.Exp(-_dt * 14f)); // the tail turns after the head
            if (s.Lag.sqrMagnitude < 0.01f) s.Lag = t.D;
            s.Turn += _dt * 5f;
            var b = new Ball
            {
                Feet = t.P, D = Planar(s.Lag), Size = Growth(s.Base) * Mathf.Clamp(t.Radius / Mathf.Max(0.05f, s.Base), 0.3f, 2.4f), High = ShotHeight, Age = t.Age + 0.02f, Reach = 1f, Light = 1f,
                Small = s.Child || _balls > 12,
            };
            b.Force = Smooth(-0.02f, 0.08f, b.Age) * (0.93f + 0.07f * Mathf.Sin(_time * 47f + p.Id));
            s.Walked += step;
            for (int m = 0; m < Marks.Length; m++) if ((s.Marks & 1 << m) != 0) Marks[m].Shape?.Invoke(this, t, p, ref b);
            s.Flame += _dt * (1f - 0.55f * b.Heavy);
            if (s.Trace != null && t.Age - s.Last > 0.012f)
            {
                s.Last = t.Age; s.Trace[s.Next] = new Vector4(b.Feet.x, b.Feet.y + b.High, b.Feet.z, t.Age); s.Next = (s.Next + 1) % TraceLength; s.Count = Mathf.Min(TraceLength, s.Count + 1);
            }
            for (int m = 0; m < Marks.Length; m++) if ((s.Marks & 1 << m) != 0) Marks[m].Around?.Invoke(this, t, p, in b);
            FireGlow(b.Feet, 2.6f * b.Size * b.Reach, 1.2f * b.Force * b.Light * (b.Small ? 0.6f : 1f));
            if (!b.Small) _pool.Lamp(b.Heart, FireLamp, 7f * b.Force * b.Light, Mathf.Min(4.6f, 4f * b.Size));
            DrawBody(t, in b, 5);
            float drops = (b.Small ? 7f : 26f) * (1f - 0.6f * b.Hollow) * (1f - 0.6f * b.Heavy);
            for (t.Carry += _dt * drops; t.Carry >= 1f; t.Carry--)
                _motes.Emit(Mote.FireDrop, b.Heart - b.D * _motes.Rand(0.3f, 1.1f) * b.Size + _motes.Around(1f) * 0.16f, -b.D * _motes.Rand(-3f, 1.5f) + _motes.Around(1f) * 0.7f, 0.13f * Mathf.Min(1.3f, b.Size), _motes.Rand(0.16f, 0.34f), Ember, 2.1f, -1.5f, 2f);
        }

        /// <summary>The ball itself, with everything the marks have written on it. Drawn a second time, pale, for its ghost.</summary>
        void DrawBody(Track t, in Ball b, int order)
        {
            ref var s = ref t.Build;
            var o = b.Heart; float size = b.Size, head = size;
            if (b.Crescent > 0f)
            {   // the ball sits in the belly of the crescent and goes round with it
                float a = s.Turn * 3.6f;
                _pool.Draw(Look.Fire, o, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (2.3f * size * 1.12f), order - 1, new Vector4(9f, s.Flame, b.Age, 1f), new Vector4(size * 1.12f, a), new Vector4(b.Hollow, 0f, 0f, b.Pale));
                o += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.50f * size); head *= 0.80f;
            }
            var look = Facing(o, b.D);
            var scale = new Vector3(4.2f, b.Heavy > 0f ? 2.8f : 2.0f, 1f) * head;
            var d = new Vector4(b.D.x, Mathf.Clamp(b.Flat, -0.9f, 0.9f), b.D.z, s.Turn);
            float cut = Mathf.Max(b.Cut, b.Crescent);
            bool ribbons = !b.Small && b.Pale <= 0f && cut < 0.3f && b.Heavy <= 0f;
            if (ribbons) _pool.Draw(Look.Fire, o, look, scale, order - 1, new Vector4(1f, s.Flame, b.Age, 1f), new Vector4(head, 0f), new Vector4(-1f, 0f), new Vector4(d.x, 0f, d.z));
            _pool.Draw(Look.Fire, o, look, scale, order, new Vector4(0f, s.Flame, b.Age, 1f), new Vector4(head, b.Hollow, b.Five, b.Beat), new Vector4(cut, b.Firm, b.Heavy, b.Pale), d, b.Eye);
            if (ribbons) _pool.Draw(Look.Fire, o, look, scale, order + 1, new Vector4(1f, s.Flame, b.Age, 1f), new Vector4(head, 0f), new Vector4(1f, 0f), new Vector4(d.x, 0f, d.z));
        }

        /// <summary>A tongue of fire between two points; <paramref name="tied"/> = it holds to a ball at its far end, else it ends in a point.</summary>
        void Tongue(Vector3 from, Vector3 to, float half, bool tied, float time, float seed, float worn, float burnt, float strength, int order)
        {
            var way = to - from; float length = way.magnitude;
            if (length < 0.05f || strength <= 0.01f) return;
            way /= length; var mid = (from + to) * 0.5f;
            _pool.Draw(Look.Fire, mid, Facing(mid, way), new Vector3(length, half * 4f, 1f), order, new Vector4(10f, time, 1f, strength), new Vector4(half / 0.25f, length, half), new Vector4(tied ? 1f : 0f, seed, worn, 0f), new Vector4(1f, 0f, 0f, burnt));
        }

        // ---- Gros calibre: a mass. Slow flames that climb, a wide light, a shadow under it, grit thrown aside ----

        static void HeavyShape(MagicView v, Track t, ProjectileState p, ref Ball b) { b.Heavy = 1f; b.Reach *= 1.45f; b.Light *= 1.15f; }

        static void HeavyAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            v._pool.Draw(Look.Shade, Up(b.Feet, Floor), Quaternion.identity, Flat(1.5f * b.Size), 1, new Vector4(0.42f, 0.30f, 0.34f, 0.75f * b.Force), new Vector4(0f, 0f, 0f, 0.8f)); // it weighs on the ground
            var side = Side(b.D);
            for (t.Build.Carry += v._dt * (b.Small ? 9f : 34f); t.Build.Carry >= 1f; t.Build.Carry--)
            {
                float s = Vector3.Dot(side, v._eye - b.Feet) > 0f ? 1f : -1f; var foot = Up(b.Feet, 0.08f) + side * (s * 0.55f * b.Size) - b.D * v._motes.Rand(0.5f, 1.1f); // on the near side and behind: never over the ball
                if (v._motes.Rand() < 0.5f) v._motes.Emit(Mote.Grit, foot, side * (s * v._motes.Rand(1f, 3f)) + Vector3.up * v._motes.Rand(2f, 4f), v._motes.Rand(0.08f, 0.17f), 0.5f, v.Dust(1f, 0.8f), 0f, 13f, 0f, b.Feet.y + 0.05f);
                v._motes.Emit(Mote.FireDrop, b.Heart - b.D * v._motes.Rand(0f, 0.9f) * b.Size, Vector3.up * v._motes.Rand(1.5f, 3f) + v._motes.Around(0.4f), 0.17f, 0.45f, Ember, 1.8f, -1f, 1f);
            }
        }

        // ---- Division: five embers held together ----

        static void FiveShape(MagicView v, Track t, ProjectileState p, ref Ball b) { b.Five = 1f; b.Size *= 1.12f; }

        // ---- Charge creuse: burnt black and tight, light beating in its cracks, soot behind ----

        static void HollowShape(MagicView v, Track t, ProjectileState p, ref Ball b)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(t.Age * 30f + t.Age * t.Age * 14f); // faster and faster
            b.Hollow = 1f; b.Beat = beat * beat; b.Cut = Mathf.Max(b.Cut, 0.35f); b.Light *= 0.45f + 0.55f * b.Beat;
        }

        static void HollowAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            if (v._motes.Rand() < v._dt * (b.Small ? 16f : 60f)) v._motes.Emit(Mote.Dust, b.Heart - b.D * 0.75f * b.Size + v._motes.Around(0.5f) * 0.1f, -b.D * 0.6f + Vector3.up * 0.8f, 0.80f * b.Size, v._motes.Rand(0.30f, 0.50f), new Color(0.065f, 0.022f, 0.022f, 1f), 0f, 0f, 2f, -1000f, 1.7f);
        }

        // ---- Ricochet: hard, round, almost without a tail. It skips over the street, and leaves its print where it touches ----

        const float Hop = 2.5f;

        static void BounceShape(MagicView v, Track t, ProjectileState p, ref Ball b)
        {
            ref var s = ref t.Build;
            b.Firm = 1f; b.Cut = Mathf.Max(b.Cut, 0.95f);
            if (p.BouncesLeft < s.Bounces)
            {
                s.Bounces = p.BouncesLeft; s.Dent = 0.0001f; t.Touched = false;
                var wall = t.D - s.Way; if (wall.sqrMagnitude < 0.01f) wall = t.D;
                ref var e = ref v.Add(Fx.Rebound, Up(b.Feet, 0.6f) - Planar(wall) * Mathf.Max(0.05f, p.Radius - 0.04f), Planar(wall), 1.5f, b.Size);
                s.Lag = t.D; b.D = t.D;
            }
            s.Way = t.D;
            float at = s.Walked / Hop, u = at - Mathf.Floor(at), low = 0.40f * b.Size;
            b.High = low + 4f * u * (1f - u) * Mathf.Max(0.35f, 1.45f - low);
            float ground = Mathf.Max(0f, 1f - Mathf.Min(u, 1f - u) / 0.11f);
            b.Flat -= 0.75f * ground - 0.22f * Mathf.Clamp01(1f - Mathf.Abs(u - 0.22f) / 0.12f); // flat on the ground, then drawn out as it leaves
            if (s.Dent > 0f) { s.Dent += v._dt; b.Flat += Mathf.Exp(-s.Dent * 11f) * Mathf.Cos(s.Dent * 34f); }
        }

        static void BounceAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            ref var s = ref t.Build;
            for (int i = b.Small ? 6 : 3; i < s.Count && i < 27; i += b.Small ? 6 : 3)
            {   // the arcs it has just drawn, in beads of fire that go out one after the other
                Vector4 a = s.Trace[(s.Next - 1 - i + TraceLength * 2) % TraceLength], n = s.Trace[(s.Next - i + TraceLength * 2) % TraceLength]; float left = 1f - i / 27f;
                v._motes.Put(Mote.FireDrop, a, (Vector3)n - (Vector3)a, (0.10f + 0.20f * left) * b.Size, 1.7f, Ember, i * 0.1f, 0.2f);
            }
            int now = Mathf.FloorToInt(s.Walked / Hop);
            if (now <= Mathf.FloorToInt((s.Walked - (t.P - t.Drawn).magnitude) / Hop)) return;
            v.Add(Fx.Skip, b.Feet, t.D, b.Small ? 0.45f : 0.9f, b.Size);
        }

        // Where it touched the ground: a print of embers, and what it threw out.
        void PlaySkip(ref Effect e)
        {
            float k = e.T / e.Life, r = 0.42f * e.Size * (0.6f + 0.4f * Mathf.Min(1f, e.T / 0.05f)); var at = Up(e.P, Floor);
            if (e.T == 0f)
                for (int i = 0; i < 7; i++) { float a = i * 0.9f + e.Seed; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); _motes.Emit(Mote.FireDrop, Up(e.P, 0.08f) + o * 0.2f, o * _motes.Rand(1.8f, 3.4f) + Vector3.up * _motes.Rand(0.8f, 2f), 0.12f * e.Size, _motes.Rand(0.18f, 0.32f), Ember, 2.4f, 8f, 1f); }
            _pool.Draw(Look.Shade, at, Quaternion.identity, Flat(r * 2.5f), 1, new Vector4(0.30f, 0.20f, 0.20f, 0.70f * (1f - k)), new Vector4(3f, 1f, e.Seed, 0.5f));
            _pool.Draw(Look.FireGround, at, Quaternion.identity, Flat(r * 2f), 1, new Vector4(6f, _time, 0f, 1f - k * k), new Vector4(r, 0f), new Vector4(e.Seed, 0f));
        }

        // Where it hit a wall: soot thrown on it, fire crushed flat.
        void PlayRebound(ref Effect e)
        {
            float k = e.T / e.Life; var flat = Quaternion.FromToRotation(Vector3.up, e.D);
            _pool.Draw(Look.Shade, e.P + e.D * 0.03f, flat, Flat(1.25f * e.Size), 2, new Vector4(0.16f, 0.10f, 0.11f, 0.85f * (1f - Smooth(0.5f, 1f, k))), new Vector4(6f, 1f, e.Seed, 0.4f));
            FireGlow(new Vector3(e.P.x, e.P.y - 0.6f, e.P.z), 2.2f * e.Size, 0.9f * Mathf.Exp(-e.T / 0.12f));
            var side = Side(e.D);
            if (e.T == 0f)
                for (int i = 0; i < 12; i++) { float a = i * 0.5236f; var o = side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); _motes.Emit(Mote.FireDrop, e.P + e.D * 0.1f + o * 0.25f, o * _motes.Rand(3f, 6.5f) + e.D * _motes.Rand(0.4f, 1.6f), 0.15f * e.Size, _motes.Rand(0.16f, 0.32f), Ember, 2.8f, 5f, 3f); }
            if (e.T < 0.15f) { float x = e.T + 0.004f; var at = e.P + e.D * 0.06f; _pool.Draw(Look.Fire, at, FacingEye(at), Vector3.one * (1.5f * e.Size), 6, new Vector4(4f, x, x, 0.95f * (1f - Smooth(0.085f, 0.15f, x))), new Vector4(0.85f * e.Size, 0f), Vector4.zero, new Vector4(1f, 0f, 0f)); }
        }

        // ---- Boomerang: a crescent that spins flat ----

        static void CrescentShape(MagicView v, Track t, ProjectileState p, ref Ball b) { b.Crescent = 1f; t.Build.Turn += v._dt * 1.2f; }

        // ---- Tête chercheuse: an eye in the fire. It searches left and right, then holds on someone, and a tongue of flame leans that way ----

        static void SeekShape(MagicView v, Track t, ProjectileState p, ref Ball b)
        {
            ref var s = ref t.Build;
            var want = Quaternion.AngleAxis(38f * Mathf.Sin(t.Age * 17f), Vector3.up) * t.D; float best = 81f; bool found = false;
            float cos = Mathf.Cos(Mathf.Max(p.SeekCone, 30f) * Mathf.Deg2Rad);
            var players = v._world.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var o = players[i];
                if (o.Id == p.OwnerId || o.Id == p.IgnoreTargetId || o.State != PlayerLifeState.Alive) continue;
                var to = Planar2(o.Position - b.Feet); float far = to.sqrMagnitude;
                if (far > best || far < 0.01f || Vector3.Dot(to, t.D) < cos * Mathf.Sqrt(far)) continue;
                best = far; want = to / Mathf.Sqrt(far); found = true;
            }
            s.Nose = Planar(Vector3.Slerp(s.Nose, want, 1f - Mathf.Exp(-v._dt * (found ? 26f : 16f))));
            s.Found = found; b.Eye = new Vector4(s.Nose.x, s.Nose.y, s.Nose.z, 1f);
        }

        static void SeekAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            ref var s = ref t.Build; bool found = s.Found; float reach = (found ? 1.55f : 1.15f) * b.Size;
            v.Tongue(b.Heart, b.Heart + s.Nose * reach, 0.27f * b.Size, false, s.Flame, p.Id % 7, 0f, 0f, b.Force, 4);
            if (found && v._motes.Rand() < v._dt * (b.Small ? 10f : 40f)) v._motes.Emit(Mote.FireDrop, b.Heart + s.Nose * reach * 0.9f, s.Nose * (p.Speed + 7f), 0.12f * b.Size, 0.16f, Ember, 3.4f, 0f, 1f); // sparks that go there first
        }

        // ---- Fourche: every ball still holds to the tongue of fire they all came out of ----

        static void ForkShape(MagicView v, Track t, ProjectileState p, ref Ball b) { b.Light *= 0.62f; } // three on the same stones

        static void ForkAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            float worn = Smooth(0.26f, 0.85f, t.Age); if (worn >= 1f || !t.Build.Tied) return;
            var root = Up(t.Start, ShotHeight) + Planar2(b.Heart - t.Start).normalized * 0.35f;
            v.Tongue(root, b.Heart, (b.Small ? 0.17f : 0.24f) * b.Size, true, t.Build.Flame, p.Id % 5, worn, b.Hollow, b.Force, 3);
        }

        // ---- Écho: its ghost follows, a moment late ----

        const float EchoLate = 0.15f;

        static void EchoAround(MagicView v, Track t, ProjectileState p, in Ball b)
        {
            ref var s = ref t.Build; float when = t.Age - EchoLate;
            if (when < 0f || s.Count < 2) return;
            for (int i = 1; i < s.Count; i++)
            {
                Vector4 later = s.Trace[(s.Next - i + TraceLength) % TraceLength], before = s.Trace[(s.Next - i - 1 + TraceLength) % TraceLength];
                if (before.w > when) continue;
                var at = Vector4.Lerp(before, later, Mathf.InverseLerp(before.w, later.w, when));
                var ghost = b; ghost.Feet = new Vector3(at.x, b.Feet.y, at.z); ghost.High = at.y - b.Feet.y; ghost.Pale = 1f; ghost.Age = when + 0.02f; ghost.Flat = 0f;
                v.DrawBody(t, in ghost, 2);
                return;
            }
        }
    }
}
