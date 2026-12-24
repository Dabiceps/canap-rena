using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>The caster becomes untouchable ice; a second press (after 0.4 s) or the end of the time bursts it (Gla�on). The asset's duration is the time as a block.</summary>
    [Serializable]
    public sealed class IceBlockShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            world.CastIceBlock(caster, carrier, tags, aim, spell != null ? spell.duration : 0.9f);
        }
        internal override bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => world.CanBurstIceBlock(caster, carrier);
        internal override void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) => world.BurstIceBlock(caster, carrier);
        // Passe « tous les sorts » : this spell has no path of its own to copy at a small size, its child is a spark of its element (a short line from the place of the moment).
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopySpark(owner, in request, tags, direction); return true; }
    }
}
