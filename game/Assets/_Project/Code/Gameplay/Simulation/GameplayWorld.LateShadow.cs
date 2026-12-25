using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A shadow leaves from where the caster was and does his way and his blows again (Retardataire). Duration of the asset = how far back, damage = a percentage of his blows.</summary>
    [Serializable]
    public sealed class LateShadowShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim) => world.CastLateShadow(caster, carrier, tags, aim);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyLateShadow(owner, in request);
    }

    /// <summary>One instant of a player's past.</summary>
    internal struct PastStep
    {
        public float At, Charge;
        public Vector3 Position, Facing, Blow;
        public WeaponDefinition Weapon;
        public bool Struck;
    }

    /// <summary>Retardataire: it follows a way already walked.</summary>
    public sealed class LateShadowState : LoneShadow
    {
        /// <summary>The way it does, and how far it has come on it.</summary>
        public IReadOnlyList<Vector3> Path => Way;
        public int PathIndex;
        public float Progress => Steps.Length > 1 ? Mathf.Clamp01((float)PathIndex / (Steps.Length - 1)) : 1f;
        internal Vector3[] Way;
        internal PastStep[] Steps;
        internal bool Copied;
        internal int SparedId = -1;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<LateShadowState> _lateShadows = new List<LateShadowState>(4);
        public IReadOnlyList<LateShadowState> LateShadows => _lateShadows;
        readonly Dictionary<int, List<PastStep>> _pasts = new Dictionary<int, List<PastStep>>(4); // lists: the online state cannot carry a queue
        readonly Dictionary<int, PastStep> _blowsNow = new Dictionary<int, PastStep>(4);
        LateShadowState _lateTouching;
        const float LateKnockbackShare = 0.5f;

        /// <summary>Called by the blow of the weapon itself: it will be done again.</summary>
        void NoteBlow(PlayerSimulation owner, WeaponDefinition weapon, float charge)
        {
            if (LateSeconds(owner) > 0f) _blowsNow[owner.Id] = new PastStep { Blow = Flat(owner.ActionDirection, owner.Facing), Weapon = weapon, Charge = charge, Struck = true };
        }

        /// <summary>How much of his past this player needs: 0 without the spell.</summary>
        static float LateSeconds(PlayerSimulation p)
        {
            for (int i = 0; i < Carriers.SpellSlots; i++) if (p.Kit.Spell(i)?.shape is LateShadowShape) return p.Kit.Spell(i).duration;
            return 0f;
        }

        void RememberPasts()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                var p = _players[i];
                float seconds = LateSeconds(p);
                if (seconds <= 0f || p.State != PlayerLifeState.Alive) { _pasts.Remove(p.Id); continue; }
                if (!_pasts.TryGetValue(p.Id, out var past)) _pasts[p.Id] = past = new List<PastStep>(160);
                _blowsNow.TryGetValue(p.Id, out var step);
                step.At = Clock; step.Position = p.Position; step.Facing = Flat(p.LookDirection, p.Facing);
                past.Add(step);
                int old = 0;
                while (old < past.Count && past[old].At < Clock - seconds - Epsilon) old++;
                if (old > 0) past.RemoveRange(0, old);
            }
            _blowsNow.Clear();
        }

        internal void CastLateShadow(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            _lateShadows.RemoveAll(s => s.OwnerId == caster.Id);
            var steps = _pasts.TryGetValue(caster.Id, out var past) && past.Count > 0 ? past.ToArray() : new[] { new PastStep { At = Clock, Position = caster.Position, Facing = caster.Facing } };
            var shadow = CastLot(caster, carrier, tags, steps[0].Position, aim, new LateShadowState());
            SetLate(caster, shadow, steps);
            EndSpell(caster, carrier, tags, aim, shadow.Damage, shadow.Id);
        }

        /// <summary>A copy does the rest of the same way, turned around the place where the card acted.</summary>
        internal bool CopyLateShadow(PlayerSimulation owner, in SpawnRequest r)
        {
            var mother = _impacting > 0 ? _lateTouching : null;
            for (int i = 0; mother == null && i < _lateShadows.Count; i++) if (_lateShadows[i].Launch == r.LaunchId) mother = _lateShadows[i];
            if (_dropping) return LateFrom(owner, in r, mother);
            if (mother == null || _impacting > 0 && mother.Copied) return true; // one series per shadow, however many blows it gives
            bool onTheWay = _impacting > 0 || _sowing;
            int from = onTheWay ? Mathf.Min(mother.PathIndex + 1, mother.Steps.Length - 1) : 0;
            var steps = new PastStep[mother.Steps.Length - from];
            Vector3 pivot = onTheWay ? mother.Position : owner.Position;
            var turn = Quaternion.AngleAxis(r.CopyTurn, Vector3.up);
            for (int i = 0; i < steps.Length; i++)
            {
                var s = mother.Steps[from + i];
                Vector3 off = turn * PlayerSimulation.Planar(s.Position - pivot);
                s.Position = new Vector3(pivot.x + off.x, s.Position.y, pivot.z + off.z);
                s.Facing = turn * s.Facing;
                s.Blow = turn * s.Blow;
                steps[i] = s;
            }
            SetLate(owner, ChildLot(owner, in r, steps[0].Position, r.Direction, new LateShadowState { SparedId = _impactTargetId }), steps);
            return true;
        }

        /// <summary>A drop or a satellite: the same past, done again from another place. Without a shadow left to copy, the past of the caster itself.</summary>
        bool LateFrom(PlayerSimulation owner, in SpawnRequest r, LateShadowState mother)
        {
            PastStep[] past = mother != null ? mother.Steps : _pasts.TryGetValue(owner.Id, out var walked) && walked.Count > 0 ? walked.ToArray() : null;
            if (past == null) return true;
            var steps = (PastStep[])past.Clone();
            Vector3 shift = PlayerSimulation.Planar(r.Position - past[0].Position);
            for (int i = 0; i < steps.Length; i++) steps[i].Position += shift;
            SetLate(owner, ChildLot(owner, in r, steps[0].Position, r.Direction, new LateShadowState()), steps);
            return true;
        }

        /// <summary>Laisse: what is left of its way turns with the aim of its caster.</summary>
        void TurnLate(LateShadowState s, float degrees)
        {
            if (degrees == 0f) return;
            var by = Quaternion.AngleAxis(degrees, Vector3.up);
            for (int i = s.PathIndex + 1; i < s.Steps.Length; i++)
            {
                Vector3 off = by * PlayerSimulation.Planar(s.Steps[i].Position - s.Position);
                s.Steps[i].Position = new Vector3(s.Position.x + off.x, s.Steps[i].Position.y, s.Position.z + off.z);
                s.Steps[i].Facing = by * s.Steps[i].Facing;
                s.Steps[i].Blow = by * s.Steps[i].Blow;
                s.Way[i] = s.Steps[i].Position;
            }
        }

        void SetLate(PlayerSimulation owner, LateShadowState s, PastStep[] steps)
        {
            SetLone(owner, s);
            s.Steps = steps;
            s.Way = Array.ConvertAll(steps, p => p.Position);
            s.Facing = steps[0].Facing;
            s.Remaining = steps[steps.Length - 1].At - steps[0].At;
            _lateShadows.Add(s);
        }

        void StepLateShadows(float dt)
        {
            RememberPasts();
            for (int i = 0; i < _lateShadows.Count; i++)
            {
                var s = _lateShadows[i];
                if (LotOwnerGone(s) || s.Broken || s.PathIndex >= s.Steps.Length - 1) { _lateShadows.RemoveAt(i--); continue; }
                s.Age += dt;
                s.Remaining -= dt;
                var owner = GetPlayer(s.OwnerId);
                TurnLate(s, LotTurn(owner, s, dt));
                Vector3 was = s.Position;
                while (s.PathIndex < s.Steps.Length - 1 && s.Steps[s.PathIndex + 1].At - s.Steps[0].At <= s.Age + Epsilon)
                {
                    var step = s.Steps[++s.PathIndex];
                    s.Position = step.Position;
                    s.Facing = step.Facing;
                    if (step.Struck && HazardsEnabled) LateBlow(GetPlayer(s.OwnerId), s, in step);
                }
                float walkedNow = Mathf.Max(PlayerSimulation.Planar(s.Position - was).magnitude, dt * WaitSowing);
                LotGrow(owner, s, walkedNow, 2f);
                LotSow(owner, s, walkedNow);
            }
        }

        void LateBlow(PlayerSimulation owner, LateShadowState s, in PastStep step)
        {
            var weapon = step.Weapon;
            Vector3 dir = step.Blow;
            var stats = owner.Kit.Stats(Carrier.Strike);
            float size = s.Radius / Mathf.Max(0.01f, owner.Kit.Stats(s.Carrier).GetBase(StatIds.SpellRadius));
            if (LotSeek(owner, s) > 0f) // Tête chercheuse: its blow turns to who is there now
            {
                var prey = NearestAround(owner.Id, s.Position, weapon != null && weapon.kind != WeaponKind.Melee ? weapon.range : 3f);
                if (prey != null) { dir = Flat(prey.Position - s.Position, dir); s.Facing = dir; }
            }
            if (weapon != null && weapon.kind != WeaponKind.Melee) { LateShot(owner, s, weapon, dir, step.Charge, size); return; }
            float range = stats.Get(StatIds.StrikeRange, AugTag.MELEE) * size, halfArc = stats.Get(StatIds.StrikeArc, AugTag.MELEE) * 0.5f;
            Emit(new GameplayEvent(GameplayEventKind.ShadowStrike, owner.Id, -1, s.Id, s.Tags, s.Position, dir, range));
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive || target.Id == s.SparedId && s.Age < 0.3f) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - s.Position);
                float distance = offset.magnitude, multiplier = 1f;
                Vector3 push = distance > Epsilon ? offset / distance : dir;
                if (!StrikeReaches(owner, target, weapon, range, halfArc, offset, distance, ref multiplier, ref push, dir) || !HasLineOfSight(s.Position, target.Position, owner.Tuning)) continue;
                float damage = stats.Get(StatIds.StrikeDamage, AugTag.MELEE) * multiplier * s.Share;
                if (!LotBlow(s, target, damage, stats.Get(StatIds.StrikeKnockback, AugTag.MELEE) * stats.Get(StatIds.Knockback, AugTag.MELEE) * LateKnockbackShare, push)) continue;
                int before = _lateShadows.Count;
                _lateTouching = s;
                LotMoment(s, target.Id, target.Position, push, damage);
                _lateTouching = null;
                if (_lateShadows.Count > before) s.Copied = true;
            }
        }

        void LateShot(PlayerSimulation owner, LateShadowState s, WeaponDefinition weapon, Vector3 dir, float charge, float size)
        {
            bool bow = weapon.kind == WeaponKind.Bow;
            float damage = (bow ? Mathf.Lerp(weapon.damage, weapon.fullDamage, charge) : weapon.damage) * StrikeBoost(owner) * s.Share;
            Emit(new GameplayEvent(GameplayEventKind.ShadowStrike, owner.Id, -1, s.Id, s.Tags, s.Position, dir, 0.8f));
            var previous = _carrier;
            _carrier = s.Carrier;
            _launchBound = true;
            _childBirth = true;
            var shot = CreateProjectile(owner.Id, s.Position + dir * 0.4f, dir, s.Tags, s.Generation, Mathf.Min(damage, owner.Tuning.maxHitDamage),
                bow ? Mathf.Lerp(weapon.projectileSpeed, weapon.fullSpeed, charge) : weapon.projectileSpeed, (weapon.kind == WeaponKind.Disc ? 0.5f : 0.18f) * size,
                (bow ? Mathf.Lerp(weapon.knockback, weapon.fullKnockback, charge) : weapon.knockback) * LateKnockbackShare, bow ? Mathf.Lerp(weapon.range, weapon.fullRange, charge) : weapon.range);
            _childBirth = false;
            _launchBound = false;
            _carrier = previous;
            if (weapon.kind == WeaponKind.Crossbow) { shot.FarDamage = weapon.farDamage * s.Share; shot.NearRange = weapon.nearRange; }
            shot.ShadowShot = true;
            shot.ShadowId = s.Id;
            shot.LaunchId = s.Launch;
            shot.Lineage = s.Lineage;
            shot.Scale = s.Scale;
            shot.SowStep = 0f; // the shadow sows, not its arrows
        }
    }
}
