using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Tears a piece of the ground out with whoever stands on it; pressed again, throws it (Déménagement). Range of the asset = the throw, radius = half its side, duration = how long it is carried.</summary>
    [Serializable]
    public sealed class MoveOutShape : SpellShape
    {
        [Tooltip("Seconds the crack shows before the ground goes.")]
        public float crackSeconds = 0.25f;
        public float holeSeconds = 5f;
        [Tooltip("Landed over the void, it floats this long.")]
        public float floatSeconds = 4f;
        public float passengerDamage = 10f;
        [Range(0f, 1f)] public float carrySpeed = 0.7f;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastMoveOut(caster, carrier, tags, aim, this);
        internal override bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => world.CarriesChunk(caster.Id, carrier);
        internal override void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) => world.ThrowChunks(caster, carrier, aim);
        internal override bool OrbitsItself => true;
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyChunk(owner, in request, this);
    }

    public enum ChunkPhase { Crack = 0, Carried = 1, Flying = 2 }

    /// <summary>Déménagement: the piece of ground. Its passengers stand on it; a dash or a walk over its edge takes them off.</summary>
    public sealed class ChunkState : LotObject
    {
        public ChunkPhase Phase;
        /// <summary>Half of its side, and the height of its top above the ground under it.</summary>
        public float Half, Height;
        /// <summary>0 to 1 within the phase.</summary>
        public float Progress;
        public IReadOnlyList<int> Passengers => Riders;
        internal readonly List<int> Riders = new List<int>(4);
        internal readonly List<Vector2Int> Cells = new List<Vector2Int>(4);
        internal float Time, CrackSeconds, CarrySeconds, HoleSeconds, FloatSeconds, FlySeconds, Turn, Range, PassengerDamage, CarrySpeed, FromHeight;
        internal int BouncesLeft;
        internal Vector3 From, To;
        internal bool Real => Generation == 0;
        internal override float Size { get => Half; set => Half = value; }
        internal override float Body => Half;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<ChunkState> _chunks = new List<ChunkState>(4);
        public IReadOnlyList<ChunkState> Chunks => _chunks;
        const float ChunkAhead = 1.7f, ChunkFarthest = 2.6f, ChunkHeight = 1.1f, ChunkArc = 1.2f, ChunkDrop = 3f, ChunkCarousel = 200f, ChunkSpeed = 12f, ChunkEdge = 0.2f, ChunkShardFlight = 2.5f, ChunkRefund = 0.5f, RaftInside = 0.7f, ChunkSeekAngle = 45f;
        const int ChunkHoles = 8, ChunkSlabs = 8;

        internal void CastMoveOut(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, MoveOutShape shape)
        {
            BeginSpell(carrier, out _);
            aim = Flat(aim, caster.Facing);
            var piece = CastLot(caster, carrier, tags, caster.Position + aim * ChunkAhead, aim, new ChunkState());
            SetChunk(caster, piece, shape);
            if (Terrain == null || FindGroundToTear(caster, piece, aim)) _chunks.Add(piece);
            else caster.Refund(carrier, ChunkRefund); // no floor in front: nothing happens
            EndSpell(caster, carrier, tags, aim, piece.Damage, piece.Id);
        }

        internal bool CopyChunk(PlayerSimulation owner, in SpawnRequest r, MoveOutShape shape)
        {
            bool fromLanding = _impacting > 0 || _sowing, asEcho = _echoing;
            Vector3 dir = Flat(r.Direction, owner.Facing);
            var piece = ChildLot(owner, in r, r.Position, dir, new ChunkState());
            SetChunk(owner, piece, shape);
            if (_dropping) // out of the sky, straight down
            {
                piece.Range = 0.05f;
                piece.Height = ChunkDrop;
                Fling(piece, dir);
            }
            else if (fromLanding)
            {
                piece.Range = ChunkShardFlight;
                Fling(piece, dir);
            }
            else if (asEcho) { piece.Time = 0.01f; piece.Phase = ChunkPhase.Carried; piece.Turn = 180f; } // held behind: it goes with the first
            else { piece.Phase = ChunkPhase.Carried; piece.Turn = r.CopyTurn; }
            _chunks.Add(piece);
            return true;
        }

        void SetChunk(PlayerSimulation owner, ChunkState c, MoveOutShape shape)
        {
            c.Half = LotRadius(owner, c.Carrier, c.Tags, c);
            c.Range = owner.Kit.Stats(c.Carrier).Get(StatIds.SpellRange, c.Tags);
            c.CrackSeconds = shape.crackSeconds; c.HoleSeconds = shape.holeSeconds; c.FloatSeconds = shape.floatSeconds; c.PassengerDamage = shape.passengerDamage; c.CarrySpeed = shape.carrySpeed;
            c.CarrySeconds = owner.Kit.Spell(Carriers.SpellSlot(c.Carrier))?.duration ?? 2f;
            c.BouncesLeft = LotBounces(owner, c);
        }

        /// <summary>The 2 x 2 cells in front of the caster, none of them under his feet. False when there is no floor there.</summary>
        bool FindGroundToTear(PlayerSimulation caster, ChunkState c, Vector3 aim)
        {
            for (float ahead = ChunkAhead; ahead <= ChunkFarthest; ahead += 0.15f)
            {
                Vector3 middle = caster.Position + aim * ahead;
                int x = Mathf.RoundToInt(middle.x), z = Mathf.RoundToInt(middle.z);
                float dx = Mathf.Max(Mathf.Max(x - 1 - caster.Position.x, caster.Position.x - (x + 1)), 0f), dz = Mathf.Max(Mathf.Max(z - 1 - caster.Position.z, caster.Position.z - (z + 1)), 0f);
                if (dx * dx + dz * dz < caster.Tuning.bodyRadius * caster.Tuning.bodyRadius) continue;
                c.Cells.Clear();
                for (int cz = z - 1; cz <= z; cz++)
                    for (int cx = x - 1; cx <= x; cx++)
                        if (Terrain.TemporaryAt(cx, cz) == TemporaryKind.None && Terrain.TryGetGroundHeight(cx + 0.5f, cz + 0.5f, out float y) && Mathf.Abs(y - caster.Position.y) < 0.5f
                            && !SolidAt(Terrain, cx + 0.5f, cz + 0.5f, y, 0.1f, 0.9f)) c.Cells.Add(new Vector2Int(cx, cz));
                if (c.Cells.Count < 2) continue; // one corner is not a piece of ground
                c.Position = new Vector3(x, caster.Position.y, z);
                return true;
            }
            return false;
        }

        internal bool CarriesChunk(int ownerId, Carrier carrier)
        {
            for (int i = 0; i < _chunks.Count; i++) if (_chunks[i].OwnerId == ownerId && _chunks[i].Carrier == carrier && _chunks[i].Phase == ChunkPhase.Carried) return true;
            return false;
        }

        internal void ThrowChunks(PlayerSimulation caster, Carrier carrier, Vector3 aim)
        {
            aim = Flat(aim, caster.Facing);
            for (int i = 0; i < _chunks.Count; i++)
            {
                var c = _chunks[i];
                if (c.OwnerId != caster.Id || c.Carrier != carrier || c.Phase != ChunkPhase.Carried) continue;
                if (Orbits(caster, c)) c.Turn = c.Real ? 0f : c.Turn % 45f; // Satellites: wherever the carousel is, all of it leaves where he aims
                bool behind = Mathf.Abs(c.Turn) > 170f; // the echo leaves the same way
                Fling(c, behind ? aim : Quaternion.AngleAxis(c.Turn, Vector3.up) * aim);
            }
        }

        void Fling(ChunkState c, Vector3 dir)
        {
            c.Phase = ChunkPhase.Flying;
            c.Time = 0f; c.Progress = 0f;
            c.Direction = Flat(dir, c.Direction);
            if (LotSeek(GetPlayer(c.OwnerId), c) > 0f) // Tête chercheuse: it falls on somebody who is not on it
            {
                float best = ChunkSeekAngle;
                Vector3 aim = c.Direction;
                for (int t = 0; t < _players.Count; t++)
                {
                    var p = _players[t];
                    Vector3 to = PlayerSimulation.Planar(p.Position - c.Position);
                    if (p.Id == c.OwnerId || p.State != PlayerLifeState.Alive || c.Riders.Contains(p.Id) || to.magnitude > c.Range + 2f || to.magnitude < 0.5f) continue;
                    float angle = Vector3.Angle(aim, to);
                    if (angle < best) { best = angle; c.Direction = to.normalized; }
                }
            }
            c.From = c.Position; c.To = c.Position + c.Direction * FreeFlight(c);
            c.FromHeight = c.Height;
            c.FlySeconds = Mathf.Max(0.25f, c.Range / ChunkSpeed);
        }

        /// <summary>How far it goes before its front edge meets a wall.</summary>
        float FreeFlight(ChunkState c)
        {
            const float step = 0.25f;
            Vector3 side = new Vector3(c.Direction.z, 0f, -c.Direction.x) * (c.Half * 0.8f);
            for (float d = 0f; d < c.Range; d += step)
            {
                Vector3 nose = c.Position + c.Direction * (Mathf.Min(d + step, c.Range) + c.Half);
                if (LineBlocked(nose) || LineBlocked(nose + side) || LineBlocked(nose - side)) return d;
            }
            return c.Range;
        }

        /// <summary>Off the piece of ground: on the floor under it, never inside a wall or on a roof.</summary>
        void SetDown(ChunkState c, PlayerSimulation p)
        {
            p.Lifted = false;
            Vector3 at = new Vector3(p.Position.x, c.Position.y, p.Position.z);
            var owner = GetPlayer(c.OwnerId);
            if (LineBlocked(at)) p.StandAt(StandingPlace(c.Phase == ChunkPhase.Flying ? c.From : owner.Position, at));
            else if (OverGround(at)) p.StandAt(OnGround(at));
        }

        /// <summary>Saute de vent: it goes on that way for what is left of its flight, and half of it at least.</summary>
        void TurnChunk(ChunkState c, Vector3 dir)
        {
            float left = Mathf.Max(0.5f, 1f - c.Progress);
            float full = c.Range;
            c.Range = full * left;
            Fling(c, dir);
            c.Range = full;
        }

        void StepChunks(float dt)
        {
            for (int i = 0; i < _chunks.Count; i++)
            {
                var c = _chunks[i];
                var owner = GetPlayer(c.OwnerId);
                if (owner == null || owner.IsRemoved) { _chunks.RemoveAt(i--); continue; }
                c.Age += dt;
                c.Time += dt;
                Vector3 before = c.Position;
                bool done = false;
                if (c.Phase == ChunkPhase.Crack)
                {
                    c.Progress = Mathf.Clamp01(c.Time / Mathf.Max(0.01f, c.CrackSeconds));
                    if (owner.State != PlayerLifeState.Alive) { _chunks.RemoveAt(i--); continue; }
                    if (c.Time >= c.CrackSeconds - Epsilon) TearOut(c);
                }
                else if (c.Phase == ChunkPhase.Carried)
                {
                    c.Progress = Mathf.Clamp01(c.Time / c.CarrySeconds);
                    c.Height = Mathf.MoveTowards(c.Height, ChunkHeight, ChunkHeight / 0.2f * dt);
                    bool held = owner.State == PlayerLifeState.Alive && !owner.Statuses.IsLocked && !owner.IsStunned;
                    if (held)
                    {
                        owner.CarrySpeed = c.CarrySpeed;
                        if (Orbits(owner, c)) c.Turn = Mathf.Repeat(c.Turn + ChunkCarousel * dt, 360f); // Satellites: it goes round him, and who stands on it too
                        Vector3 place = owner.Position + Quaternion.AngleAxis(c.Turn, Vector3.up) * Flat(owner.Aim, owner.Facing) * ChunkAhead;
                        c.Position = Vector3.MoveTowards(c.Position, place, 14f * dt);
                        c.Position.y = owner.Position.y;
                        if (c.Time >= c.CarrySeconds - Epsilon) ThrowChunks(owner, c.Carrier, owner.Aim);
                    }
                    else { c.Range = 0.01f; Fling(c, c.Direction); } // frozen, dazed or dead: he drops it
                }
                else
                {
                    c.Progress = Mathf.Clamp01(c.Time / c.FlySeconds);
                    Vector3 at = Vector3.Lerp(c.From, c.To, c.Progress);
                    float flown = PlayerSimulation.Planar(at - c.Position).magnitude;
                    c.Position = new Vector3(at.x, c.From.y, at.z);
                    LotGrow(owner, c, flown, 2f);
                    LotSow(owner, c, flown);
                    float turn = LotTurn(owner, c, dt); // Laisse: the end of its flight turns with the aim
                    if (turn != 0f)
                    {
                        Vector3 way = Quaternion.AngleAxis(turn, Vector3.up) * c.Direction, end = c.Position + way * (PlayerSimulation.Planar(c.To - c.From).magnitude * (1f - c.Progress));
                        if (!LineBlocked(end + way * c.Half) && !LineBlocked(c.Position + way * c.Half))
                        {
                            c.Direction = way;
                            c.To = end;
                            c.From = new Vector3(end.x, c.From.y, end.z) - way * PlayerSimulation.Planar(c.To - c.Position).magnitude / Mathf.Max(0.05f, 1f - c.Progress);
                        }
                    }
                    c.Height = Mathf.Lerp(c.FromHeight, 0f, c.Progress) + Mathf.Sin(c.Progress * Mathf.PI) * ChunkArc * Mathf.Min(1f, c.Range / 3f);
                    done = c.Progress >= 1f - Epsilon;
                }
                CarryPassengers(c, before);
                if (!done) continue;
                bool again = c.BouncesLeft > 0;
                if (!again) _chunks.RemoveAt(i--);
                LandChunk(owner, c);
                if (!again) continue;
                c.BouncesLeft--; // Ricochet: like a stone on the water
                c.Range = Mathf.Max(1.5f, c.Range * 0.6f);
                Fling(c, c.Direction);
            }
        }

        void TearOut(ChunkState c)
        {
            c.Phase = ChunkPhase.Carried;
            c.Time = 0f;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p.Id == c.OwnerId || p.State != PlayerLifeState.Alive || p.Action == PlayerAction.Dash || Mathf.Abs(p.Position.y - c.Position.y) > 0.6f) continue;
                Vector3 off = p.Position - c.Position;
                if (Mathf.Abs(off.x) <= c.Half && Mathf.Abs(off.z) <= c.Half) { c.Riders.Add(p.Id); p.CreditTo(c.OwnerId); }
            }
            if (Terrain == null) return;
            for (int n = 0; n < c.Cells.Count; n++) TryPlaceCell(Terrain, c.OwnerId, c.Cells[n].x, c.Cells[n].y, TemporaryKind.Hole, c.HoleSeconds, ChunkHoles);
        }

        // They walk on it; past the edge, or dashing, they are off.
        void CarryPassengers(ChunkState c, Vector3 before)
        {
            for (int n = c.Riders.Count - 1; n >= 0; n--)
            {
                var p = GetPlayer(c.Riders[n]);
                Vector3 off = p != null ? PlayerSimulation.Planar(p.Position - before) : Vector3.zero;
                if (p == null || p.State != PlayerLifeState.Alive || p.Action == PlayerAction.Dash || Mathf.Abs(off.x) > c.Half + ChunkEdge || Mathf.Abs(off.z) > c.Half + ChunkEdge)
                {
                    c.Riders.RemoveAt(n);
                    if (p != null && p.State == PlayerLifeState.Alive) SetDown(c, p);
                    continue;
                }
                p.StandAt(new Vector3(c.Position.x + off.x, c.Position.y + c.Height, c.Position.z + off.z));
                p.Lifted = true;
                p.CreditTo(c.OwnerId);
            }
        }

        /// <summary>Landed on a hole of this spell, it closes it.</summary>
        void FillHoles(ChunkState c)
        {
            float reach = c.Half - ChunkEdge;
            for (int i = 0; i < _temporaries.Length; i++)
            {
                var t = _temporaries[i];
                if (t.Used && t.Kind == TemporaryKind.Hole && t.Cx + 1 > c.Position.x - reach && t.Cx < c.Position.x + reach && t.Cz + 1 > c.Position.z - reach && t.Cz < c.Position.z + reach) ExpireTemporary(Terrain, i);
            }
        }

        void LandChunk(PlayerSimulation owner, ChunkState c)
        {
            c.Height = 0f;
            Vector3 at = c.Position;
            if (c.Real) FillHoles(c);
            if (Terrain != null && c.Real && !OverGround(at)) // over the void it floats for a while
            {
                int x = Mathf.RoundToInt(at.x), z = Mathf.RoundToInt(at.z);
                for (int cz = z - 1; cz <= z; cz++) for (int cx = x - 1; cx <= x; cx++) TryPlaceCell(Terrain, c.OwnerId, cx, cz, TemporaryKind.Slab, c.FloatSeconds, ChunkSlabs);
                for (int n = 0; n < c.Riders.Count; n++) // the raft lies on the cells: who stood at the edge is brought back on it
                {
                    var p = GetPlayer(c.Riders[n]);
                    p.StandAt(new Vector3(Mathf.Clamp(p.Position.x, x - RaftInside, x + RaftInside), p.Position.y, Mathf.Clamp(p.Position.z, z - RaftInside, z + RaftInside)));
                }
            }
            at = OnGround(at);
            int first = -1;
            var riders = new List<int>(c.Riders);
            c.Riders.Clear();
            for (int n = 0; n < riders.Count; n++)
            {
                var p = GetPlayer(riders[n]);
                SetDown(c, p);
                if (LotBlow(c, p, c.PassengerDamage * c.Damage / Mathf.Max(0.01f, owner.Kit.Stats(c.Carrier).GetBase(StatIds.SpellDamage)), 0f, c.Direction) && first < 0) first = p.Id;
            }
            BreakShadowsAlong(owner.Id, at, at, c.Half);
            float nearest = float.MaxValue;
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p == owner || p.State != PlayerLifeState.Alive || p.Lifted || riders.Contains(p.Id)) continue;
                Vector3 off = PlayerSimulation.Planar(p.Position - at);
                float x = Mathf.Max(0f, Mathf.Abs(off.x) - c.Half), z = Mathf.Max(0f, Mathf.Abs(off.z) - c.Half);
                if (x * x + z * z > p.HitRadius * p.HitRadius) continue;
                if (LotBlow(c, p, c.Damage, c.Knockback, Flat(off, c.Direction)) && off.magnitude < nearest) { nearest = off.magnitude; first = p.Id; }
            }
            LotMoment(c, first, first >= 0 ? GetPlayer(first).Position : at, c.Direction, c.Damage, c.Half);
        }
    }
}
