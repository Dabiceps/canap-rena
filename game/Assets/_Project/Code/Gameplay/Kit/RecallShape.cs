using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A spark left on the ground; pressed again the caster comes back to it as lightning (Retour). The asset's duration is how long the spark lasts.</summary>
    [Serializable]
    public sealed class RecallShape : SpellShape
    {
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
        {
            var spell = caster.Kit.Spell(Carriers.SpellSlot(carrier));
            world.CastRecall(caster, carrier, tags, aim, spell != null ? spell.duration : 4f);
        }
        internal override bool CanRecast(GameplayWorld world, PlayerSimulation caster, Carrier carrier) => world.CanRecall(caster, carrier);
        internal override void Recast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, Vector3 aim) => world.FireRecall(caster, carrier);
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => world.CopyRecall(owner, in request);
    }
}
