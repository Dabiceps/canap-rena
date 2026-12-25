using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Held: powder runs behind the caster; let go, the fire goes back along it, and a closed loop blows up inside (Traînée de poudre). Speed = the fire, range = the longest line, duration = the longest time, knockback = the push of the loop.</summary>
    [Serializable]
    public sealed class PowderTrailShape : SpellShape
    {
        [Tooltip("Damage inside a closed loop, over the damage of the line.")] public float loopShare = 24f / 14f;

        internal override bool Held => true;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.StartPowder(caster, carrier, tags, this);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyPowder(owner, in request);
    }
}
