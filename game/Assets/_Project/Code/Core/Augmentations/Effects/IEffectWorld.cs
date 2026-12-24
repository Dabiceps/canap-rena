using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>What the simulation exposes to effects. Implemented by Gameplay, faked in tests.</summary>
    public interface IEffectWorld
    {
        void Spawn(in SpawnRequest request);
    }

    /// <summary>The 5 offensive object kinds of GDD §4.3.</summary>
    public enum OffensiveKind
    {
        Projectile = 0,
        Strike = 1,
        Explosion = 2,
        Zone = 3,
        Summon = 4,
    }

    /// <summary>What a spawned zone follows: nothing (lies where it is), the projectile that fired the trigger (trail), or its owner (dash trail).</summary>
    public enum FollowKind
    {
        None = 0,
        Projectile = 1,
        Owner = 2,
    }

    public struct SpawnRequest
    {
        public int OwnerId;
        public string SourceAugmentationId;
        public OffensiveKind Kind;
        /// <summary>Carrier of the object; left at None, the world fills in the one of the trigger being resolved.</summary>
        public Carrier Carrier;
        public AugTag Tags;
        public int Generation;
        /// <summary>Explicit follow mode; the simulation never guesses it from tags or ids. FollowSubjectId is read only for Projectile.</summary>
        public FollowKind Follow;
        public int FollowSubjectId;
        public Vector3 Position;
        public Vector3 Direction;
        public float Duration;
        public float Damage;
        public float Radius;
        /// <summary>Projectile only: distance to fly in metres. 0 = Duration x speed if Duration is set, else the owner's range stat.</summary>
        public float Range;
        /// <summary>Set by a card that copies its subject in a fan (Salve, Fourche), 0 otherwise: the share of the subject the copy is worth.</summary>
        public float CopyFactor;
        /// <summary>Degrees between the direction of the subject and this copy, and between two neighbours of the fan.</summary>
        public float CopyTurn, CopyStep;
        /// <summary>BUILDS.md: the cards that acted on the ancestors (plus the one that makes this), the size relative to the first shot, the cast it belongs to.</summary>
        public ulong Lineage;
        /// <summary>The copies are made all around a place (a ring), not side by side in a fan.</summary>
        public bool Ring;
        public float Scale;
        /// <summary>Size of this object relative to the one that made it (a child: 0.65). 0 = not set, read as 1.</summary>
        public float ScaleToMother;
        public int LaunchId;
    }
}
