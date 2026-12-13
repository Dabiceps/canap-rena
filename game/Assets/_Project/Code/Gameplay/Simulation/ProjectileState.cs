using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A simulated projectile (base spell or spawned by an effect).</summary>
    public sealed class ProjectileState
    {
        public int Id;
        public int OwnerId;
        public AugTag Tags;
        public int Generation;
        public Vector3 Position;
        public Vector3 Direction;
        public float Speed;
        public float Radius;
        public float Damage;
        public float Knockback;
        public float RemainingDistance;
        public bool Alive = true;
    }
}
