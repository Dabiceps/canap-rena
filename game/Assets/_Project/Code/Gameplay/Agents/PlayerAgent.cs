using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Minimal scene adapter: registers a player in the GameplayWorldHost, feeds it the command of a
    /// PlayerCommandSource (none = idle, e.g. a target dummy) and copies the simulated position and look direction
    /// to the transform. The displayed position is interpolated between the two last simulation steps (the
    /// simulation runs at the fixed step, the screen at 60 Hz or more). No VFX, no animation: presentation
    /// listens to GameplayWorldHost.GameplayEventRaised.
    /// </summary>
    public sealed class PlayerAgent : MonoBehaviour
    {
        [SerializeField] PlayerTuning tuning;
        [Tooltip("Empty = a PlayerCommandSource on this GameObject, else idle.")]
        [SerializeField] PlayerCommandSource commandSource;
        [Tooltip("Visual turn smoothing (GDD §9.1: 0.05 s). The simulated facing is instant.")]
        [SerializeField, Min(0f)] float turnSmoothing = 0.05f;

        public PlayerSimulation Simulation { get; private set; }
        public PlayerCommandSource CommandSource => commandSource;

        // Visual hit-stop (presentation hook): freezes the displayed pose, never the simulation.
        float _freezeUntil;
        float _catchUp = 0.06f;
        bool _wasFrozen;
        Vector3 _catchOffset;
        float _deadSince = -1f;
        Animator[] _animators;
        ParticleSystem[] _particles;
        float[] _animatorSpeeds;      // speed before the freeze, restored as is
        bool[] _particlesWerePlaying; // only these are resumed at the thaw
        bool _playbackFrozen;

        /// <summary>
        /// Freezes the displayed pose, animation and particles for <paramref name="seconds"/> (added to what remains,
        /// total capped at <paramref name="cap"/>). Afterwards the visual rejoins the simulation within about <paramref name="catchUp"/> s.
        /// </summary>
        public void FreezeVisual(float seconds, float cap, float catchUp)
        {
            float remaining = Mathf.Max(_freezeUntil - Time.time, 0f);
            _freezeUntil = Time.time + CanapRena.Core.FreezeMath.Extend(remaining, seconds, cap);
            _catchUp = Mathf.Max(catchUp, 0.001f);
            if (_animators == null)
            {
                _animators = GetComponentsInChildren<Animator>(true);
                _animatorSpeeds = new float[_animators.Length];
            }
            if (_particles == null)
            {
                _particles = GetComponentsInChildren<ParticleSystem>(true);
                _particlesWerePlaying = new bool[_particles.Length];
            }
            if (!_playbackFrozen) SetFrozenPlayback(true); // a second hit during a freeze must not overwrite the saved state
        }

        /// <summary>Online: the simulation just corrected this player by -<paramref name="jump"/>; the picture glides there in about 0.1 s. A teleport stays one.</summary>
        internal void Soften(Vector3 jump)
        {
            if (jump.sqrMagnitude > 4f) return;
            _catchOffset += jump;
            _catchUp = 0.1f;
        }

        void SetFrozenPlayback(bool frozen)
        {
            _playbackFrozen = frozen;
            if (_animators != null)
                for (int i = 0; i < _animators.Length; i++)
                {
                    if (_animators[i] == null) continue;
                    if (frozen) { _animatorSpeeds[i] = _animators[i].speed; _animators[i].speed = 0f; }
                    else _animators[i].speed = _animatorSpeeds[i];
                }
            if (_particles != null)
                for (int i = 0; i < _particles.Length; i++)
                {
                    if (_particles[i] == null) continue;
                    if (frozen)
                    {
                        _particlesWerePlaying[i] = _particles[i].isPlaying;
                        if (_particlesWerePlaying[i]) _particles[i].Pause(false);
                    }
                    else if (_particlesWerePlaying[i]) _particles[i].Play(false);
                }
        }

        void Start()
        {
            if (tuning == null)
            {
                Debug.LogWarning($"[PlayerAgent] {name}: no PlayerTuning assigned, using §9.1 defaults.", this);
                tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            }
            if (commandSource == null) commandSource = GetComponent<PlayerCommandSource>();
            Simulation = GameplayWorldHost.Instance.Register(this, tuning, transform.position);
        }

        void OnDestroy()
        {
            // Never create the host while shutting down: only unregister from a live one.
            var host = GameplayWorldHost.Current;
            if (host != null && Simulation != null) host.Unregister(this);
        }

        internal PlayerCommand ReadCommand()
            => commandSource != null && commandSource.isActiveAndEnabled ? commandSource.ReadCommand() : default;

        void LateUpdate()
        {
            if (Simulation == null) return;

            if (Time.time < _freezeUntil) { _wasFrozen = true; return; }
            bool justUnfrozen = _wasFrozen;
            if (justUnfrozen)
            {
                _wasFrozen = false;
                SetFrozenPlayback(false);
            }

            // Fraction of the fixed step elapsed since the last simulation step (Unity: Time.time - Time.fixedTime).
            float step = Time.fixedDeltaTime;
            float alpha = step > 0f ? Mathf.Clamp01((Time.time - Time.fixedTime) / step) : 1f;
            var simPos = Vector3.Lerp(Simulation.PreviousPosition, Simulation.Position, alpha);
            if (justUnfrozen) _catchOffset = transform.position - simPos; // no visible jump after a hit-stop
            if (_catchOffset.sqrMagnitude > 1e-8f) _catchOffset *= Mathf.Exp(-3f * Time.deltaTime / _catchUp);
            else _catchOffset = Vector3.zero;
            transform.position = simPos + _catchOffset;
            // The simulation stops a fall at 1.1 m: the image keeps falling (FEEL §3), then the body is simply gone from view.
            if (Simulation.State == PlayerLifeState.Dead && Simulation.LastDeathCause == DeathCause.Fall)
            {
                if (_deadSince < 0f) _deadSince = Time.time;
                float fallen = Time.time - _deadSince;
                float v0 = Mathf.Sqrt(2f * tuning.fallGravity * tuning.fallDeathDepth);
                transform.position += Vector3.down * Mathf.Min(8f, v0 * fallen + 0.5f * tuning.fallGravity * fallen * fallen);
            }
            else _deadSince = -1f;

            var look = Simulation.LookDirection;
            look.y = 0f;
            if (look.sqrMagnitude < 1e-6f) return;
            var target = Quaternion.LookRotation(look, Vector3.up);
            float t = turnSmoothing > 0f ? 1f - Mathf.Exp(-Time.deltaTime / turnSmoothing) : 1f;
            transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
        }
    }
}
