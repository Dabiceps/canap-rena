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

            // Fraction of the fixed step elapsed since the last simulation step (Unity: Time.time - Time.fixedTime).
            float step = Time.fixedDeltaTime;
            float alpha = step > 0f ? Mathf.Clamp01((Time.time - Time.fixedTime) / step) : 1f;
            transform.position = Vector3.Lerp(Simulation.PreviousPosition, Simulation.Position, alpha);

            var look = Simulation.LookDirection;
            look.y = 0f;
            if (look.sqrMagnitude < 1e-6f) return;
            var target = Quaternion.LookRotation(look, Vector3.up);
            float t = turnSmoothing > 0f ? 1f - Mathf.Exp(-Time.deltaTime / turnSmoothing) : 1f;
            transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
        }
    }
}
