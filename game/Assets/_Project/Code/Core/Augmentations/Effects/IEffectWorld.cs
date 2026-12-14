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

    public struct SpawnRequest
    {
        public int OwnerId;
        public string SourceAugmentationId;
        public OffensiveKind Kind;
        public AugTag Tags;
        public int Generation;
        public int FollowSubjectId;
        public Vector3 Position;
        public Vector3 Direction;
        public float Duration;
        public float Damage;
        public float Radius;
        /// <summary>Projectile only: distance to fly in metres. 0 = Duration x speed if Duration is set, else the owner's range stat.</summary>
        public float Range;
    }
}
