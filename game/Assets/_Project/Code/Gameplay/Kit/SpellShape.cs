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

        /// <summary>
        /// BUILDS (passe « tous les sorts »): the spell is a shot (a <c>ProjectileState</c> made by LaunchSpell), so its copies are shots too
        /// and its cards act through the shot engine. The other spells enter the engine through their strong moment and <see cref="SpawnChild"/>.
        /// </summary>
        internal virtual bool FliesAsShot => false;

        /// <summary>True when <see cref="SpawnChild"/> is overridden: the spell is one the cards copy as itself, not as a shot.</summary>
        internal virtual bool MakesChildren => false;

        /// <summary>
        /// The 6 cards of the ball (Semis, Pluie, Satellites, Avalanche, Laisse, Fusion): every spell the cards can copy, or that flies as a shot, takes them.
        /// Each one acts on the gesture of the spell, in its own step (GameplayWorld.SixCards.cs).
        /// </summary>
        internal bool AcceptsBuildCard(string cardId) => (MakesChildren || FliesAsShot)
            && (cardId is "AUG_PROJ_SOW" or "AUG_PROJ_RAIN" or "AUG_PROJ_AVALANCHE" or "AUG_PROJ_LEASH" or "AUG_PROJ_FUSION" or "AUG_PROJ_SATELLITES");

        /// <summary>Satellites: the object of the spell itself goes round the caster. False: three small copies do, and the spell is cast as usual.</summary>
        internal virtual bool OrbitsItself => false;

        /// <summary>
        /// A reduced copy of this very spell, made by a card at the strong moment (or at the cast, for an echo): at <c>request.Position</c>, along
        /// <paramref name="direction"/>, at <c>request.Scale</c>, with the lineage and the launch of the request. True when the shape made it;
        /// false leaves the old rule (a plain shot) in place.
        /// </summary>
        internal virtual bool SpawnChild(GameplayWorld world, PlayerSimulation owner, in SpawnRequest request, AugTag tags, Vector3 direction) => false;

        /// <summary>A card that would do nothing on this very spell: it is not offered for it. The exception, one line of reason each.</summary>
        internal virtual bool Refuses(string cardId) => false;
    }
}
