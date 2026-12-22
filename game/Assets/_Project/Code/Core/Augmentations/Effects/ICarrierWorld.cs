using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>What the cards that sit on a strike, a dash, a parry or a non-projectile spell need from the world (KIT §4).</summary>
    public interface ICarrierWorld
    {
        /// <summary>A round blow of <paramref name="radius"/> after <paramref name="delay"/> seconds, at a point or on the owner (follow) at that moment.</summary>
        void Pulse(int ownerId, Carrier carrier, AugTag tags, Vector3 center, bool followOwner, float radius, float damage, float delay, int generation);

        /// <summary>The owner is carried <paramref name="distance"/> metres along <paramref name="direction"/>, then slides to a stop.</summary>
        void Propel(int ownerId, Vector3 direction, float distance);

        /// <summary>One more hit on <paramref name="targetId"/> after <paramref name="delay"/> seconds, wherever it is, then pushed <paramref name="throwDistance"/> metres along <paramref name="direction"/>.</summary>
        void DelayedHit(int ownerId, Carrier carrier, AugTag tags, int targetId, float damage, float delay, float throwDistance, Vector3 direction, int generation);

        /// <summary>Hits the nearest living enemy within <paramref name="radius"/> of <paramref name="from"/>, except <paramref name="excludeId"/>. Returns its id, -1 if none.</summary>
        int HitNearest(int ownerId, Carrier carrier, AugTag tags, Vector3 from, int excludeId, float radius, float damage, int generation);
    }
}
