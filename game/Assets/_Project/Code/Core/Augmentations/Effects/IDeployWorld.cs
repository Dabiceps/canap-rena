using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// What the simulation exposes to effects that lay objects or protections (mine, decoy, shield, lightning path,
    /// second explosion). Separate from IEffectWorld; an effect asks for it with <c>context.World as IDeployWorld</c>.
    /// </summary>
    public interface IDeployWorld
    {
        /// <summary>
        /// Lays a mine: armed after <paramref name="armSeconds"/>, it explodes (<paramref name="blastRadius"/>,
        /// <paramref name="damage"/>) when an enemy body comes within <paramref name="triggerRadius"/>. At most
        /// <paramref name="maxPerOwner"/> per owner: the oldest disappears first.
        /// </summary>
        void PlaceMine(int ownerId, Vector3 position, float armSeconds, float triggerRadius, float blastRadius,
            float damage, int maxPerOwner, AugTag tags, int generation);

        /// <summary>Leaves a decoy for <paramref name="seconds"/>: after <paramref name="fireDelay"/> it casts one base spell at the nearest enemy.</summary>
        void SpawnDecoy(int ownerId, Vector3 position, Vector3 direction, float seconds, float fireDelay, int maxPerOwner, int generation);

        /// <summary>A shield absorbing up to <paramref name="amount"/> damage for <paramref name="seconds"/>. Does not stack: the best one wins.</summary>
        void GrantShield(int playerId, float amount, float seconds);

        /// <summary>Hits every enemy within <paramref name="halfWidth"/> of the segment (on hit effects apply).</summary>
        void LineStrike(int ownerId, Vector3 from, Vector3 to, float halfWidth, float damage, AugTag tags, int generation);

        /// <summary>A second explosion <paramref name="distance"/> metres from <paramref name="center"/>, in a seeded random direction.</summary>
        void ChainExplosion(int ownerId, Vector3 center, float distance, float radius, float damage, AugTag tags, int generation);
    }
}
