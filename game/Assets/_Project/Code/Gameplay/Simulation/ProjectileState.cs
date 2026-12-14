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
        /// <summary>Rebounds left on bouncing surfaces (stat Bounces at creation).</summary>
        public int BouncesLeft;
        /// <summary>Fraction of damage lost per rebound (stat BounceDamageFalloff at creation).</summary>
        public float BounceDamageFalloff;
        /// <summary>Trail left on the ground while flying (set by an effect that follows this projectile).</summary>
        public TrailSpec Trail;
        public float TrailCarry;
        /// <summary>Created by an effect: the world fires OnCast for it at the next flush so inheritable effects apply.</summary>
        internal bool CastPending;
        /// <summary>Player this projectile cannot hit (the one its parent just hit: split shards leave from inside it). -1 = none.</summary>
        public int IgnoreTargetId = -1;
    }
}
