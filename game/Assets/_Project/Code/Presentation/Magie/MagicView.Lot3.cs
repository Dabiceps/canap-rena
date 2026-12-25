using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The eight spells of the third set: reads their states and their events, and what they share (a line drawn along the way just taken, the marks of the cards). One file per spell for the drawing.</summary>
    public sealed partial class MagicView
    {
        // What a line is made of (MagicStroke.shader): added to its strength.
        const float Powder = 2f, WindLine = 4f, FoamLine = 6f, InkLine = 8f;

        void DrawLot3()
        {
            _snares = _snaresNow; _snaresNow = 0;
            DrawPits();
            var snares = _world.Snares;
            for (int i = 0; i < snares.Count; i++) { var o = snares[i]; DrawSnare(o.Id, o.Position, o.Radius, o.Armed ? 1f : Mathf.Clamp01(1f - o.ArmLeft / 0.6f), o.Remaining, o.OwnerId, CardsOf(o)); }
            var sliders = _world.Sliders;
            for (int i = 0; i < sliders.Count; i++) { var o = sliders[i]; DrawSlider(o.Id, o.Moving ? o.Position + o.Direction * (o.Speed * _ahead) : o.Position, o.Direction, o.Radius, o.Moving ? o.Speed : 0f, o.Remaining, o.OwnerId, CardsOf(o)); }
            var winds = _world.WindShifts;
            for (int i = 0; i < winds.Count; i++)
            {
                var o = winds[i]; var t = Follow(Thing.Wind, o.Id, o.Position, o.Direction, out bool fresh); if (t == null) continue;
                if (fresh) { t.Corners = 0; t.Radius = o.Radius; }
                if (t.Corners == 0 && o.Delay <= 0f) { t.Corners = 1; WindShifts(o.Position, o.Direction, o.Radius, o.OwnerId, CardsOf(o)); }
            }
            var doubles = _world.Sosies;
            for (int i = 0; i < doubles.Count; i++) { var o = doubles[i]; DrawDouble(o.Id, o.Position, o.Facing, o.Radius, o.Remaining, o.OwnerId, CardsOf(o)); }
            var chunks = _world.Chunks;
            for (int i = 0; i < chunks.Count; i++)
            {   // the simulation gives the middle on the ground, and how high its top is
                var o = chunks[i]; bool crack = o.Phase == ChunkPhase.Crack, fly = o.Phase == ChunkPhase.Flying; var t = Find(Thing.Chunk, o.Id);
                float ground = o.Position.y; var top = Up(o.Position, crack ? 0f : o.Height); if (t != null && t.Corners > 0) top = Vector3.Lerp(t.P, top, 1f - Mathf.Exp(-_dt * 45f)); // it moves by steps
                DrawChunk(o.Id, top, o.Direction, o.Half, o.Height, ground, crack ? 0 : fly ? 2 : 1, o.Progress, o.OwnerId, CardsOf(o));
            }
            var surfs = _world.Surfs;
            for (int i = 0; i < surfs.Count; i++) { var o = surfs[i]; DrawSurf(o.Id, o.Position + o.Direction * (o.Speed * _ahead), o.Direction, o.HalfWidth, o.Remaining, o.Riders.Count, o.OwnerId, CardsOf(o)); }
            var lates = _world.LateShadows;
            for (int i = 0; i < lates.Count; i++) { var o = lates[i]; DrawLate(o.Id, o.Position, o.Facing, o.Radius, o.Path, o.PathIndex, o.OwnerId, CardsOf(o)); }
            var rolls = _world.Rolls;
            for (int i = 0; i < rolls.Count; i++)
            {
                var o = rolls[i]; bool small = o.Radius > 0f; var caster = _world.GetPlayer(o.OwnerId); var feet = small || caster == null ? o.Position : caster.Position; var terrain = _world.Terrain;
                var middle = small || terrain == null ? feet : new Vector3(terrain.Width * 0.5f, feet.y, terrain.Depth * 0.5f);
                DrawRoll(o.Id, feet, middle, o.Direction, o.Strength, small ? o.Radius : terrain == null ? 8f : Mathf.Min(10f, 0.55f * Mathf.Max(terrain.Width, terrain.Depth)), small, o.OwnerId, CardsOf(o));
            }
        }

        void Lot3Gone(Track t)
        {
            switch (t.Kind)
            {
                case Thing.Snare: SnareGone(t); break;
                case Thing.Slider: SliderGone(t); break;
                case Thing.Double: DoubleGone(t); break;
                case Thing.Chunk: ChunkGone(t); break;
                case Thing.Surf: SurfGone(t); break;
                case Thing.Late: LateGone(t); break;
                case Thing.Roll: RollGone(t); break;
            }
        }

        void PlayLot3(ref Effect e)
        {
            switch (e.Kind)
            {
                case Fx.SnareShut: PlaySnareShut(ref e); break;
                case Fx.WindTurn: PlayWindTurn(ref e); break;
                case Fx.WindHook: PlayWindHook(ref e); break;
                case Fx.ChunkBreak: PlayChunkBreak(ref e); break;
                case Fx.Wake: PlayWake(ref e); break;
            }
        }

        /// <summary>True when the event belongs to one of these spells: it has been drawn here.</summary>
        bool Lot3Event(in GameplayEvent e)
        {
            var d = Planar(e.Direction);
            switch (e.Kind)
            {
                case GameplayEventKind.Reflect:
                {
                    var t = Find(Thing.Slider, e.SubjectId); if (t == null) return false;
                    SliderStruck(e.SubjectId, e.Position, d, e.Amount > 12f); return true;
                }
                case GameplayEventKind.ShadowBroken: return ShadowTorn(e.SubjectId, d);
                case GameplayEventKind.ShadowStrike when Find(Thing.Late, e.SubjectId) != null: LateStrikes(e.SubjectId, e.Position, d, e.Amount); return true;
                case GameplayEventKind.SpellMoment: break;
                default: return false;
            }
            Track own = null;
            for (int i = 0; i < MaxTracks; i++) if (_tracks[i].On && _tracks[i].Id == e.SubjectId && _tracks[i].Kind >= Thing.Snare) { own = _tracks[i]; break; }
            if (own == null)
            {   // the wind blows at once: what it turns is told before its first image
                var winds = _world.WindShifts; for (int i = 0; i < winds.Count; i++) if (winds[i].Id == e.SubjectId) { WindTakes(e.Position, Side(d), d, 1f); return true; }
                return false;
            }
            var who = e.OtherId >= 0 ? _world.GetPlayer(e.OtherId) : null; var at = who != null ? who.Position : e.Position;
            switch (own.Kind)
            {
                case Thing.Snare: SnareShuts(own.Id, own.P, own.Radius); break;
                case Thing.Slider: SliderHits(own.P, own.D, own.Radius); break;
                case Thing.Wind: WindTakes(e.Position, Side(d), d, 1f); break;
                case Thing.Double: DoubleCasts(own.Id, own.P, d); break;
                case Thing.Chunk: if (!own.Touched) { own.Touched = true; ChunkLands(e.Position, d, own.Radius, own.Id); } break;
                case Thing.Surf: if (!own.Touched) { own.Touched = true; SurfStops(own.P, d, own.Radius); } if (who != null) SurfTakes(at, d); break;
                case Thing.Late: InkHits(at, d); break;
                case Thing.Roll: break; // drawn when the slope is at its steepest
            }
            return true;
        }

        // ---- the way just taken, kept in the points of the track ----

        static void ClearTrace(Track t) { t.Build.Next = t.Build.Count = 0; t.Build.Last = -1f; }

        /// <summary>Keeps this place, with its time, each <paramref name="step"/> metres.</summary>
        void Trace(Track t, Vector3 at, float step)
        {
            ref var b = ref t.Build; if (b.Trace == null) return;
            if (b.Count > 0)
            {
                var last = (Vector3)b.Trace[(b.Next - 1 + TraceLength) % TraceLength]; float far = (at - last).magnitude;
                if (far > 3f) { ClearTrace(t); } else if (far < step) return;
            }
            b.Trace[b.Next] = new Vector4(at.x, at.y, at.z, t.Age); b.Next = (b.Next + 1) % TraceLength; b.Count = Mathf.Min(TraceLength, b.Count + 1);
        }

        /// <summary>A line on what is kept, from the oldest place younger than <paramref name="life"/> to here, <paramref name="aside"/> metres to its side (<paramref name="spread"/> = more with age), thinner and paler as it grows old.</summary>
        void LayTrace(Track t, float matter, float width, float strength, float aside, float life, float lift, float spread = 0f)
        {
            ref var b = ref t.Build; if (b.Trace == null || b.Count < 2) return;
            _strokes.Open();
            for (int i = b.Count - 1; i >= 0; i--)
            {
                Vector4 p = b.Trace[(b.Next - 1 - i + TraceLength * 2) % TraceLength]; float old = (t.Age - p.w) / life; if (old > 1f) continue;
                Vector3 before = b.Trace[(b.Next - 1 - Mathf.Min(b.Count - 1, i + 1) + TraceLength * 2) % TraceLength], after = b.Trace[(b.Next - 1 - Mathf.Max(0, i - 1) + TraceLength * 2) % TraceLength];
                var way = Planar2(after - before); if (way.sqrMagnitude < 1e-6f) way = t.D; else way.Normalize();
                _strokes.To(Up(p, Floor + 0.015f + lift) + Side(way) * (aside + Mathf.Sign(aside) * spread * old), width * (1f - 0.75f * old));
            }
            float all = _strokes.Length; if (all < 0.05f) return;
            _strokes.Lay(0f, all * 0.5f, 1f, matter + strength * 0.5f, all * 0.3f, 0f); _strokes.Lay(all * 0.5f, all, 1f, matter + strength, 0f, 0.05f);
        }

        // ---- the marks of the cards, in the matter of the family ----

        /// <summary>The cards an object of this set still carries: same list, same rule as the ball of fire (<see cref="Marks"/>). A card that only announces is gone once it has acted.</summary>
        int CardsOf(LotObject o)
        {
            var cards = _world.GetPlayer(o.OwnerId)?.Kit?.Loadout(o.Carrier)?.Instances; if (cards == null) return 0;
            int bits = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Definition == null) continue;
                bool acted = (cards[i].Bit & o.Lineage) != 0;
                for (int m = 0; m < Marks.Length; m++) if (cards[i].Definition.id == Marks[m].Card && !(Marks[m].Promise && acted)) bits |= 1 << m;
            }
            return bits;
        }

        static readonly int Big = BitOf("AUG_PROJ_BIG"), Five = BitOf("AUG_PROJ_SPLIT"), Bouncy = BitOf("AUG_PROJ_BOUNCE"), Crescent = BitOf("AUG_PROJ_BOOMERANG"), Seeker = BitOf("AUG_PROJ_SEEK"), Forked = BitOf("AUG_PROJ_MULTI"), Echoes = BitOf("AUG_PRISM_ECHO"), Sower = BitOf("AUG_PROJ_SOW"), Roller = BitOf("AUG_PROJ_AVALANCHE");

        /// <summary>One small thing of the family.</summary>
        void Bead(AugTag family, Vector3 p, Vector3 along, float size, float seed, bool pale = false)
        {
            if ((family & AugTag.FROST) != 0) _motes.Put(Mote.IceChip, p, along, size, 1.5f, pale ? new Color(0.62f, 0.90f, 1f, 0.95f) : ChipColor, seed);
            else if ((family & AugTag.WATER) != 0) _motes.Put(Mote.WaterDrop, p, along, size, 1.5f, pale ? new Color(0.50f, 0.85f, 0.76f, 0.95f) : DropColor, seed);
            else if ((family & AugTag.SHADOW) != 0) _motes.Put(Mote.InkDrop, p, along, size, 1.6f, pale ? InkFlash : InkColor, seed);
            else if ((family & AugTag.WIND) != 0) _motes.Put(Mote.Leaf, p, along, size * 1.15f, 1f, LeafColor((int)(seed * 10f)), seed);
            else _pool.Draw(Look.Pebble, p, Quaternion.Euler(seed * 400f + _time * 90f, seed * 900f, 0f), new Vector3(size, size * 0.8f, size), 0, new Vector4(seed * 20f % 23f, 1f, 0f, 0f)); // stone: real ones
        }

        float Matter(AugTag family) => (family & AugTag.WATER) != 0 ? FoamLine : (family & AugTag.SHADOW) != 0 ? InkLine : (family & (AugTag.WIND | AugTag.FROST)) != 0 ? WindLine : Powder;

        /// <summary>What the cards add around a thing on the ground, <paramref name="r"/> metres wide, whatever it is. Each card has one place of its own: rim, front, side, above. No card knows another.</summary>
        void DrawMarks(int marks, AugTag family, int id, int owner, Vector3 feet, float high, Vector3 d, float r, float age)
        {
            if (marks == 0) return;
            var side = Side(d); var low = Up(feet, 0.10f); var heart = Up(feet, high); float s = Mathf.Clamp(r, 0.35f, 1.1f), show = Smooth(0f, 0.18f, age + 0.02f), line = Matter(family); bool thin = _crowd > 0.6f;
            if ((marks & Big) != 0) _pool.Draw(Look.Shade, Up(feet, Floor), Quaternion.identity, Flat(r * 3.6f), 0, new Vector4(0.36f, 0.32f, 0.42f, 0.75f * show), new Vector4(3f, 1f, id % 31, 0.35f)); // the street sinks under it
            if ((marks & Roller) != 0) for (int i = 0; i < (thin ? 5 : 10); i++) { float a = _time * 3.2f + i * 0.628f, odd = Chance(i + id * 0.7f); Bead(AugTag.STONE, Up(feet, 0.09f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * (1.02f + 0.16f * odd)), d, (0.10f + 0.12f * odd) * s * show, odd); }
            if ((marks & Five) != 0) for (int i = 0; i < 5; i++)
            {   // five of its own kind, tight against its rim
                float a = i * 1.2566f + 0.3f * Mathf.Sin(_time * 4f) + id; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Bead(family, low + o * (r * 0.92f), o, 0.38f * s * show, i * 0.2f, true); Bead(family, low + o * (r * 0.92f) + Vector3.up * (0.12f * s), o, 0.24f * s * show, i * 0.2f + 0.1f);
            }
            if ((marks & Hollow) != 0)
            {   // burnt from inside: embers beating in the cracks, faster and faster
                float beat = 0.5f + 0.5f * Mathf.Sin(age * 20f + age * age * 3f); var at = Up(feet, Floor + 0.004f); var turn = Quaternion.Euler(0f, id * 53f, 0f);
                _pool.Draw(Look.Shade, at, turn, Flat(r * 2.6f), 1, new Vector4(0.17f, 0.13f, 0.17f, 0.85f * show), new Vector4(5f, 0.95f, id % 41)); _pool.Draw(Look.Ground, Up(at, 0.002f), turn, Flat(r * 2.6f), 2, new Vector4(9f, _time, 0.95f, (0.30f + 0.70f * beat * beat) * show), new Vector4(r * 1.3f, 0f, id % 41), new Vector4(1.25f, 0.42f, 0.08f, 0f));
            }
            if ((marks & Bouncy) != 0) for (int i = 0; i < 7; i++)
            {   // little hops ahead of it
                float u = i / 6f, hop = Mathf.Abs(Mathf.Sin(u * 6.283f)); Bead(family, Up(feet, 0.08f + 0.42f * s * hop) + d * (r + 0.10f + 1.1f * s * u), d, (0.20f - 0.10f * u) * s * show, i * 0.13f, i % 3 == 0);
            }
            if ((marks & Crescent) != 0)
            {   // a sickle going round
                float a0 = _time * 7f + id; _strokes.Open(); for (int i = 0; i <= 14; i++) { float a = a0 - i * 0.19f; _strokes.To(low + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 1.22f + 0.05f), 0.26f * s); }
                _strokes.Lay(0f, _strokes.Length, show, line + 0.95f, _strokes.Length * 0.45f, _strokes.Length * 0.55f);
            }
            if ((marks & Forked) != 0) for (int i = -1; i <= 1; i++)
            {   // three points
                var way = Quaternion.AngleAxis(28f * i, Vector3.up) * d; var from = low + way * (r * 0.95f); _strokes.Open(); _strokes.To(from, 0.24f * s); _strokes.To(from + way * (0.35f * s), 0.20f * s); _strokes.To(from + way * (0.80f * s), 0.05f); _strokes.Lay(0f, _strokes.Length, show, line + 0.95f, 0.10f, 0.35f * s); Bead(family, from + way * (0.45f * s), way, 0.26f * s * show, 0.3f + i * 0.2f, true);
            }
            if ((marks & Seeker) != 0)
            {   // it points at the nearest one
                var way = d; float best = 90f; var players = _world.Players;
                for (int i = 0; i < players.Count; i++) { var o = players[i]; if (o.Id == owner || o.State != PlayerLifeState.Alive) continue; var to = Planar2(o.Position - feet); float far = to.sqrMagnitude; if (far < best && far > 0.04f) { best = far; way = to / Mathf.Sqrt(far); } }
                for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(_time * 2.2f + i * 0.25f, 1f); Bead(family, low + way * (r + 0.95f * s * u), way, 0.34f * s * show * (1f - 0.7f * u) * Mathf.Clamp01(u * 8f), i * 0.21f, i % 2 == 0); }
            }
            if ((marks & Echoes) != 0)
            {   // the same rim, a moment late
                float u = Mathf.Repeat(age * 1.5f, 1f); _strokes.Open(); for (int i = 0; i <= 24; i++) { float a = i * 0.2618f; _strokes.To(Up(feet, Floor + 0.03f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * (0.95f + 0.75f * u)), 0.11f); }
                _strokes.Lay(0f, _strokes.Length, show, line + 0.75f * (1f - u) * Mathf.Clamp01(u * 6f), 0f, 0f);
            }
            if ((marks & Sower) != 0)
            {   // a bud on one side, then on the other
                float u = Mathf.Repeat(age * 0.9f, 2f), at = u < 1f ? 1f : -1f; u -= Mathf.Floor(u); Bead(family, Up(low, 0.08f) + side * (at * (r * 0.95f + 0.25f * s * u)), side * at, 0.55f * s * u * show, 0.4f, true);
            }
            if ((marks & Orbit) != 0) for (int k = 0; k < 2; k++) for (int i = 0; i < (thin ? 2 : 5); i++)
            {
                float a = _time * 5.5f + k * 3.1416f - i * 0.17f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Bead(family, Up(feet, 0.40f + 0.12f * Mathf.Sin(a * 2f)) + o * (r * 1.30f), Side(o), (i == 0 ? 0.40f : 0.24f - 0.04f * i) * s * show, i * 0.1f + k * 0.5f, i == 0);
            }
            if ((marks & Leashed) != 0)
            {   // a thread from the hand
                var p = _world.GetPlayer(owner); if (p != null && p.State == PlayerLifeState.Alive && Planar2(p.Position - feet).sqrMagnitude > 0.8f)
                {
                    Vector3 hand = Up(p.Position, 1f), to = heart - hand; float far = to.magnitude; _strokes.Open(); for (int i = 0; i <= 16; i++) { float u = i / 16f; _strokes.To(hand + to * u - Vector3.up * (Mathf.Min(0.55f, 0.12f * far) * 4f * u * (1f - u)), 0.10f); }
                    float shift = Mathf.Repeat(_time * 3f, 0.7f); for (float q = 0.3f + shift - 0.7f; q < _strokes.Length; q += 0.7f) _strokes.Lay(Mathf.Max(0.3f, q), Mathf.Min(_strokes.Length, q + 0.55f), 1f, line + 0.9f, 0.18f, 0.12f);
                }
            }
            if ((marks & Rain) != 0) for (int i = 0; i < 6; i++)
            {   // it rains on it
                float u = Mathf.Repeat(_time * 1.9f + i * 0.618f, 1f), a = i * 2.4f + Mathf.Floor(_time * 1.9f + i * 0.618f) * 1.3f; Bead(family, Up(feet, 2.1f * (1f - u * u)) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * (0.75f + 0.4f * Chance(i))), Vector3.down, 0.24f * s * show * Mathf.Clamp01(u * 6f), i * 0.15f, i % 2 == 0);
            }
            if ((marks & Fuse) != 0) for (int i = 0; i < 9; i++)
            {   // it draws its own kind in
                float u = Mathf.Repeat(_time * 0.9f + i / 3f * 0.333f, 1f), a = (i % 3) * 2.0944f + u * 3.4f + id; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Bead(family, low + o * (r * Mathf.Lerp(1.9f, 0.8f, u)), Side(o) - o, 0.30f * s * show * Mathf.Clamp01(u * 4f) * (1f - 0.5f * u), i * 0.11f, i % 2 == 0);
            }
        }
    }
}
