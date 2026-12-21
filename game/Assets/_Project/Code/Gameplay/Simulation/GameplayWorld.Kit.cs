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
            _carrier = carrier;
            player.Loadout.Dispatch(kind, in args);
            if (carrier != Carrier.None) player.Kit.Loadout(carrier)?.Dispatch(kind, in args);
            _carrier = previous;
        }

        /// <summary>The projectile of a cast, with the numbers of its carrier.</summary>
        internal void LaunchSpell(PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            var stats = caster.Kit.Stats(carrier);
            var previous = _carrier;
            _carrier = carrier;
            var projectile = CreateProjectile(caster.Id, caster.Position, aim, tags, 0,
                stats.Get(StatIds.SpellDamage, tags),
                stats.Get(StatIds.SpellSpeed, tags),
                stats.Get(StatIds.SpellRadius, tags),
                stats.Get(StatIds.SpellKnockback, tags) * stats.Get(StatIds.Knockback, tags),
                stats.Get(StatIds.SpellRange, tags));
            _carrier = previous;
            Emit(new GameplayEvent(GameplayEventKind.Cast, caster.Id, -1, projectile.Id, tags, caster.Position, aim, Carriers.SpellSlot(carrier)));
            Trigger(caster, TriggerKind.OnCast, carrier, new TriggerArgs
            {
                SubjectTags = tags, SubjectId = projectile.Id, TargetId = -1, Generation = 0, Position = caster.Position, Direction = aim, Amount = projectile.Damage,
            });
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

        /// <summary>A parried strike pushes its author away and slows them.</summary>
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
        }
    }
}
