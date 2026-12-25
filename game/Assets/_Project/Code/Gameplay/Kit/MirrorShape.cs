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
        // Passe « tous les sorts » : this spell has no path of its own to copy at a small size, its child is a spark of its element (a short line from the place of the moment).
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopySpark(owner, in request, tags, direction); return true; }
    }
}
