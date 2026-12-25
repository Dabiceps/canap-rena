using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A plate of ice that returns shots, the caster's too (Miroir). The asset's duration is how long it stands.</summary>
    [Serializable]
    public sealed class MirrorShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            world.CastMirror(caster, carrier, tags, aim, spell != null ? spell.duration : 5f);
        }
        internal override bool OrbitsItself => true;
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyMirror(owner, in request);
    }
}
