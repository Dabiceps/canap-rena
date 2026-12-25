using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>One projectile along the aim (the base spell).</summary>
    [Serializable]
    public sealed class ProjectileShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.LaunchSpell(caster, carrier, tags, aim);
        internal override bool FliesAsShot => true;
    }
}
