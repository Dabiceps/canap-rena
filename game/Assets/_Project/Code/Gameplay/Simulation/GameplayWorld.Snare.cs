using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A flake lies on the ground: the first who walks on it is frozen (Collet). The duration of the asset is how long it waits.</summary>
    [Serializable]
    public sealed class SnareShape : SpellShape
    {
        public float armSeconds = 0.6f;
        public float freezeSeconds = 0.8f;
        [Tooltip("Flakes of one player at the same time, those of the cards not counted.")]
        public int atMost = 2;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastSnare(caster, carrier, tags, aim, this);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopySnare(owner, in request, this);
    }

    /// <summary>Collet: always seen. A dash goes over it.</summary>
    public sealed class SnareState : LotObject
    {
        public float Radius, ArmLeft, Remaining;
        public bool Armed => ArmLeft <= 0f;
        internal float Freeze, Turn;
        internal override float Size { get => Radius; set => Radius = value; }
        internal override float Body => Radius;
        internal int BouncesLeft, SparedId = -1;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<SnareState> _snares = new List<SnareState>(4);
        public IReadOnlyList<SnareState> Snares => _snares;
        const float SnareAround = 1.5f, SnareCreep = 1.2f, SnareCreepReach = 3f, SnareHop = 2.5f, SnareHeight = 0.6f;

        internal void CastSnare(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, SnareShape shape)
        {
            BeginSpell(carrier, out _);
            float reach = caster.Kit.Stats(carrier).Get(StatIds.SpellRange, tags);
            var snare = CastLot(caster, carrier, tags, StandingPlace(caster.Position, caster.Position + aim * reach), aim, new SnareState());
            int mine = 0;
            for (int i = _snares.Count - 1; i >= 0; i--) if (_snares[i].OwnerId == caster.Id && _snares[i].Generation == 0 && ++mine >= shape.atMost) _snares.RemoveAt(i);
            LaySnare(caster, snare, shape);
            EndSpell(caster, carrier, tags, aim, snare.Damage, snare.Id);
        }

        internal bool CopySnare(PlayerSimulation owner, in SpawnRequest r, SnareShape shape)
        {
            float reach = owner.Kit.Stats(r.Carrier).Get(StatIds.SpellRange, r.Tags);
            Vector3 at = StandingPlace(r.Position, ChildPlace(in r, reach, SnareAround));
            LaySnare(owner, ChildLot(owner, in r, at, r.Direction, new SnareState { SparedId = _impactTargetId }), shape);
            return true;
        }

        void LaySnare(PlayerSimulation owner, SnareState s, SnareShape shape)
        {
            s.Radius = LotRadius(owner, s.Carrier, s.Tags, s);
            s.ArmLeft = shape.armSeconds;
            s.Remaining = owner.Kit.Spell(Carriers.SpellSlot(s.Carrier))?.duration ?? 8f;
            s.Freeze = shape.freezeSeconds * Mathf.Lerp(0.5f, 1f, s.Scale);
            s.BouncesLeft = LotBounces(owner, s);
            s.Turn = owner.Kit.Stats(s.Carrier).Get(StatIds.SeekTurnRate, s.Tags);
            _snares.Add(s);
        }

        void StepSnares(float dt)
        {
            for (int i = 0; i < _snares.Count; i++)
            {
                var s = _snares[i];
                s.Age += dt;
                s.Remaining -= dt;
                if (LotOwnerGone(s) || s.Remaining <= Epsilon || !OverGround(s.Position)) { _snares.RemoveAt(i--); continue; }
                var owner = GetPlayer(s.OwnerId);
                TurnAround(owner, s, LotTurn(owner, s, dt), true); // Laisse: it slides round its caster with the aim
                LotGrow(owner, s, dt * WaitGrowth, 2f);
                LotSow(owner, s, dt * WaitSowing);
                if (s.ArmLeft > 0f) { s.ArmLeft = Mathf.Max(0f, s.ArmLeft - dt); continue; }
                if (!HazardsEnabled) continue;
                if (s.Turn > 0f) // Tête chercheuse: it creeps toward who comes near
                {
                    var prey = NearestAround(s.OwnerId, s.Position, SnareCreepReach);
                    if (prey != null) s.Position = StandingPlace(s.Position, Vector3.MoveTowards(s.Position, new Vector3(prey.Position.x, s.Position.y, prey.Position.z), SnareCreep * dt));
                }
                for (int t = 0; t < _players.Count; t++)
                {
                    var target = _players[t];
                    if (target.Id == s.OwnerId || target.Id == s.SparedId || target.State != PlayerLifeState.Alive || target.Action == PlayerAction.Dash || target.IsInvulnerable) continue;
                    if (JetOf(target.Id) != null || target.Lifted || Mathf.Abs(target.Position.y - s.Position.y) > SnareHeight) continue;
                    if (PlayerSimulation.Planar(target.Position - s.Position).magnitude > s.Radius + target.Tuning.bodyRadius * 0.5f) continue;
                    if (!SpringSnare(s, target)) { _snares.Remove(s); i--; }
                    break;
                }
            }
        }

        /// <summary>It closes on somebody. True when it goes on living (Ricochet: it hops further and waits again).</summary>
        bool SpringSnare(SnareState s, PlayerSimulation target)
        {
            Vector3 dir = Flat(target.Position - s.Position, s.Direction);
            if (LotBlow(s, target, s.Damage, 0f, dir))
            {
                target.Freeze(new StatusRequest { SourceId = s.OwnerId, TargetId = target.Id, StatusId = StatusSet.FrozenId, Tags = AugTag.FROST, LockDuration = s.Freeze });
                LotMoment(s, target.Id, target.Position, dir, s.Damage);
            }
            if (s.BouncesLeft <= 0) return false;
            s.BouncesLeft--;
            var next = NearestOther(s.OwnerId, target.Id, s.Position);
            s.Direction = next != null ? Flat(next.Position - s.Position, s.Direction) : s.Direction;
            s.Position = StandingPlace(s.Position, s.Position + s.Direction * SnareHop);
            s.ArmLeft = 0.6f;
            return true;
        }

        PlayerSimulation NearestOther(int ownerId, int butId, Vector3 from)
        {
            PlayerSimulation best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                float sqr = PlayerSimulation.Planar(p.Position - from).sqrMagnitude;
                if (p.Id == ownerId || p.Id == butId || p.State != PlayerLifeState.Alive || sqr >= bestSqr) continue;
                best = p; bestSqr = sqr;
            }
            return best;
        }
    }
}
