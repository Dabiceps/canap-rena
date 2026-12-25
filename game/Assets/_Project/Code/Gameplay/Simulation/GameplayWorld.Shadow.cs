using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Vis-à-vis: the mirrored other self of a caster. Not a player: it blocks nobody, it has no health, one blow breaks it.</summary>
    public sealed class ShadowState : LotObject
    {
        public Vector3 Facing;
        /// <summary>Direction of the cast: the mirror stands across it.</summary>
        public Vector3 Axis;
        public float Radius, Remaining, Share, KnockbackShare, ReachScale;
        /// <summary>A card has already copied it at a touch.</summary>
        internal bool Copied;
        internal Vector3 OwnerLast;
        internal override float Size { get => Radius; set { ReachScale *= value / Mathf.Max(0.01f, Radius); Radius = value; } }
        internal override float Body => Radius;
        internal override void Absorb(float damage, float share) { base.Absorb(damage, share); Share += share * 0.5f; }

        /// <summary>The same move or direction seen in the mirror.</summary>
        public Vector3 Mirror(Vector3 v) => v - 2f * Vector3.Dot(v, Axis) * Axis;
    }

    public sealed partial class GameplayWorld
    {
        readonly List<ShadowState> _shadows = new List<ShadowState>(4);
        public IReadOnlyList<ShadowState> Shadows => _shadows;

        const float ShadowKnockbackShare = 0.5f;
        const float ShadowMaxStep = 1.5f; // farther than that in one step is a teleport, not a step

        internal void CastOppositeShadow(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            BeginSpell(carrier, out _);
            var shadow = MakeShadow(caster, carrier, tags, PlayerSimulation.Planar(aim).normalized, caster.Kit.Spell(Carriers.SpellSlot(carrier)), false);
            if (shadow != null)
            {
                _shadows.RemoveAll(s => s.OwnerId == caster.Id); // one at a time, with its copies
                _shadows.Add(shadow);
            }
            if (shadow != null) shadow.Launch = shadow.Id;
            EndSpell(caster, carrier, tags, aim, 0f, shadow != null ? shadow.Id : -1);
        }

        /// <summary>Null when it has nowhere to stand on this axis; <paramref name="apart"/> = it also keeps clear of the other shadows of the caster.</summary>
        ShadowState MakeShadow(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 axis, SpellDefinition spell, bool apart)
        {
            var stats = caster.Kit.Stats(carrier);
            float reach = stats.Get(StatIds.SpellRange, tags), radius = stats.Get(StatIds.SpellRadius, tags);
            for (float d = reach; d >= 1.5f; d -= 0.25f) // a wall or the void in front: it stands closer
            {
                Vector3 at = caster.Position + axis * d;
                if (!CanStand(ref at)) continue;
                if (apart && ShadowNear(caster.Id, at, radius)) return null; // another angle, not behind it
                return ShadowAt(caster, carrier, tags, at, axis, spell);
            }
            return null;
        }

        ShadowState ShadowAt(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 at, Vector3 axis, SpellDefinition spell)
        {
            var stats = caster.Kit.Stats(carrier);
            float radius = stats.Get(StatIds.SpellRadius, tags);
            return new ShadowState
                {
                    Id = NextObjectId(), OwnerId = caster.Id, Carrier = carrier, Tags = tags, Position = at, Direction = axis, Axis = axis, Facing = -axis, Radius = radius,
                    Remaining = spell != null ? spell.duration : 4f, Share = stats.Get(StatIds.SpellDamage, tags) * 0.01f * _castFactor,
                    KnockbackShare = ShadowKnockbackShare, ReachScale = radius / Mathf.Max(0.01f, stats.GetBase(StatIds.SpellRadius)), OwnerLast = caster.Position,
                };
        }

        bool ShadowNear(int ownerId, Vector3 at, float radius)
        {
            for (int i = 0; i < _shadows.Count; i++)
            {
                if (_shadows[i].OwnerId != ownerId) continue;
                float clear = radius + _shadows[i].Radius + 0.2f;
                if (PlayerSimulation.Planar(_shadows[i].Position - at).sqrMagnitude < clear * clear) return true;
            }
            return false;
        }

        /// <summary>Free ground for a body there; the height follows the ground.</summary>
        bool CanStand(ref Vector3 at)
        {
            if (Terrain == null) return Ground == null || Ground.HasGround(at);
            if (!Terrain.TryGetGroundHeight(at.x, at.z, out float ground) || Mathf.Abs(ground - at.y) > 1.2f || SolidAt(Terrain, at.x, at.z, at.y, 0.4f, 1.2f)) return false;
            at.y = ground;
            return true;
        }

        void StepShadows(float dt)
        {
            for (int i = 0; i < _shadows.Count; i++)
            {
                var s = _shadows[i];
                var owner = GetPlayer(s.OwnerId);
                s.Remaining -= dt;
                if (owner == null || owner.IsRemoved || owner.State != PlayerLifeState.Alive || s.Remaining <= Epsilon) { _shadows.RemoveAt(i--); continue; }
                s.Age += dt;
                TurnAround(owner, s, LotTurn(owner, s, dt) + (Orbits(owner, s) ? StandingOrbitSpeed * dt : 0f), true);
                Vector3 step = PlayerSimulation.Planar(owner.Position - s.OwnerLast);
                float walked = Mathf.Max(step.magnitude < ShadowMaxStep ? step.magnitude : 0f, dt * WaitSowing);
                LotSow(owner, s, walked);
                LotGrow(owner, s, walked, 2f);
                s.OwnerLast = owner.Position;
                s.Facing = s.Mirror(PlayerSimulation.Planar(owner.LookDirection));
                if (step.sqrMagnitude < Epsilon * Epsilon || step.magnitude > ShadowMaxStep) continue;
                step = s.Mirror(step);
                float x = s.Position.x, z = s.Position.z, y = s.Position.y;
                if (Terrain != null) TerrainCollision.Move(Terrain, ref x, ref z, ref y, step.x, step.z, owner.Tuning.bodyRadius, owner.Tuning.stepHeight, owner.Tuning.bodyHeight);
                else { x += step.x; z += step.z; }
                var next = new Vector3(x, y, z);
                if (CanStand(ref next)) s.Position = next; // the void stops it
            }
        }

        /// <summary>
        /// The weapon blow of a caster, given at the same instant by its shadow, reversed. Called by the caster's own blow only: the blow
        /// of a shadow is never copied. It carries the shadow spell (its cards, its passive), not the elements of the weapon.
        /// </summary>
        internal void ShadowsStrike(PlayerSimulation owner, WeaponDefinition weapon, float charge)
        {
            NoteBlow(owner, weapon, charge);
            int count = _shadows.Count; // a copy born from this blow waits for the next one
            for (int i = 0; i < count && i < _shadows.Count; i++)
            {
                var s = _shadows[i];
                if (s.OwnerId != owner.Id) continue;
                Vector3 dir = s.Mirror(PlayerSimulation.Planar(owner.ActionDirection));
                if (dir.sqrMagnitude < Epsilon) continue;
                dir.Normalize();
                if (weapon == null || weapon.kind == WeaponKind.Melee) ShadowBlow(owner, s, weapon, dir);
                else ShadowShot(owner, s, weapon, dir, charge);
            }
        }

        void ShadowBlow(PlayerSimulation owner, ShadowState s, WeaponDefinition weapon, Vector3 dir)
        {
            var stats = owner.Kit.Stats(Carrier.Strike);
            float range = stats.Get(StatIds.StrikeRange, AugTag.MELEE) * s.ReachScale, halfArc = stats.Get(StatIds.StrikeArc, AugTag.MELEE) * 0.5f;
            int id = NextObjectId();
            Emit(new GameplayEvent(GameplayEventKind.ShadowStrike, owner.Id, -1, s.Id, s.Tags, s.Position, dir, range));
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive) continue;
                Vector3 offset = PlayerSimulation.Planar(target.Position - s.Position);
                float distance = offset.magnitude, multiplier = 1f;
                Vector3 push = distance > Epsilon ? offset / distance : dir;
                if (!StrikeReaches(owner, target, weapon, range, halfArc, offset, distance, ref multiplier, ref push, dir)) continue;
                if (!HasLineOfSight(s.Position, target.Position, owner.Tuning)) continue;
                if (target.IsParrying && !target.IsInvulnerable) { target.ParrySucceeded(owner, s.Tags, s.Id); continue; }
                var hit = new HitInfo
                {
                    AttackerId = owner.Id, SubjectId = id, Carrier = s.Carrier, Tags = s.Tags, Generation = s.Generation, LaunchId = s.Launch, Direction = push,
                    Damage = Mathf.Min(stats.Get(StatIds.StrikeDamage, AugTag.MELEE) * multiplier * s.Share, owner.Tuning.maxHitDamage),
                    Knockback = stats.Get(StatIds.StrikeKnockback, AugTag.MELEE) * stats.Get(StatIds.Knockback, AugTag.MELEE) * s.KnockbackShare * Heavy(s),
                };
                if (!ApplyHit(owner, target, hit)) continue;
                BeginShadowTouch(s, out int before);
                LotMoment(s, target.Id, target.Position, push, hit.Damage);
                EndShadowTouch(before);
            }
        }

        void ShadowShot(PlayerSimulation owner, ShadowState s, WeaponDefinition weapon, Vector3 dir, float charge)
        {
            bool bow = weapon.kind == WeaponKind.Bow;
            float damage = bow ? Mathf.Lerp(weapon.damage, weapon.fullDamage, charge) : weapon.damage;
            float range = bow ? Mathf.Lerp(weapon.range, weapon.fullRange, charge) : weapon.range;
            float speed = bow ? Mathf.Lerp(weapon.projectileSpeed, weapon.fullSpeed, charge) : weapon.projectileSpeed;
            float knockback = bow ? Mathf.Lerp(weapon.knockback, weapon.fullKnockback, charge) : weapon.knockback;
            var sheet = owner.Kit.Stats(Carrier.Strike);
            damage *= sheet.Get(StatIds.StrikeDamage, AugTag.MELEE) / Mathf.Max(0.01f, sheet.GetBase(StatIds.StrikeDamage)) * s.Share;
            Emit(new GameplayEvent(GameplayEventKind.ShadowStrike, owner.Id, -1, s.Id, s.Tags, s.Position, dir, 0.8f));
            var previous = _carrier;
            _carrier = s.Carrier;
            _childBirth = true;
            var shot = CreateProjectile(owner.Id, s.Position + dir * 0.4f, dir, s.Tags, s.Generation, Mathf.Min(damage, owner.Tuning.maxHitDamage), speed,
                (weapon.kind == WeaponKind.Disc ? 0.5f : 0.18f) * s.ReachScale, knockback * s.KnockbackShare, range);
            _childBirth = false;
            _carrier = previous;
            if (weapon.kind == WeaponKind.Crossbow) { shot.FarDamage = weapon.farDamage * s.Share; shot.NearRange = weapon.nearRange; }
            shot.ShadowShot = true;
            shot.ShadowId = s.Id;
            shot.LaunchId = s.Launch;
            shot.Lineage = s.Lineage;
            shot.Scale = s.Scale;
            shot.SowStep = 0f; // the shadow sows, not its arrows
        }

        // ---- One blow breaks it ----

        void BreakShadowsInArc(PlayerSimulation attacker, float range, float halfArc)
        {
            BreakLoneShadowsInArc(attacker, range, halfArc);
            for (int i = _shadows.Count - 1; i >= 0; i--)
            {
                var s = _shadows[i];
                if (s.OwnerId == attacker.Id) continue;
                Vector3 offset = PlayerSimulation.Planar(s.Position - attacker.Position);
                float distance = offset.magnitude;
                if (distance > range + s.Radius || (distance > Epsilon && Vector3.Angle(attacker.ActionDirection, offset) > halfArc)) continue;
                BreakShadow(i, attacker.Id);
            }
        }

        /// <summary>A blow that sweeps from a to b with this radius: breaks the shadows of the others on its way.</summary>
        bool BreakShadowsAlong(int attackerId, Vector3 from, Vector3 to, float radius)
        {
            bool any = BreakLoneShadowsAlong(attackerId, from, to, radius);
            for (int i = _shadows.Count - 1; i >= 0; i--)
            {
                var s = _shadows[i];
                if (s.OwnerId == attackerId) continue;
                Vector3 segment = PlayerSimulation.Planar(to - from), offset = PlayerSimulation.Planar(s.Position - from);
                float k = segment.sqrMagnitude > Epsilon ? Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude) : 0f;
                float reach = radius + s.Radius;
                if ((offset - segment * k).sqrMagnitude > reach * reach) continue;
                BreakShadow(i, attackerId);
                any = true;
            }
            return any;
        }

        void BreakShadow(int index, int attackerId)
        {
            var s = _shadows[index];
            _shadows.RemoveAt(index);
            Emit(new GameplayEvent(GameplayEventKind.ShadowBroken, s.OwnerId, attackerId, s.Id, s.Tags, s.Position, s.Facing));
        }
    }
}
