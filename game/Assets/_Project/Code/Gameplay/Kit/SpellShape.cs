using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What a cast does. One shape = one class, stateless; the numbers come from the carrier's stats.</summary>
    [Serializable]
    public abstract class SpellShape
    {
        internal abstract void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim);

        /// <summary>The button is kept down while the spell lasts.</summary>
        internal virtual bool Held => false;

        /// <summary>The spell is still out and its button does something to it (Zigzag turns, Muraille falls).</summary>
        internal virtual bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => false;

        /// <summary>The button pressed again while <see cref="CanRecast"/>. The recharge is not looked at.</summary>
        internal virtual void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) { }
    }
}
