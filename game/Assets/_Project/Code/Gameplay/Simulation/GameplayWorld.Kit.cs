using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public sealed partial class GameplayWorld
    {
        /// <summary>Carrier of the trigger being resolved: whatever it creates keeps it (that is how inheritance works).</summary>
        Carrier _carrier;

        /// <summary>Fires a trigger on the player's global cards, then on the cards of the carrier that did it.</summary>
        internal void Trigger(PlayerSimulation player, TriggerKind kind, Carrier carrier, TriggerArgs args)
        {
            args.Carrier = carrier;
            var previous = _carrier;
            var previousLaunch = _ambientLaunch;
            _carrier = carrier;
            _ambientLaunch = args.LaunchId;
            player.Loadout.Dispatch(kind, in args);
            if (carrier != Carrier.None) player.Kit.Loadout(carrier)?.Dispatch(kind, in args);
            _carrier = previous;
            _ambientLaunch = previousLaunch;
        }

        /// <summary>Launch of the trigger being resolved: the pulses and strikes it makes count in its 60 damage per person.</summary>
        int _ambientLaunch;

        /// <summary>The projectile of a cast, with the numbers of its carrier.</summary>
        internal void LaunchSpell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim, int splitShards = 0, int turns = 0, float turnShare = 0f, FrostBandSpec frost = default)
        {
            var stats = caster.Kit.Stats(carrier);
            var previous = _carrier;
            _carrier = carrier;
            // BUILDS.md: every spell that flies as a shot (the fireball, the base shot, the spike, the bolt) makes a cast with its own 40 objects and 60 damage; the other shots keep their old rules.
            bool engine = Carriers.IsSpell(carrier) && (caster.Kit.Spell(Carriers.SpellSlot(carrier))?.shape == null || caster.Kit.Spell(Carriers.SpellSlot(carrier)).shape.FliesAsShot);
            if (engine && ReleaseSatellites(caster, carrier, aim)) { _carrier = previous; return; } // Satellites: casting again sends them all
            _launchBound = engine;
            var projectile = CreateProjectile(caster.Id, caster.Position, aim, tags, 0,
                stats.Get(StatIds.SpellDamage, tags),
                stats.Get(StatIds.SpellSpeed, tags),
                stats.Get(StatIds.SpellRadius, tags),
                stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags),
                stats.Get(StatIds.SpellRange, tags));
            _launchBound = false;
            _carrier = previous;
            if (engine) projectile.LaunchId = projectile.Id; // the first shot names the cast
            projectile.SplitShards = splitShards;
            projectile.Frost = frost;
            if (turns > 0) MakeZigzag(projectile, turns, turnShare);
            if (engine) CardOrbsAtCast(caster, carrier, tags, null, aim, projectile.Damage, projectile.LaunchId, projectile.Id); // Fusion: its twin joins it
            Emit(new GameplayEvent(GameplayEventKind.Cast, caster.Id, -1, projectile.Id, tags, caster.Position, aim, Carriers.SpellSlot(carrier)));
            Trigger(caster, TriggerKind.OnCast, carrier, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = projectile.Id, TargetId = -1, Generation = 0, Position = caster.Position, Direction = aim, Amount = projectile.Damage,
                Scale = 1f, LaunchId = projectile.LaunchId,
            });
        }

        /// <summary>
        /// An "impact" of something that is not a projectile (the arc of a strike, the arrival of a dash, a parry): the carrier's
        /// OnImpact cards (Charge creuse, Fourche, Pilier...) fire there, which is what lets one card sit on any action (KIT §4).
        /// </summary>
        internal void DispatchCarrierImpact(PlayerSimulation owner, Carrier carrier, AugTag tags, int subjectId, int hitTargetId, Vector3 position, Vector3 direction, float amount, int generation = 0, int launch = 0, ulong lineage = 0UL, float scale = 1f)
        {
            if (owner == null || owner.IsRemoved) return;
            _impactTargetId = hitTargetId;
            _impacting++;
            int explosions = _pendingExplosions.Count;
            Trigger(owner, TriggerKind.OnImpact, carrier, new TriggerArgs
            {
                SubjectTags = tags | AugTag.PROJ | AugTag.CARRIERHIT, SubjectId = subjectId, TargetId = hitTargetId, Generation = generation,
                Position = position, Direction = direction, Amount = amount, LaunchId = launch, Lineage = lineage, Scale = launch != 0 ? scale : 0f,
            });
            _impactTargetId = -1;
            _impacting--;
            SurgeImpact(owner, generation, position, explosions);
        }

        // ---- Melee shapes (ARMES §3) ----

        bool StrikeReaches(PlayerSimulation attacker, PlayerSimulation target, WeaponDefinition weapon, float range, float halfArc,
            Vector3 offset, float distance, ref float multiplier, ref Vector3 pushDirection, Vector3 forwardOverride = default)
        {
            Vector3 forward = forwardOverride.sqrMagnitude > 0.5f ? forwardOverride : attacker.ActionDirection;
            if (weapon != null && weapon.lineWidth > 0f)
            {
                float back = attacker.LungeInReach;
                offset += attacker.ActionDirection * back; // from where the blow began
                float along = Vector3.Dot(offset, forward);
                float side = Mathf.Abs(offset.x * forward.z - offset.z * forward.x);
                if (along < back - 0.2f || along > range + target.HitRadius || side > weapon.lineWidth * 0.5f + target.HitRadius) return false;
                if (weapon.tipLength > 0f)
                {
                    if (along >= range - weapon.tipLength) multiplier = weapon.tipMultiplier;
                    else
                    {
                        // The shaft pulls toward the tip: the target slides to where the point is.
                        Vector3 tip = forward * range - offset;
                        if (tip.sqrMagnitude > Epsilon * Epsilon) pushDirection = tip.normalized;
                    }
                }
            }
            else
            {
                if (distance > range + target.HitRadius) return false;
                if (distance > Epsilon && Vector3.Angle(forward, offset + attacker.ActionDirection * attacker.LungeDone) > halfArc) return false; // the lunge does not leave behind who stood in the arc
            }
            if (weapon != null && weapon.backMultiplier > 1f && distance > Epsilon && Vector3.Dot(target.Facing, PlayerSimulation.Planar(target.Position - attacker.Position) / distance) > 0.5f)
                multiplier *= weapon.backMultiplier;
            return true;
        }

        const float BladeBottom = 0.1f; // above the feet: what is not higher is the ground the wielder stands on

        /// <summary>The blade breaks the blocks in front: inside the arc, within reach, at the height of the body. Never the cell under the wielder nor the ground around it.</summary>
        void BreakBlocksInArc(PlayerSimulation attacker, float range, float halfArc)
        {
            var terrain = Terrain;
            if (terrain == null) return;
            int ownX = Mathf.FloorToInt(attacker.Position.x), ownZ = Mathf.FloorToInt(attacker.Position.z);
            float bottom = attacker.Position.y + BladeBottom, top = attacker.Position.y + attacker.Tuning.bodyHeight;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(attacker.Position.x - range)), x1 = Mathf.Min(terrain.Width - 1, Mathf.FloorToInt(attacker.Position.x + range));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(attacker.Position.z - range)), z1 = Mathf.Min(terrain.Depth - 1, Mathf.FloorToInt(attacker.Position.z + range));
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (cx == ownX && cz == ownZ) continue;
                    Vector3 offset = new Vector3(cx + 0.5f - attacker.Position.x, 0f, cz + 0.5f - attacker.Position.z);
                    if (offset.magnitude > range + 0.5f || Vector3.Angle(attacker.ActionDirection, offset) > halfArc) continue;
                    if (!terrain.IsBlocked(cx, cz, bottom, top, out _)) continue;
                    if (!terrain.DestroyBlock(cx, cz)) continue;
                    ForgetTemporary(cx, cz);
                    EmitTerrainChanged(terrain, attacker.Id, cx, cz, 0);
                }
        }

        // ---- Parry (KIT §1) ----

        /// <summary>A parried spell flies back at its caster and becomes the parrier's.</summary>
        void ParryProjectile(ProjectileState p, PlayerSimulation parrier)
        {
            var former = GetPlayer(p.OwnerId);
            Vector3 back = former != null ? PlayerSimulation.Planar(former.Position - p.Position) : -p.Direction;
            p.Direction = back.sqrMagnitude > Epsilon ? back.normalized : -p.Direction;
            p.OwnerId = parrier.Id;
            p.Carrier = Carrier.Parry;
            p.RemainingDistance = Mathf.Max(p.InitialRange, back.magnitude + 1f);
            p.Returning = false;
            p.IgnoreTargetId = -1;
            p.Trail = default;
            p.HitIds?.Clear();
            parrier.ParrySucceeded(former, p.Tags, p.Id);
        }

        /// <summary>A parried strike pushes its author away, slows and dazes them; never twice in a row (parryStunImmunity).</summary>
        void ParryStrike(PlayerSimulation attacker, PlayerSimulation parrier)
        {
            Vector3 away = PlayerSimulation.Planar(attacker.Position - parrier.Position);
            attacker.Push((away.sqrMagnitude > Epsilon ? away.normalized : parrier.Facing) * parrier.Tuning.parryKnockback);
            ApplyStatus(new StatusRequest
            {
                SourceId = parrier.Id, TargetId = attacker.Id, StatusId = "parried", Duration = parrier.Tuning.parrySlowDuration,
                SlowPerStack = parrier.Tuning.parrySlow, MaxStacks = 1,
            });
            parrier.ParrySucceeded(attacker, AugTag.MELEE, attacker.CurrentStrikeId);
            attacker.Stun(parrier.Tuning.parryStun, parrier.Tuning.parryStunImmunity); // after: whoever hears of the parry still sees the blow it stopped
        }
    }
}
