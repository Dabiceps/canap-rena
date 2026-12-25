using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>The caster surfs and pushes who he meets in front of him; when he stops, they fly on (Glisse). Speed and duration of the asset = the ride, radius = half the width of the wave.</summary>
    [Serializable]
    public sealed class SurfShape : SpellShape
    {
        [Tooltip("People carried at the same time.")]
        public int atMost = 2;
        [Tooltip("Degrees per second the stick turns it.")]
        public float turnSpeed = 220f;
        [Tooltip("A tap still rides this long (s).")]
        public float shortest = 0.25f;
        internal override bool Held => true;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastSurf(caster, carrier, tags, aim, this);
        internal override bool Refuses(string cardId) => cardId == "AUG_ELEM_WATER"; // it is water already
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopySurf(owner, in request, this);
    }

    /// <summary>Glisse: the wave under the caster. A ghost is a small wave alone, made by a card.</summary>
    public sealed class SurfState : LotObject
    {
        public bool Ghost;
        public float HalfWidth, Remaining, Speed;
        public IReadOnlyList<int> Riders => Carried;
        internal readonly List<int> Carried = new List<int>(2);
        internal readonly List<int> Let = new List<int>(2); // got off: left alone
        internal int AtMost, BouncesLeft;
        internal float TurnSpeed, Shortest;
        internal bool Broken;
        internal Vector3 Last;
        internal override float Size { get => HalfWidth; set => HalfWidth = value; }
        internal override float Body => HalfWidth;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<SurfState> _surfs = new List<SurfState>(4);
        public IReadOnlyList<SurfState> Surfs => _surfs;
        const float SurfFront = 0.95f, SurfReach = 0.45f, SurfLost = 1.8f, SurfBlocked = 0.3f, SurfGhostShare = 0.35f;

        /// <summary>The ride of this player, null when he walks.</summary>
        public SurfState SurfOf(int playerId)
        {
            for (int i = 0; i < _surfs.Count; i++) if (_surfs[i].OwnerId == playerId && !_surfs[i].Ghost) return _surfs[i];
            return null;
        }

        internal void CastSurf(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, SurfShape shape)
        {
            BeginSpell(carrier, out _);
            _surfs.RemoveAll(s => s.OwnerId == caster.Id && !s.Ghost);
            var wave = CastLot(caster, carrier, tags, caster.Position, aim, new SurfState());
            SetSurf(caster, wave, shape);
            EndSpell(caster, carrier, tags, aim, wave.Damage, wave.Id);
        }

        internal bool CopySurf(PlayerSimulation owner, in SpawnRequest r, SurfShape shape)
        {
            var wave = ChildLot(owner, in r, StandingPlace(r.Position, ChildPlace(in r, 0.8f, 0.6f)), r.Direction, new SurfState { Ghost = true });
            SetSurf(owner, wave, shape);
            wave.Remaining *= _echoing ? 0.6f : SurfGhostShare;
            if (_impactTargetId >= 0) wave.Let.Add(_impactTargetId); // already sent away
            return true;
        }

        void SetSurf(PlayerSimulation owner, SurfState s, SurfShape shape)
        {
            var stats = owner.Kit.Stats(s.Carrier);
            s.HalfWidth = LotRadius(owner, s.Carrier, s.Tags, s);
            s.Speed = stats.Get(StatIds.SpellSpeed, s.Tags);
            s.Remaining = owner.Kit.Spell(Carriers.SpellSlot(s.Carrier))?.duration ?? 1f;
            s.AtMost = shape.atMost; s.TurnSpeed = shape.turnSpeed; s.Shortest = shape.shortest;
            s.BouncesLeft = LotBounces(owner, s);
            s.Last = s.Position;
            _surfs.Add(s);
        }

        /// <summary>Speed of the ride of this player this step; the walking stick turns it.</summary>
        internal bool TrySurf(PlayerSimulation player, Vector3 move, float dt, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            var s = SurfOf(player.Id);
            if (s == null || s.Broken) return false;
            if (move.sqrMagnitude <= Epsilon) SeekSurf(s, dt);
            else s.Direction = Vector3.RotateTowards(s.Direction, move.normalized, s.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            velocity = s.Direction * s.Speed;
            return true;
        }

        /// <summary>Tête chercheuse: hands off the stick, it goes to the nearest one in front.</summary>
        void SeekSurf(SurfState s, float dt)
        {
            float turn = LotSeek(GetPlayer(s.OwnerId), s);
            if (turn <= 0f || s.Carried.Count > 0) return;
            var prey = NearestAround(s.OwnerId, s.Position, 8f);
            if (prey == null || s.Let.Contains(prey.Id)) return;
            Vector3 to = Flat(prey.Position - s.Position, s.Direction);
            if (Vector3.Angle(s.Direction, to) < 80f) s.Direction = Vector3.RotateTowards(s.Direction, to, turn * Mathf.Deg2Rad * dt, 0f).normalized;
        }

        void StepSurfs(float dt)
        {
            for (int i = 0; i < _surfs.Count; i++)
            {
                var s = _surfs[i];
                var owner = GetPlayer(s.OwnerId);
                if (owner == null || owner.IsRemoved) { _surfs.RemoveAt(i--); continue; }
                bool stop = s.Broken || owner.State != PlayerLifeState.Alive;
                Vector3 before = s.Last;
                float turned = LotTurn(owner, s, dt); // Laisse: the wave leans with the aim, and throws who it carries where he aims
                if (turned != 0f) s.Direction = Quaternion.AngleAxis(turned, Vector3.up) * s.Direction;
                if (s.Ghost)
                {
                    SeekSurf(s, dt);
                    Vector3 next = s.Position + s.Direction * (s.Speed * dt);
                    if (LaneBlocked(next + s.Direction * 0.4f)) stop |= !TurnSurf(s, next);
                    else s.Position = OnGround(next);
                }
                else
                {
                    s.Position = owner.Position;
                    stop |= owner.Statuses.IsLocked || owner.IsStunned || owner.Action == PlayerAction.Dash;
                    if (s.Age > 0f && !stop && Vector3.Dot(s.Position - before, s.Direction) < s.Speed * dt * SurfBlocked && owner.FreezeRemaining <= 0f) stop |= !TurnSurf(s, s.Position + s.Direction * 0.2f); // a wall
                    bool held = (owner.SpellsHeld & 1 << Carriers.SpellSlot(s.Carrier)) != 0;
                    stop |= !held && s.Age >= s.Shortest - Epsilon;
                }
                float ridden = PlayerSimulation.Planar(s.Position - before).magnitude;
                LotGrow(owner, s, ridden, 2f);
                LotSow(owner, s, ridden);
                s.Last = s.Position;
                s.Age += dt;
                s.Remaining -= dt;
                stop |= s.Remaining <= Epsilon;
                BreakShadowsAlong(s.OwnerId, before, s.Position, s.HalfWidth);
                TakeAboard(s, owner);
                Carry(s);
                for (int k = 0; k < _sliders.Count; k++)
                    if (!_sliders[k].Moving && PlayerSimulation.Planar(_sliders[k].Position - s.Position).magnitude < SurfFront + _sliders[k].Radius) LaunchSlider(_sliders[k], owner, s.Direction, _sliders[k].BaseSpeed);
                if (!stop) continue;
                _surfs.RemoveAt(i--);
                LetGo(s);
            }
        }

        // Ricochet: off the wall instead of stopping.
        bool TurnSurf(SurfState s, Vector3 next)
        {
            if (s.BouncesLeft <= 0) return false;
            s.BouncesLeft--;
            Vector3 nose = next + s.Direction * 0.5f;
            bool x = LineBlocked(new Vector3(nose.x, nose.y, s.Position.z)), z = LineBlocked(new Vector3(s.Position.x, nose.y, nose.z));
            if (!x && !z) x = z = true;
            s.Direction = new Vector3(x ? -s.Direction.x : s.Direction.x, 0f, z ? -s.Direction.z : s.Direction.z).normalized;
            s.Remaining = Mathf.Max(s.Remaining, 0.4f);
            return true;
        }

        void TakeAboard(SurfState s, PlayerSimulation owner)
        {
            for (int t = 0; t < _players.Count && s.Carried.Count < s.AtMost; t++)
            {
                var p = _players[t];
                if (p == owner || p.State != PlayerLifeState.Alive || p.Lifted || p.IsInvulnerable || p.Action == PlayerAction.Dash || s.Carried.Contains(p.Id) || s.Let.Contains(p.Id)) continue;
                Vector3 off = PlayerSimulation.Planar(p.Position - s.Position);
                float along = Vector3.Dot(off, s.Direction), side = (off - s.Direction * along).magnitude;
                if (along < -0.3f || along > SurfReach + p.HitRadius + 0.4f || side > s.HalfWidth + p.HitRadius) continue;
                if (p.IsParrying) { p.ParrySucceeded(owner, s.Tags, s.Id); s.Let.Add(p.Id); s.Broken = true; continue; }
                s.Carried.Add(p.Id);
                p.CreditTo(owner.Id);
            }
        }

        // In front of the wave, side by side. A dash or a wall takes them off.
        void Carry(SurfState s)
        {
            Vector3 across = new Vector3(s.Direction.z, 0f, -s.Direction.x);
            for (int n = s.Carried.Count - 1; n >= 0; n--)
            {
                var p = GetPlayer(s.Carried[n]);
                Vector3 place = s.Position + s.Direction * SurfFront + across * (s.Carried.Count < 2 ? 0f : n == 0 ? 0.45f : -0.45f);
                Vector3 to = PlayerSimulation.Planar(place - p.Position);
                if (p.State != PlayerLifeState.Alive || p.Action == PlayerAction.Dash || to.magnitude > SurfLost) { s.Carried.RemoveAt(n); s.Let.Add(p.Id); continue; }
                p.Pull(to);
                p.CreditTo(s.OwnerId);
            }
        }

        void LetGo(SurfState s)
        {
            var riders = new List<int>(s.Carried);
            var thrower = GetPlayer(s.OwnerId);
            if (thrower != null && LeashHeld(thrower, s)) s.Direction = Flat(thrower.Aim, s.Direction);
            s.Carried.Clear();
            Vector3 front = s.Position + s.Direction * SurfFront;
            int touched = 0;
            for (int n = 0; n < riders.Count; n++)
            {
                var p = GetPlayer(riders[n]);
                if (p == null || p.State != PlayerLifeState.Alive || !LotBlow(s, p, s.Damage, s.Knockback, s.Direction)) continue;
                touched++;
                LotMoment(s, p.Id, p.Position, s.Direction, s.Damage);
            }
            if (touched == 0 && OverGround(s.Position)) LotMoment(s, -1, front, s.Direction, s.Damage);
        }
    }
}
