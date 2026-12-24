using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// What the metamorphoses change in a player's own simulation. A form replaces how an action is done; the stat sheet of the carrier
    /// and its triggers stay the ones of the card system, so cards never have to know a form (ROGUELITE.md).
    /// </summary>
    public sealed partial class PlayerSimulation
    {
        // Giant (body)
        public const float GiantScale = 1.6f, GiantSpeedFactor = 0.8f, GiantDashFactor = 0.75f, GiantSlamRadius = 2.4f, GiantSlamKnockback = 6f;
        // Flipper (law)
        public const float BounceMinSpeed = 3f, BounceKeep = 0.8f, BounceDamage = 4f;
        /// <summary>Altar: the statue is put down with L1, and L1 cannot be pressed again for this long.</summary>
        public const float AltarPlaceCooldown = 3f;

        /// <summary>Bounces off a wall under the law Flipper (read by tests and presentation).</summary>
        public int Bounces { get; private set; }

        bool HasMorph(MorphKind kind) => Kit.HasMorph(kind);

        /// <summary>Size of the body: 1 normally, 1.6 for the Giant. Hit radius and presentation follow.</summary>
        public float MorphScale => HasMorph(MorphKind.Giant) ? GiantScale : 1f;

        float MorphSpeedFactor => HasMorph(MorphKind.Giant) ? GiantSpeedFactor : 1f;
        float MorphDashFactor => HasMorph(MorphKind.Giant) ? GiantDashFactor : 1f;

        /// <summary>The strike is the living weapon's flight: no blow from the hand.</summary>
        bool StrikeIsReplaced => HasMorph(MorphKind.LivingWeapon);

        /// <summary>L1 puts the altar down instead of casting.</summary>
        bool SpellIsReplaced(int slot) => slot == PlayerKit.MorphSpellSlot && HasMorph(MorphKind.Altar);

        void StepMorphBody()
        {
            if (HasMorph(MorphKind.Giant) && MoveVelocity.sqrMagnitude > 1f)
                _world.BreakBlocksAround(this, Position + Planar(Facing).normalized * 1.1f, 1.0f);
        }

        // The Giant lands: a slam on the dash carrier (its cards play), at the place of the landing.
        void MorphDashEnd()
        {
            if (HasMorph(MorphKind.Giant)) _world.MorphSlam(this, Position);
        }

        // Law Flipper: what a knockback pushes into a wall comes back (never below the minimum speed), and costs a little.
        bool TryBounce(float nx, float nz)
        {
            if (_world.Rules.Law != LawKind.Flipper) return false;
            var normal = new Vector3(nx, 0f, nz);
            if (Vector3.Dot(KnockbackVelocity, normal) > -BounceMinSpeed) return false;
            KnockbackVelocity = Vector3.Reflect(KnockbackVelocity, normal) * BounceKeep;
            Bounces++;
            DamageSelf(BounceDamage, AugTag.None);
            return true;
        }

        /// <summary>A spell of this slot cast from another place (the altar): same spell, same stats, same cards, other origin.</summary>
        internal void CastFrom(Vector3 origin, Vector3 aim, int slot)
        {
            var position = Position;
            var facing = Facing;
            Position = origin;
            Facing = aim;
            var spell = Kit.Spell(slot);
            if (spell == null) _world.LaunchSpell(this, Carriers.Spell(slot), AugTag.PROJ, aim);
            else CastFree(slot, aim);
            Position = position;
            Facing = facing;
        }

        /// <summary>The altar of a player has been put down: starts the cooldown of the L1 button.</summary>
        internal void PlaceAltarCooldown() => _spellCooldowns[PlayerKit.MorphSpellSlot] = AltarPlaceCooldown;
    }
}
