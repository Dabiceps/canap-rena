using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Miroir: a plate of ice standing across the aim. Solid: nobody goes through, the caster neither, walking, dashing or pushed. Returns the shots and the thrown discs that meet it (the caster's too); four of them, or four blows, break it.</summary>
    public sealed class MirrorState : LotObject
    {
        /// <summary>Faces the way it was cast (the shots of the caster arrive on its back).</summary>
        public Vector3 Normal;
        public float HalfWidth, Remaining;
        public int ShotsLeft;
        internal override float Size { get => HalfWidth; set => HalfWidth = value; }
        internal override float Body => HalfWidth * 0.6f;
        internal override void Absorb(float damage, float share) { base.Absorb(damage, share); ShotsLeft += 2; }
        public Vector3 Side => new Vector3(Normal.z, 0f, -Normal.x);
    }

    public sealed partial class GameplayWorld
    {
        readonly List<MirrorState> _mirrors = new List<MirrorState>(2);
        public IReadOnlyList<MirrorState> Mirrors => _mirrors;
        const float MirrorDistance = 2f, MirrorHalfWidth = 1.5f;
        /// <summary>Half of the thickness a body meets, how high the plate stands, how fast it pushes out who stood where it came up (m/s), how far a disc sent back flies at least (m).</summary>
        const float MirrorThickness = 0.15f, MirrorHeight = 1.8f, MirrorShove = 6f, MirrorDiscFlight = 4f, MirrorDiscRadius = 0.35f;
        public const int MirrorShots = 4;

        internal void CastMirror(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, float seconds)
        {
            BeginSpell(carrier, out _);
            Vector3 n = PlayerSimulation.Planar(aim);
            n = n.sqrMagnitude > Epsilon ? n.normalized : caster.Facing;
            _mirrors.RemoveAll(m => m.OwnerId == caster.Id && m.Generation == 0);
            var mirror = new MirrorState
            {
                Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Normal = n, Direction = n, Position = caster.Position + n * MirrorDistance,
                HalfWidth = MirrorHalfWidth, Remaining = seconds > 0f ? seconds : 5f, ShotsLeft = MirrorShots,
            };
            mirror.Launch = mirror.Id;
            mirror.Damage = caster.Kit.Stats(carrier).Get(StatIds.SpellDamage, tags) * _castFactor;
            _mirrors.Add(mirror);
            EndSpell(caster, carrier, tags, aim, mirror.Damage, mirror.Id);
        }

        /// <summary>The child of the plate: a small one stands across the way, for two shots and half the time.</summary>
        internal bool CopyMirror(PlayerSimulation owner, in SpawnRequest r)
        {
            Vector3 dir = Flat(r.Direction, owner.Facing);
            var plate = StandingChild(owner, in r, ChildPlace(in r, MirrorDistance, 1.2f), dir, new MirrorState { Normal = dir, ShotsLeft = 2 });
            if (LaneBlocked(plate.Position)) plate.Position = r.Position;
            plate.HalfWidth = Mathf.Max(0.4f, MirrorHalfWidth * plate.Scale);
            plate.Remaining = (owner.Kit.Spell(Carriers.SpellSlot(r.Carrier))?.duration ?? 5f) * 0.5f;
            _mirrors.Add(plate);
            return true;
        }

        /// <summary>Laisse and Satellites: the plate goes round its caster, always across the way out.</summary>
        void MoveMirror(MirrorState m, PlayerSimulation owner, float dt)
        {
            float turn = LotTurn(owner, m, dt) + (Orbits(owner, m) ? StandingOrbitSpeed * dt : 0f);
            if (turn == 0f) return;
            var by = Quaternion.AngleAxis(turn, Vector3.up);
            m.Position = owner.Position + by * PlayerSimulation.Planar(m.Position - owner.Position);
            m.Normal = m.Direction = by * m.Normal;
        }

        void StepMirrors(float dt)
        {
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                var owner = GetPlayer(m.OwnerId);
                m.Remaining -= dt;
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || m.Remaining <= Epsilon) { BreakMirror(i--, -1); continue; }
                m.Age += dt;
                MoveMirror(m, owner, dt);
                LotGrow(owner, m, dt * WaitGrowth, 2f);
                LotSow(owner, m, dt * WaitSowing);
                for (int k = 0; k < _projectiles.Count && m.ShotsLeft > 0; k++) ReflectIfMet(m, _projectiles[k], dt);
                if (m.ShotsLeft <= 0) { BreakMirror(i--, -1); continue; }
            }
        }

        static bool MirrorAtHeightOf(MirrorState m, float y) => m.ShotsLeft > 0 && Mathf.Abs(y - m.Position.y) < MirrorHeight;

        /// <summary>Does a plate stand across this way? <paramref name="radius"/>: of what goes there.</summary>
        internal bool CrossesMirror(Vector3 from, Vector3 to, float radius)
        {
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                if (!MirrorAtHeightOf(m, from.y)) continue;
                Vector3 a = PlayerSimulation.Planar(from - m.Position), b = PlayerSimulation.Planar(to - m.Position);
                float s0 = Vector3.Dot(a, m.Normal), s1 = Vector3.Dot(b, m.Normal);
                if (s0 >= 0f == s1 >= 0f) continue;
                if (Mathf.Abs(Vector3.Dot(Vector3.Lerp(a, b, s0 / (s0 - s1)), m.Side)) < m.HalfWidth + radius) return true;
            }
            return false;
        }

        /// <summary>
        /// The move of a body, held on its side of the plates: it slides along them and around their ends. Who stood where one came up is
        /// pushed out little by little. <paramref name="normal"/>: of the plate it leans on, zero if none.
        /// </summary>
        internal Vector3 HoldAtMirrors(Vector3 from, Vector3 move, float bodyRadius, float dt, out Vector3 normal)
        {
            normal = Vector3.zero;
            Vector3 to = from + move;
            float reach = bodyRadius + MirrorThickness;
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                if (!MirrorAtHeightOf(m, from.y)) continue;
                Vector3 a = PlayerSimulation.Planar(from - m.Position), b = PlayerSimulation.Planar(to - m.Position);
                float s0 = Vector3.Dot(a, m.Normal), s1 = Vector3.Dot(b, m.Normal), l0 = Vector3.Dot(a, m.Side), l1 = Vector3.Dot(b, m.Side), side = s0 >= 0f ? 1f : -1f;
                bool crosses = s1 >= 0f != s0 >= 0f && Mathf.Abs(Mathf.Lerp(l0, l1, s0 / (s0 - s1))) < m.HalfWidth + reach;
                if (crosses || Mathf.Abs(l1) <= m.HalfWidth)
                {
                    if (!crosses && Mathf.Abs(s1) >= reach || !crosses && s1 >= 0f != s0 >= 0f) continue;
                    float least = Mathf.Min(reach, Mathf.Abs(s0) + MirrorShove * dt);
                    if (!crosses && Mathf.Abs(s1) >= least) continue;
                    to += m.Normal * (side * least - s1);
                    normal = m.Normal * side;
                    continue;
                }
                // beyond an end: round it
                Vector3 end = m.Side * (l1 > 0f ? m.HalfWidth : -m.HalfWidth), off = b - end;
                float far = off.magnitude, wanted = Mathf.Min(reach, (a - end).magnitude + MirrorShove * dt);
                if (far >= wanted || far < Epsilon) continue;
                normal = off / far;
                to += normal * (wanted - far);
            }
            return new Vector3(to.x - from.x, move.y, to.z - from.z);
        }

        /// <summary>A blow that reaches a plate cracks it, once per blow; the last one breaks it (StepMirrors).</summary>
        void StrikeMirrors(PlayerSimulation attacker, float range, float halfArc)
        {
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                if (!MirrorAtHeightOf(m, attacker.Position.y) || attacker.HasStrikeHit(~m.Id)) continue; // ~: never the id of a player
                Vector3 from = PlayerSimulation.Planar(attacker.Position - m.Position), way = PlayerSimulation.Planar(attacker.ActionDirection).normalized;
                float s = Vector3.Dot(from, m.Normal), l = Vector3.Dot(from, m.Side), toward = -Vector3.Dot(way, m.Normal) * (s >= 0f ? 1f : -1f);
                // straight ahead, or the nearest point of the plate if it is in the arc
                float ahead = toward > 0.01f ? Mathf.Abs(s) / toward : float.MaxValue;
                Vector3 at = m.Side * Mathf.Clamp(l, -m.HalfWidth, m.HalfWidth);
                bool met = (at - from).magnitude <= range && Vector3.Angle(way, at - from) <= halfArc;
                if (ahead <= range && Mathf.Abs(Vector3.Dot(from + way * ahead, m.Side)) <= m.HalfWidth) { met = true; at = from + way * ahead; }
                if (!met) continue;
                attacker.RegisterStrikeHit(~m.Id);
                CrackMirror(m, m.Position + at, m.Normal * (s >= 0f ? 1f : -1f));
            }
        }

        /// <summary>Miroir, SORTS_V3 §3: every return is the strong moment of the plate. Its cards act at the place of the return.</summary>
        void MirrorMoment(MirrorState m, Vector3 at, Vector3 direction, float damage)
            => LotMoment(m, -1, at, direction, damage);

        void CrackMirror(MirrorState m, Vector3 at, Vector3 direction)
        {
            m.ShotsLeft--;
            Emit(new GameplayEvent(GameplayEventKind.SpellMoment, m.OwnerId, -1, m.Id, m.Tags, at, direction, m.ShotsLeft));
        }

        /// <summary>
        /// A disc that meets a plate goes back the way it came, on its way out as on its way home. It stays its owner's: it lands a little further, where
        /// it can be picked up or called again. True when it was sent back.
        /// </summary>
        bool ReflectDisc(DiscState disc, Vector3 next, WeaponDefinition weapon)
        {
            for (int i = 0; i < _mirrors.Count; i++)
            {
                var m = _mirrors[i];
                if (!MirrorAtHeightOf(m, disc.Position.y)) continue;
                Vector3 a = PlayerSimulation.Planar(disc.Position - m.Position), b = PlayerSimulation.Planar(next - m.Position);
                float s0 = Vector3.Dot(a, m.Normal), s1 = Vector3.Dot(b, m.Normal);
                if (s0 >= 0f == s1 >= 0f || Mathf.Abs(Vector3.Dot(Vector3.Lerp(a, b, s0 / (s0 - s1)), m.Side)) > m.HalfWidth + MirrorDiscRadius) continue;
                disc.Direction = Vector3.Reflect(disc.Direction, m.Normal).normalized;
                disc.Position = next + m.Normal * ((s0 >= 0f ? Mathf.Max(0.02f, -s1) : Mathf.Min(-0.02f, -s1)) - s1); // as far on this side
                if (disc.Phase == DiscPhase.Returning) { disc.Phase = DiscPhase.Out; disc.Travelled = weapon.range; disc.HitIds.Clear(); }
                disc.Travelled = Mathf.Min(disc.Travelled, Mathf.Max(0f, weapon.range - MirrorDiscFlight));
                CrackMirror(m, disc.Position, disc.Direction);
                MirrorMoment(m, disc.Position, disc.Direction, 0f);
                return true;
            }
            return false;
        }

        void ReflectIfMet(MirrorState m, ProjectileState p, float dt)
        {
            if (!p.Alive) return;
            Vector3 d = PlayerSimulation.Planar(p.Direction);
            float travelled = p.Speed * dt;
            float s1 = Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Normal);
            float s0 = s1 - Vector3.Dot(d, m.Normal) * travelled;
            if (s0 * s1 > 0f || (s0 == 0f && s1 == 0f)) return;
            if (Mathf.Abs(Vector3.Dot(PlayerSimulation.Planar(p.Position - m.Position), m.Side)) > m.HalfWidth + p.Radius) return;
            p.Direction = (p.Direction - 2f * Vector3.Dot(p.Direction, m.Normal) * m.Normal).normalized;
            p.Position -= m.Normal * (2f * s1);
            p.Returning = false;
            if (p.OwnerId != m.OwnerId) p.OwnerId = m.OwnerId; // the shot of an enemy goes back as the caster's
            p.IgnoreTargetId = p.OwnerId;
            CrackMirror(m, p.Position, p.Direction);
            MirrorMoment(m, p.Position, p.Direction, p.Damage);
        }

        void BreakMirror(int index, int byPlayerId)
        {
            var m = _mirrors[index];
            _mirrors.RemoveAt(index);
            Emit(new GameplayEvent(GameplayEventKind.Explosion, m.OwnerId, byPlayerId, m.Id, m.Tags, m.Position, m.Normal, m.HalfWidth));
        }

        void ClearMirrors() => _mirrors.Clear();
    }
}
