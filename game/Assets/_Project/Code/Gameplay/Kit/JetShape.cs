using System;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Held: the caster flies away from its aim, over the void too, and burns what is behind it (Réacteur). Speed, range (length of the jet), radius (half its width) and duration come from the asset.</summary>
    [Serializable]
    public sealed class JetShape : SpellShape
    {
        [Tooltip("Seconds between two burns of the same body.")] public float tick = 0.3f;
        [Tooltip("Burns a body can take in one flight.")] public int maxTicks = 3;
        [Tooltip("The jet coughs during these last seconds.")] public float warning = 0.35f;
        [Tooltip("Shortest flight, for a simple press.")] public float shortest = 0.2f;

        internal override bool Held => true;
        internal override void Cast(GameplayWorld world, PlayerSimulation caster, Carrier carrier, AugTag tags, Vector3 aim)
            => world.StartJet(caster, carrier, tags, this);
        // Passe « tous les sorts » : this spell has no path of its own to copy at a small size, its child is a spark of its element (a short line from the place of the moment).
        internal override bool MakesChildren => true;
        internal override bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) { world.CopySpark(owner, in request, tags, direction); return true; }
    }
}
