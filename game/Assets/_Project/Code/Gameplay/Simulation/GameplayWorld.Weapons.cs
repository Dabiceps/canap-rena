using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Falling: the flight is over, it drops to the ground under it.</summary>
    public enum DiscPhase { Out = 0, Planted = 1, Returning = 2, Falling = 3 }

    /// <summary>The disc of a wielder (ARMES §2): thrown, planted, recalled. Presentation reads GameplayWorld.Discs.</summary>
    public sealed class DiscState
    {
        public int Id, OwnerId;
        public DiscPhase Phase;
        public Vector3 Position, Direction;
        public float Travelled, PlantedFor;
        internal float FallSpeed;
        public readonly List<int> HitIds = new List<int>(4);
    }

    public sealed partial class GameplayWorld
    {
        const int DiscAttackBase = 1 << 24; // the way out and the way back are two attacks
        readonly List<DiscState> _discs = new List<DiscState>(4);
        public IReadOnlyList<DiscState> Discs => _discs;

        public int DiscCount(int ownerId)
        {
            int n = 0;
            for (int i = 0; i < _discs.Count; i++) if (_discs[i].OwnerId == ownerId) n++;
            return n;
        }

        /// <summary>1 disc, 3 with the Trio card.</summary>
        public int MaxDiscs(int ownerId) => CardOn(GetPlayer(ownerId)?.Loadout, DiscTrioId) ? 3 : 1;

        public DiscState DiscOf(int ownerId)
        {
            for (int i = 0; i < _discs.Count; i++) if (_discs[i].OwnerId == ownerId) return _discs[i];
            return null;
        }

        /// <summary>A shot of a crossbow or a bow. <paramref name="charge"/> 0-1 for the bow, <paramref name="perfect"/> = released in the flash.</summary>
        internal void FireWeapon(PlayerSimulation shooter, WeaponDefinition weapon, float charge, bool perfect)
        {
            if (weapon.kind == WeaponKind.Disc) { ThrowDisc(shooter, weapon); return; }
            float damage = weapon.damage, range = weapon.range, speed = weapon.projectileSpeed, knockback = weapon.knockback;
            if (weapon.kind == WeaponKind.Bow)
            {
                damage = Mathf.Lerp(weapon.damage, weapon.fullDamage, charge);
                range = Mathf.Lerp(weapon.range, weapon.fullRange, charge);
                speed = Mathf.Lerp(weapon.projectileSpeed, weapon.fullSpeed, charge);
                knockback = Mathf.Lerp(weapon.knockback, weapon.fullKnockback, charge);
            }
            var sheet = shooter.Kit.Stats(Carrier.Strike);
            float boost = sheet.Get(StatIds.StrikeDamage, AugTag.MELEE) / Mathf.Max(0.01f, sheet.GetBase(StatIds.StrikeDamage)); // cards that raise the strike raise the shot
            damage = Mathf.Min(damage * boost, shooter.Tuning.maxHitDamage);
            var previous = _carrier;
            _carrier = Carrier.Strike;
            Vector3 origin = shooter.Position + shooter.ActionDirection * (shooter.Tuning.bodyRadius + 0.1f);
            int shots = CardOn(shooter.Loadout, DiscTrioId) ? 3 : 1; // Trio: three shots in a fan, the two on the sides weaker (60 %)
            // Wider arc (Éventail): the shot also leaves in a fan, a quarter of the extra degrees on each side, two more weaker shots
            float extraArc = sheet.Get(StatIds.StrikeArc, AugTag.MELEE) - sheet.GetBase(StatIds.StrikeArc);
            float fan = Mathf.Clamp(extraArc * 0.25f, 0f, 30f);
            if (fan > 0f && shots == 1) shots = 3;
            for (int k = 0; k < shots; k++)
            {
                float angle = k == 0 ? 0f : k == 1 ? -(fan > 0f ? fan : 15f) : (fan > 0f ? fan : 15f);
                Vector3 dir = k == 0 ? shooter.ActionDirection : Quaternion.Euler(0f, angle, 0f) * shooter.ActionDirection;
                float dmg = k == 0 ? damage : damage * 0.6f;
                _carrier = Carrier.Strike;
                var p = CreateProjectile(shooter.Id, origin, dir, AugTag.PROJ, 0, dmg, speed, 0.18f,
                    knockback * shooter.Kit.Stats(Carrier.Strike).Get(StatIds.Knockback, AugTag.MELEE), range);
                _carrier = previous;
                p.Gauge = dmg / boost;
                p.FarGauge = weapon.farDamage;
                p.AttackId = shooter.CurrentStrikeId;
                if (weapon.kind == WeaponKind.Crossbow) { p.FarDamage = weapon.farDamage; p.NearRange = weapon.nearRange; }
                if (perfect) { p.PierceLeft = 99; p.HitIds = p.HitIds ?? new List<int>(4); }
                Emit(new GameplayEvent(GameplayEventKind.Cast, shooter.Id, -1, p.Id, AugTag.PROJ, origin, dir, -1f));
                // The shot goes the way a spell does: the strike's OnCast cards (Salve, Traînée, Écho...) see it as a projectile.
                if (k == 0) Trigger(shooter, TriggerKind.OnCast, Carrier.Strike, new TriggerArgs
                {
                    SubjectTags = AugTag.PROJ, SubjectId = p.Id, TargetId = -1, Generation = 0, Position = origin, Direction = dir, Amount = p.Damage,
                });
            }
        }

        // ---- Disc ----

        void ThrowDisc(PlayerSimulation owner, WeaponDefinition weapon)
        {
            if (DiscCount(owner.Id) >= MaxDiscs(owner.Id)) return;
            _discs.Add(new DiscState
            {
                Id = NextObjectId(), OwnerId = owner.Id, Phase = DiscPhase.Out, Direction = owner.ActionDirection,
                Position = owner.Position + owner.ActionDirection * (owner.Tuning.bodyRadius + 0.3f),
            });
            Emit(new GameplayEvent(GameplayEventKind.Cast, owner.Id, -1, _discs[_discs.Count - 1].Id, AugTag.PROJ | AugTag.MELEE, owner.Position, owner.ActionDirection, -1f));
            Trigger(owner, TriggerKind.OnCast, Carrier.Strike, new TriggerArgs
            {
                SubjectTags = AugTag.PROJ, SubjectId = _discs[_discs.Count - 1].Id, TargetId = -1, Generation = 0, Position = owner.Position, Direction = owner.ActionDirection, Amount = weapon.damage,
            });
        }

        /// <summary>The wielder calls the planted disc back. A disc still dropping comes back too. False while it still flies out or when there is none.</summary>
        internal bool RecallDisc(int ownerId)
        {
            bool any = false;
            for (int i = 0; i < _discs.Count; i++)
            {
                var disc = _discs[i];
                if (disc.OwnerId != ownerId || (disc.Phase != DiscPhase.Planted && disc.Phase != DiscPhase.Falling)) continue;
                StartReturn(disc); // all of them at once (Trio)
                any = true;
            }
            return any;
        }

        void StartReturn(DiscState disc)
        {
            disc.Phase = DiscPhase.Returning;
            disc.FallSpeed = 0f;
            disc.HitIds.Clear();
        }

        /// <summary>End of the flight out: it drops from where it stopped (thrown with the nose in a block, from the near side of it).</summary>
        void EndFlight(DiscState disc, WeaponDefinition weapon, float dt)
        {
            const float back = 0.1f;
            Vector3 p = disc.Position;
            for (int i = 0; Terrain != null && i <= 12; i++, p -= disc.Direction * back)
            {
                if (Terrain.IsBlockedAt(p.x, p.z, p.y + 0.1f, p.y + 0.9f, out _) || !Terrain.TryGetGroundHeight(p.x, p.z, out _)) continue;
                disc.Position = p;
                break;
            }
            disc.Phase = DiscPhase.Falling;
            DropDisc(disc, weapon, dt);
        }

        /// <summary>Follows the ground under a disc that no longer flies: drops to it, plants there, drops again if it goes away. Over the void it comes back.</summary>
        void DropDisc(DiscState disc, WeaponDefinition weapon, float dt)
        {
            float ground = disc.Position.y;
            if (Terrain != null && !Terrain.TryGetGroundHeight(disc.Position.x, disc.Position.z, out ground)) { StartReturn(disc); return; }
            if (disc.Position.y > ground + 0.001f)
            {
                disc.Phase = DiscPhase.Falling;
                disc.FallSpeed += weapon.discFallGravity * dt;
                disc.Position.y = Mathf.Max(ground, disc.Position.y - disc.FallSpeed * dt);
                if (disc.Position.y > ground + 0.001f) return;
            }
            disc.Position.y = ground;
            disc.FallSpeed = 0f;
            disc.Phase = DiscPhase.Planted;
        }

        /// <summary>The disc touches, and is picked up, where it really is: not from another floor.</summary>
        static bool DiscAtHeightOf(DiscState disc, PlayerSimulation player) => Mathf.Abs(player.Position.y - disc.Position.y) <= player.Tuning.bodyHeight;

        void StepDiscs(float dt)
        {
            for (int i = 0; i < _discs.Count; i++)
            {
                var disc = _discs[i];
                var owner = GetPlayer(disc.OwnerId);
                var weapon = owner?.Kit.Weapon;
                if (owner == null || owner.IsRemoved || owner.State == PlayerLifeState.Dead || weapon == null || weapon.kind != WeaponKind.Disc)
                {
                    _discs.RemoveAt(i--);
                    continue;
                }
                if (disc.Phase == DiscPhase.Planted || disc.Phase == DiscPhase.Falling)
                {
                    bool falling = disc.Phase == DiscPhase.Falling;
                    DropDisc(disc, weapon, dt);
                    if (falling && disc.Phase != DiscPhase.Returning) HitWithDisc(disc, owner, weapon);
                    if (disc.Phase != DiscPhase.Planted) continue;
                    disc.PlantedFor += dt;
                    if (DiscAtHeightOf(disc, owner) && PlayerSimulation.Planar(owner.Position - disc.Position).magnitude < owner.HitRadius + 0.3f) { _discs.RemoveAt(i--); continue; }
                    if (disc.PlantedFor >= weapon.discAutoReturn) StartReturn(disc);
                    continue;
                }
                float speed = disc.Phase == DiscPhase.Out ? weapon.projectileSpeed : weapon.discReturnSpeed;
                if (disc.Phase == DiscPhase.Returning)
                {
                    Vector3 to = PlayerSimulation.Planar(owner.Position - disc.Position);
                    float distance = to.magnitude;
                    if (distance <= owner.HitRadius + 0.4f) { _discs.RemoveAt(i--); continue; }
                    disc.Direction = to / distance;
                    // It climbs or goes down on the way, to reach the hand at the height of its owner.
                    float way = Mathf.Max(speed * dt, distance - owner.HitRadius - 0.4f);
                    disc.Position.y = Mathf.Lerp(disc.Position.y, owner.Position.y, speed * dt / way);
                }
                float travel = speed * dt;
                if (disc.Phase == DiscPhase.Out) travel = Mathf.Min(travel, Mathf.Max(0f, weapon.range - disc.Travelled));
                Vector3 next = disc.Position + disc.Direction * travel;
                if (ReflectDisc(disc, next, weapon) || BounceDiscOnStone(disc, next, weapon)) continue; // Miroir, Gros caillou
                if (disc.Phase == DiscPhase.Out && Terrain != null)
                {
                    if (!Terrain.TryGetGroundHeight(next.x, next.z, out _)) { StartReturn(disc); continue; } // into the void: it comes back
                    if (Terrain.IsBlockedAt(next.x, next.z, disc.Position.y + 0.1f, disc.Position.y + 0.9f, out _)) { EndFlight(disc, weapon, dt); continue; }
                }
                disc.Position = next;
                disc.Travelled += travel;
                HitWithDisc(disc, owner, weapon);
                if (disc.Phase == DiscPhase.Out && disc.Travelled >= weapon.range - Epsilon) EndFlight(disc, weapon, dt);
            }
        }

        const float StoneDiscRadius = 0.25f;

        /// <summary>
        /// A Gros caillou, still or sliding, sends the disc back like the Miroir does: the disc turns on the round face of the stone and flies on from there.
        /// False when no stone is in the way (a disc already inside a stone, thrown at point-blank, goes through it rather than being trapped).
        /// </summary>
        bool BounceDiscOnStone(DiscState disc, Vector3 next, WeaponDefinition weapon)
        {
            for (int i = 0; i < _sliders.Count; i++)
            {
                var s = _sliders[i];
                if (Mathf.Abs(disc.Position.y - s.Position.y) > 1f) continue;
                float reach = s.Radius + StoneDiscRadius;
                Vector3 from = PlayerSimulation.Planar(disc.Position - s.Position);
                if (PlayerSimulation.Planar(next - s.Position).magnitude >= reach || from.magnitude < reach - 0.01f) continue;
                Vector3 normal = from.sqrMagnitude > Epsilon ? from.normalized : -disc.Direction;
                if (Vector3.Dot(disc.Direction, normal) >= 0f) continue; // already leaving it
                disc.Direction = Vector3.Reflect(disc.Direction, normal).normalized;
                Vector3 at = s.Position + normal * (reach + 0.02f);
                disc.Position = new Vector3(at.x, disc.Position.y, at.z);
                if (disc.Phase == DiscPhase.Returning) { disc.Phase = DiscPhase.Out; disc.Travelled = weapon.range; disc.HitIds.Clear(); }
                disc.Travelled = Mathf.Min(disc.Travelled, Mathf.Max(0f, weapon.range - MirrorDiscFlight));
                return true;
            }
            return false;
        }

        void HitWithDisc(DiscState disc, PlayerSimulation owner, WeaponDefinition weapon)
        {
            bool goingOut = disc.Phase != DiscPhase.Returning; // its drop belongs to the throw: whoever was hit is not hit again
            var sheet = owner.Kit.Stats(Carrier.Strike);
            float boost = sheet.Get(StatIds.StrikeDamage, AugTag.MELEE) / Mathf.Max(0.01f, sheet.GetBase(StatIds.StrikeDamage)); // the cards that raise the strike raise the disc
            float damage = (goingOut ? weapon.damage : weapon.discReturnDamage) * boost;
            float knockback = (goingOut ? weapon.knockback : weapon.knockback * 1.25f) * sheet.Get(StatIds.Knockback, AugTag.MELEE);
            float reach = 0.5f * sheet.Get(StatIds.StrikeRange, AugTag.MELEE) / Mathf.Max(0.01f, sheet.GetBase(StatIds.StrikeRange)); // a longer reach widens the disc
            if (sheet.Get(StatIds.StrikeReflect, AugTag.MELEE) > 0.5f) ReflectProjectiles(owner, reach + 0.5f, 180f, disc.Position, disc.Direction);
            BreakShadowsAlong(owner.Id, disc.Position, disc.Position, reach);
            for (int t = 0; t < _players.Count; t++)
            {
                var target = _players[t];
                if (target == owner || target.State != PlayerLifeState.Alive || disc.HitIds.Contains(target.Id) || !DiscAtHeightOf(disc, target)) continue;
                if (PlayerSimulation.Planar(target.Position - disc.Position).magnitude > reach + target.HitRadius) continue;
                var hit = new HitInfo
                {
                    AttackerId = owner.Id, Carrier = Carrier.Strike, SubjectId = disc.Id, Tags = AugTag.PROJ | AugTag.MELEE,
                    Damage = Mathf.Min(damage, owner.Tuning.maxHitDamage), Knockback = knockback, Direction = disc.Direction,
                    Gauge = damage / boost, AttackId = disc.Id * 2 + (goingOut ? 0 : 1) + DiscAttackBase,
                };
                if (ApplyHit(owner, target, hit))
                {
                    disc.HitIds.Add(target.Id);
                    // like a blow: the strike's OnImpact cards (Charge creuse, Éclat, Fourche...) go off where the disc touches
                    DispatchCarrierImpact(owner, Carrier.Strike, AugTag.MELEE, disc.Id, target.Id, target.Position, hit.Direction, hit.Damage);
                }
            }
        }
    }
}
