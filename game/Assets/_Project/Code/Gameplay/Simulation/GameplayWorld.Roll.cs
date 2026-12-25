using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>The caster stands still and tips the whole arena with the aim; everybody else slides (Roulis). Speed of the asset = the slide, duration = how long at most.</summary>
    [Serializable]
    public sealed class RollShape : SpellShape
    {
        [Tooltip("Seconds to reach the full slope.")]
        public float tiltSeconds = 0.4f;
        [Tooltip("Degrees per second the aim turns the slope.")]
        public float turnSpeed = 240f;
        [Tooltip("Radius of the small slope a card makes, before its scale (m).")]
        public float copyRadius = 4f;
        internal override bool Held => true;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastRoll(caster, carrier, tags, aim, this);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyRoll(owner, in request, this);
    }

    /// <summary>Roulis: <see cref="LotObject.Direction"/> = down the slope.</summary>
    public sealed class RollState : LotObject
    {
        /// <summary>0 to 1.</summary>
        public float Strength;
        public float Remaining;
        /// <summary>0 = the whole arena; else a small slope around Position.</summary>
        public float Radius;
        public bool Ending;
        internal float Speed, TiltSeconds, TurnSpeed;
        internal bool Peaked, Broken;
        /// <summary>A small slope grows wider, the one of the whole arena steeper.</summary>
        internal override float Size { get => Radius > 0f ? Radius : Speed; set { if (Radius > 0f) Radius = value; else Speed = value; } }
        internal override float Body => Radius * 0.5f;
        internal readonly List<int> Bumped = new List<int>(4);
    }

    public sealed partial class GameplayWorld
    {
        /// <summary>Degrees the picture tips at full slope. Keep it small (seasickness): only the presentation reads it, the slide does not depend on it.</summary>
        public const float RollDegrees = 3f;
        readonly List<RollState> _rolls = new List<RollState>(4);
        public IReadOnlyList<RollState> Rolls => _rolls;
        /// <summary>Slope of the whole arena: the way down, length 0 to 1.</summary>
        public Vector3 Tilt { get; private set; }
        const float RollCopySeconds = 0.9f, RollCopyFactor = 0.7f, RollStuck = 0.35f, RollFrom = 0.6f, RollMostSpeed = 1.3f, RollPeakReach = 8f, RollGather = 5f, RollGatherAngle = 40f, RollLeashWalk = 0.55f;

        /// <summary>The slope this player holds, null when he does not.</summary>
        public RollState RollOf(int playerId)
        {
            for (int i = 0; i < _rolls.Count; i++) if (_rolls[i].OwnerId == playerId && _rolls[i].Radius <= 0f && !_rolls[i].Ending) return _rolls[i];
            return null;
        }

        internal void CastRoll(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, RollShape shape)
        {
            BeginSpell(carrier, out _);
            _rolls.RemoveAll(r => r.OwnerId == caster.Id && r.Radius <= 0f);
            var roll = CastLot(caster, carrier, tags, caster.Position, aim, new RollState());
            SetRoll(caster, roll, shape);
            EndSpell(caster, carrier, tags, aim, roll.Damage, roll.Id);
        }

        internal bool CopyRoll(PlayerSimulation owner, in SpawnRequest r, RollShape shape)
        {
            var roll = ChildLot(owner, in r, ChildPlace(in r, 3f, 2f), r.Direction, new RollState());
            SetRoll(owner, roll, shape);
            roll.Radius = Mathf.Max(0.5f, shape.copyRadius * roll.Scale);
            roll.Remaining = RollCopySeconds + shape.tiltSeconds;
            roll.Speed *= RollCopyFactor;
            return true;
        }

        void SetRoll(PlayerSimulation owner, RollState r, RollShape shape)
        {
            r.Speed = owner.Kit.Stats(r.Carrier).Get(StatIds.SpellSpeed, r.Tags);
            r.Remaining = owner.Kit.Spell(Carriers.SpellSlot(r.Carrier))?.duration ?? 2.5f;
            r.TiltSeconds = Mathf.Max(0.05f, shape.tiltSeconds);
            r.TurnSpeed = shape.turnSpeed;
            _rolls.Add(r);
        }

        /// <summary>Speed of the slide at this place, and the strongest slope that makes it. <paramref name="playerId"/> -1 = a thing.</summary>
        Vector3 SlopeAt(Vector3 at, int playerId, out RollState by)
        {
            by = null;
            Vector3 sum = Vector3.zero;
            float most = 0f;
            for (int i = 0; i < _rolls.Count; i++)
            {
                var r = _rolls[i];
                if (r.OwnerId == playerId || r.Radius > 0f && PlayerSimulation.Planar(at - r.Position).magnitude > r.Radius) continue;
                sum += r.Direction * (r.Speed * r.Strength);
                if (r.Strength * r.Speed > most) { most = r.Strength * r.Speed; by = r; }
            }
            return by != null ? Vector3.ClampMagnitude(sum, by.Speed * RollMostSpeed) : sum;
        }

        void StepRolls(float dt)
        {
            Vector3 tilt = Vector3.zero;
            for (int i = 0; i < _rolls.Count; i++)
            {
                var r = _rolls[i];
                var owner = GetPlayer(r.OwnerId);
                if (owner == null || owner.IsRemoved) { _rolls.RemoveAt(i--); continue; }
                r.Age += dt;
                r.Remaining -= dt;
                r.Ending |= r.Broken || r.Remaining <= Epsilon || owner.State != PlayerLifeState.Alive;
                if (r.Radius <= 0f)
                {
                    r.Position = owner.Position;
                    r.Ending |= owner.Statuses.IsLocked || owner.IsStunned || owner.Action == PlayerAction.Dash || (owner.SpellsHeld & 1 << Carriers.SpellSlot(r.Carrier)) == 0;
                    if (!r.Ending)
                    {
                        owner.CarrySpeed = LeashHeld(owner, r) ? RollLeashWalk : 0f; // planted; on the leash he can walk while he tips it
                        r.Direction = Vector3.RotateTowards(r.Direction, Flat(owner.Aim, r.Direction), r.TurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
                    }
                }
                else r.Direction = Quaternion.AngleAxis(LotTurn(owner, r, dt), Vector3.up) * r.Direction; // Laisse: a small slope turns with the aim
                LotGrow(owner, r, dt * WaitGrowth, 1.6f);
                LotSow(owner, r, dt * WaitSowing);
                r.Strength = Mathf.Clamp01(r.Strength + (r.Ending ? -dt : dt) / r.TiltSeconds);
                if (r.Ending && r.Strength <= Epsilon) { _rolls.RemoveAt(i--); continue; }
                if (r.Radius <= 0f) tilt += r.Direction * r.Strength;
                if (r.Peaked || r.Ending || r.Strength < 1f - Epsilon) continue;
                r.Peaked = true;
                var low = LotTouch(r, r.Position, r.Radius > 0f ? r.Radius : RollPeakReach, r.Direction);
                LotMoment(r, low != null ? low.Id : -1, low != null ? low.Position : r.Position + r.Direction * 2f, r.Direction, r.Damage);
            }
            Tilt = Vector3.ClampMagnitude(tilt, 1f);
            if (_rolls.Count > 0) SlideEverybody(dt);
        }

        void SlideEverybody(float dt)
        {
            for (int t = 0; t < _players.Count; t++)
            {
                var p = _players[t];
                if (p.State != PlayerLifeState.Alive || p.Lifted || p.Action == PlayerAction.Dash || JetOf(p.Id) != null || SurfOf(p.Id) != null || RollOf(p.Id) != null) continue;
                Vector3 slide = SlopeAt(p.Position, p.Id, out var by);
                if (by == null || slide.sqrMagnitude < Epsilon) continue;
                if (LotSeek(GetPlayer(by.OwnerId), by) > 0f) // Tête chercheuse: they slide into one another
                {
                    var other = NearestOther(by.OwnerId, p.Id, p.Position);
                    if (other != null && PlayerSimulation.Planar(other.Position - p.Position).magnitude < RollGather)
                        slide = Vector3.RotateTowards(slide, Flat(other.Position - p.Position, slide), RollGatherAngle * Mathf.Deg2Rad, 0f);
                }
                Vector3 before = p.Position, way = slide.normalized;
                p.Pull(slide * dt);
                p.CreditTo(by.OwnerId);
                if (by.Strength < RollFrom || by.Bumped.Contains(p.Id)) continue;
                bool stuck = Vector3.Dot(p.Position - before, way) < slide.magnitude * dt * RollStuck;
                for (int k = 0; !stuck && k < _players.Count; k++) // or against somebody
                {
                    var other = _players[k];
                    Vector3 off = PlayerSimulation.Planar(other.Position - p.Position);
                    stuck = other != p && other.State == PlayerLifeState.Alive && off.magnitude < other.Tuning.bodyRadius + p.Tuning.bodyRadius + 0.05f && Vector3.Dot(off.normalized, way) > 0.7f;
                }
                if (!stuck) continue;
                by.Bumped.Add(p.Id);
                LotBlow(by, p, by.Damage, 0f, way);
            }
        }

        /// <summary>A blow received ends the ride or the slope being held (called with the end of a flight).</summary>
        void StopHolds(int playerId)
        {
            for (int i = 0; i < _surfs.Count; i++) if (_surfs[i].OwnerId == playerId && !_surfs[i].Ghost) _surfs[i].Broken = true;
            for (int i = 0; i < _rolls.Count; i++) if (_rolls[i].OwnerId == playerId && _rolls[i].Radius <= 0f) _rolls[i].Broken = true;
        }
    }
}
