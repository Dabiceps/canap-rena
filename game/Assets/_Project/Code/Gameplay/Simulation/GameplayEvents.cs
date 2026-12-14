using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    public enum GameplayEventKind
    {
        Strike = 0,
        Cast = 1,
        Dash = 2,
        Hit = 3,
        Fall = 4,
        Death = 5,
        /// <summary>
        /// A projectile stopped on a wall, cover or hillside. PlayerId = owner, SubjectId = projectile id, Position = impact
        /// point, Direction = its flight direction, Amount = 1 if the surface bounces (rebound not simulated yet), else 0.
        /// </summary>
        ProjectileImpact = 6,
    }

    public enum DeathCause
    {
        None = 0,
        Health = 1,
        Fall = 2,
    }

    /// <summary>
    /// Gameplay event for presentation (animation, VFX, SFX, camera). The simulation only emits;
    /// it never calls the presentation. PlayerId = the actor (attacker for Hit, victim for Death/Fall).
    /// </summary>
    public readonly struct GameplayEvent
    {
        public readonly GameplayEventKind Kind;
        public readonly int PlayerId;
        /// <summary>Hit: target. Death: killer (-1 if none).</summary>
        public readonly int OtherId;
        public readonly int SubjectId;
        public readonly AugTag Tags;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        /// <summary>Hit: damage dealt. Others: 0.</summary>
        public readonly float Amount;
        public readonly DeathCause Cause;

        public GameplayEvent(GameplayEventKind kind, int playerId, int otherId, int subjectId, AugTag tags,
            Vector3 position, Vector3 direction, float amount = 0f, DeathCause cause = DeathCause.None)
        {
            Kind = kind;
            PlayerId = playerId;
            OtherId = otherId;
            SubjectId = subjectId;
            Tags = tags;
            Position = position;
            Direction = direction;
            Amount = amount;
            Cause = cause;
        }
    }

    public interface IGameplayEventSink
    {
        void OnGameplayEvent(in GameplayEvent e);
    }
}
