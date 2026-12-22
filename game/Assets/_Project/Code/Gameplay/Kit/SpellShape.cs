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
    }
}
