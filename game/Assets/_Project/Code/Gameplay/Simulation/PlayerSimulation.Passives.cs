using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>What the family passives of SORTS_V3 §1 change on a body: farther pushes, shorter dash, drift. Laid by GameplayWorld.Passives.</summary>
    public sealed partial class PlayerSimulation
    {
        const float WeightedDash = 0.5f;

        float _dashScale = 1f;
        float _wetPush = 1f;
        float _weightPause;
        Vector3 _drift;

        /// <summary>Seconds before another elemental reaction can happen on this player.</summary>
        internal float ReactionPause;
        /// <summary>Share of the next blow that comes again (Ombre collée).</summary>
        internal float ShadowShare;

        /// <summary>Length of the current or next dash: half when weighted down (Lesté).</summary>
        public float DashReach => Kit.Stats(Carrier.Dash).Get(StatIds.DashDistance, AugTag.DASH) * _dashScale * MorphDashFactor;

        /// <summary>Trempé: speed of a push, so that it carries 40 % farther (a slide goes with the square of the speed).</summary>
        float PushFactor => Statuses.HasTag(AugTag.WATER) ? _wetPush : 1f;

        internal void Soak(float farther) => _wetPush = Mathf.Sqrt(1f + farther);

        /// <summary>Lesté: false during the respite that follows.</summary>
        internal bool TryWeigh(float seconds, float respite)
        {
            if (_weightPause > 0f) return false;
            _weightPause = seconds + respite;
            return true;
        }

        internal void Drift(Vector3 direction, float speed)
        {
            direction = Planar(direction);
            if (direction.sqrMagnitude > Epsilon) _drift = direction.normalized * speed;
        }

        /// <summary>The drift follows the way the body was really sent.</summary>
        internal void AlignDrift()
        {
            if (Statuses.HasTag(AugTag.WIND) && KnockbackVelocity.sqrMagnitude > 1f) _drift = KnockbackVelocity.normalized * _drift.magnitude;
        }

        // The breeze never carries over the edge.
        Vector3 DriftStep(float dt)
        {
            if (Action == PlayerAction.Dash || !Statuses.HasTag(AugTag.WIND)) return Vector3.zero;
            Vector3 ahead = Position + _drift.normalized * 0.25f;
            bool ground = _world.Terrain != null ? _world.Terrain.TryGetGroundHeight(ahead.x, ahead.z, out _) : _world.Ground == null || _world.Ground.HasGround(ahead);
            return ground ? _drift * dt : Vector3.zero;
        }

        void StepPassives(float dt)
        {
            _weightPause = Mathf.Max(0f, _weightPause - dt);
            ReactionPause = Mathf.Max(0f, ReactionPause - dt);
        }

        void ClearPassives()
        {
            _dashScale = 1f;
            _wetPush = 1f;
            _weightPause = 0f;
            _drift = Vector3.zero;
            ReactionPause = 0f;
        }
    }
}
