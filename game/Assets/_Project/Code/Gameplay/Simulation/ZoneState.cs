using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What a moving emitter (projectile, dasher) drops on the ground: a zone segment every zoneSegmentSpacing metres.</summary>
    public struct TrailSpec
    {
        public bool Active;
        public int OwnerId;
        /// <summary>Segments of one trail share it: a target takes damage once per tick per group, not once per overlapping segment.</summary>
        public int GroupId;
        public Carrier Carrier;
        public AugTag Tags;
        public int Generation;
        public float Duration;
        public float DamagePerSecond;
        public float Radius;
    }

    /// <summary>A circular ground zone with a lifetime and damage per second. Lives in a fixed pool (GameplayWorld.Zones): read Active.</summary>
    public sealed class ZoneState
    {
        public bool Active;
        public int Id;
        public int GroupId;
        public Carrier Carrier;
        public int OwnerId;
        public AugTag Tags;
        public int Generation;
        public Vector3 Position;
        public float Radius;
        public float DamagePerSecond;
        public float Duration;
        public float Remaining;
    }
}
