using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What the spells of the third lot do to a body: carried on a piece of ground, slowed by what it holds, turned in the middle of a dash.</summary>
    public sealed partial class PlayerSimulation
    {
        /// <summary>Share of the walking speed left by the spell being held (Déménagement 0.7, Roulis 0). Set by the world at every step.</summary>
        internal float CarrySpeed = 1f;
        /// <summary>Stands on a piece of ground in the air (Déménagement): nothing under it, yet it does not fall. Set by the world at every step.</summary>
        internal bool Lifted;
        const float ThrownFrom = 1.5f; // m/s: a slower knockback is somebody standing

        /// <summary>In the middle of a dash or of a knockback.</summary>
        internal bool IsThrown => State == PlayerLifeState.Alive && (Action == PlayerAction.Dash || KnockbackVelocity.magnitude > ThrownFrom);

        /// <summary>Saute de vent: the dash or the knockback goes on that way, with the same speed.</summary>
        internal void Redirect(Vector3 direction)
        {
            direction = Planar(direction).normalized;
            if (Action == PlayerAction.Dash) ActionDirection = direction;
            if (KnockbackVelocity.magnitude > ThrownFrom) KnockbackVelocity = direction * KnockbackVelocity.magnitude;
        }

        /// <summary>Put there, the frame before kept (it is seen moving). The world made sure of the place.</summary>
        internal void StandAt(Vector3 position)
        {
            Position = position;
            TimeOffGround = 0f;
            _dropSpeed = 0f;
        }

        /// <summary>Whoever moves it gets the credit of a fall.</summary>
        internal void CreditTo(int playerId) { if (playerId != Id) LastAttackerId = playerId; }

        /// <summary>The spell found nothing to act on: its button comes back soon.</summary>
        internal void Refund(Carrier carrier, float left)
        {
            int slot = Carriers.SpellSlot(carrier);
            _spellCooldowns[slot] = Mathf.Min(_spellCooldowns[slot], left);
        }
    }
}
