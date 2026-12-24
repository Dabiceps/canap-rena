using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>A simulated projectile (base spell or spawned by an effect).</summary>
    public sealed class ProjectileState
    {
        public int Id;
        public int OwnerId;
        public Carrier Carrier;
        /// <summary>Crossbow: damage once it has flown farther than NearRange (0 = no fall-off).</summary>
        public float FarDamage, NearRange;
        public AugTag Tags;
        public int Generation;
        /// <summary>BUILDS.md: the cards that acted on the ancestors of this shot (a card acts once per lineage), its size relative to the first shot of the cast,
        /// the size of its mother (1 for the first shot), and the cast it belongs to (counted for the 40 objects and the 60 damage per person).</summary>
        public ulong Lineage;
        public float Scale = 1f;
        public float ScaleToMother = 1f;
        public int LaunchId;
        public Vector3 Position;
        public Vector3 Direction;
        public float Speed;
        public float Radius;
        public float Damage;
        public float Knockback;
        public float RemainingDistance;
        public bool Alive = true;
        /// <summary>Aimant à sorts: 0 not looked at yet, 1 this projectile pulls its owner's others and merges them, 2 it does not.</summary>
        public sbyte SpellMagnet;
        /// <summary>Pic fendu: it breaks on the first body it touches and this many shards (more on a chilled target) leave behind it. 0 = a plain shot.</summary>
        public int SplitShards;
        /// <summary>Pic fendu: the band of frost it leaves on the ground it flies over (default = none).</summary>
        public FrostBandSpec Frost;
        internal FrostBand FrostLast;
        internal int FrostLastId, FrostPieces;
        /// <summary>A shard of a broken spike: drawn as one, and its own landing wakes no card (the break already did).</summary>
        public bool Shard;
        /// <summary>Zigzag: turns its caster can still give it by pressing again, and what each one adds to the damage.</summary>
        public int TurnsLeft;
        public float TurnDamage;
        /// <summary>Zigzag: where it left and every corner since (null for anything else): the broken line it draws.</summary>
        public System.Collections.Generic.List<Vector3> Corners;
        /// <summary>The mirrored shot of a shadow: its landing is the strong moment of the shadow spell.</summary>
        public bool ShadowShot;
        internal int ShadowId = -1;
        /// <summary>A shot of the weapon: what it puts in the gauge of its target (base damage, cards not counted) and the attack it belongs to.</summary>
        public float Gauge, FarGauge;
        public int AttackId;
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
        /// <summary>Targets it can still pass through (stat Pierce at creation).</summary>
        public int PierceLeft;
        /// <summary>Degrees per second (stat SeekTurnRate at creation, 0 = off) toward the nearest enemy inside SeekCone.</summary>
        public float SeekTurnRate;
        /// <summary>Half-angle in degrees of the homing cone, around the current direction (stat SeekCone at creation).</summary>
        public float SeekCone;
        /// <summary>Comes back to its owner at the end of its range (stat BoomerangReturn at creation).</summary>
        public bool BoomerangReturn;
        /// <summary>Damage multiplier applied when the return starts (stat BoomerangReturnDamage at creation).</summary>
        public float ReturnDamageFactor;
        /// <summary>Range given at creation: the return leg gets twice this budget at most.</summary>
        public float InitialRange;
        /// <summary>True during the return leg.</summary>
        public bool Returning;
        /// <summary>Targets already hit during the current pass (only allocated for a piercing or returning projectile).</summary>
        internal System.Collections.Generic.List<int> HitIds;

        // ---- BUILDS: what the new cards give a shot (read from the stats of its carrier when it is created) ----
        public float StartRadius, GrowRate;
        public float SowStep, SowCarry; public int SowCount;
        public bool Fusion; public int Fused; public float Age;
        public bool Leash; public Vector3 LeashAim;
        /// <summary>Satellites: turns around its owner at OrbitAngle degrees until the owner casts again (or OrbitTime runs out).</summary>
        public bool Orbiting; public float OrbitAngle, OrbitTime;
        /// <summary>Pluie: seconds left before it falls (0 = not a rain), and the angle between its direction and its caster's aim at the cast.</summary>
        public float RainTime, RainYaw;

        internal bool HasHit(int targetId) => HitIds != null && HitIds.Contains(targetId);
    }
}
