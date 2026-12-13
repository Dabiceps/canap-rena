using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Minimal scene adapter: registers a player in the GameplayWorldHost, feeds it the command of a
    /// PlayerCommandSource (none = idle, e.g. a target dummy) and copies the simulated position and facing
    /// to the transform. No VFX, no animation: presentation listens to GameplayWorldHost.GameplayEventRaised.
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

        internal PlayerCommand ReadCommand()
            => commandSource != null && commandSource.isActiveAndEnabled ? commandSource.ReadCommand() : default;

        void LateUpdate()
        {
            if (Simulation == null) return;
            transform.position = Simulation.Position;
            var facing = Simulation.Facing;
            if (facing.sqrMagnitude < 1e-6f) return;
            var target = Quaternion.LookRotation(facing, Vector3.up);
            float t = turnSmoothing > 0f ? 1f - Mathf.Exp(-Time.deltaTime / turnSmoothing) : 1f;
            transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
        }
    }
}
