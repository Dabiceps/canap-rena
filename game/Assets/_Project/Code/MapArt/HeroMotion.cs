using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Plays the guard, the run and the strike of the hero from the state of the simulation. Looks only, and never ahead or
    /// behind: the strike pose is read from PlayerSimulation.ActionTime, the step from the speed of the player.
    /// Layers (ProjectSetupHero): 0 guard, 1 run, 2 strike (whole body, standing), 3 strike (upper body, running).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HeroMotion : MonoBehaviour
    {
        /// <summary>Speed of the planted foot in the run clip (m/s) and length of its cycle (s), measured by mouvement.py.</summary>
        public const float RunSpeed = 5.97f, RunCycle = 22.4f / 24f;
        /// <summary>Timing of the strike clip: startup, active, recovery (s).</summary>
        const float ClipStartup = 0.06f, ClipActive = 0.10f, ClipRecovery = 0.20f, ClipLength = ClipStartup + ClipActive + ClipRecovery;
        const float StartTime = 0.08f, StopTime = 0.06f, StrikeIn = 0.03f, StrikeOut = 0.08f, HoldUntil = 0.24f;
        static readonly int Run = Animator.StringToHash("Course"), Strike = Animator.StringToHash("Frappe");

        // Strike on the run: the hips belong to the run, so the back adds the turn that the hips give in the whole body strike
        // (clip time, degrees). Set so that the blade covers the arc of the game, from right to left.
        static readonly AnimationCurve Twist = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.06f, -10f), new Keyframe(0.08f, -32f), new Keyframe(0.10f, -52f),
            new Keyframe(0.13f, -70f), new Keyframe(0.16f, -78f), new Keyframe(0.24f, -80f), new Keyframe(ClipLength, -60f));

        PlayerAgent _agent;
        Animator _animator;
        Transform _spine, _chest, _head;
        float _phase, _legYaw, _strikeTime;

        /// <summary>How much of the run is shown (0 = guard, 1 = run), and of the strike.</summary>
        public float RunWeight { get; private set; }
        public float StrikeWeight { get; private set; }

        internal void Init(PlayerAgent agent)
        {
            _agent = agent;
            _animator = GetComponent<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "Spine") _spine = t;
                else if (t.name == "Chest") _chest = t;
                else if (t.name == "Head") _head = t;
            }
        }

        void Update()
        {
            var sim = _agent != null ? _agent.Simulation : null;
            if (sim == null || _animator.speed == 0f) return; // speed 0: hit-stop, the pose is frozen
            float dt = Time.deltaTime;
            StepRun(sim, dt);
            StepStrike(sim, dt);
            _animator.SetLayerWeight(1, RunWeight);
            _animator.SetLayerWeight(2, StrikeWeight * (1f - RunWeight));
            _animator.SetLayerWeight(3, StrikeWeight * RunWeight);
            _animator.Play(Run, 1, _phase);
            _animator.Play(Strike, 2, _strikeTime / ClipLength);
            _animator.Play(Strike, 3, _strikeTime / ClipLength);
        }

        void StepRun(PlayerSimulation sim, float dt)
        {
            // What the player really does: nothing against a wall, and a knockback is not a run.
            var moved = (sim.Position - sim.PreviousPosition) / Time.fixedDeltaTime;
            moved.y = 0f;
            var want = sim.Action == PlayerAction.Dash ? moved : sim.MoveVelocity;
            float speed = sim.State == PlayerLifeState.Alive ? Mathf.Min(want.magnitude, moved.magnitude) : 0f;
            bool runs = speed > 0.3f;
            RunWeight = Mathf.MoveTowards(RunWeight, runs ? 1f : 0f, dt / (runs ? StartTime : StopTime));
            float yaw = 0f, direction = 1f;
            if (runs)
            {
                // The model looks where the player aims, the legs go where the player goes; beyond 100 degrees they step back.
                yaw = Vector3.SignedAngle(_agent.transform.forward, want, Vector3.up);
                if (Mathf.Abs(yaw) > 100f) { yaw -= 180f * Mathf.Sign(yaw); direction = -1f; }
            }
            else if (RunWeight <= 0f) _phase = 0f;
            _legYaw = Mathf.MoveTowardsAngle(_legYaw, yaw, 900f * dt);
            transform.localRotation = Quaternion.Euler(0f, _legYaw, 0f);
            _phase = Mathf.Repeat(_phase + direction * Mathf.Min(speed / RunSpeed, 1.7f) * dt / RunCycle, 1f);
        }

        void StepStrike(PlayerSimulation sim, float dt)
        {
            if (!sim.IsStriking)
            {
                StrikeWeight = Mathf.MoveTowards(StrikeWeight, 0f, dt / StrikeOut);
                return;
            }
            // The three phases of the clip are stretched on those of the simulation, whatever the tuning.
            var tuning = sim.Tuning;
            float t = sim.ActionTime + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            if (t < tuning.strikeStartup) _strikeTime = ClipStartup * t / tuning.strikeStartup;
            else if (t < tuning.strikeStartup + tuning.strikeActive) _strikeTime = ClipStartup + ClipActive * (t - tuning.strikeStartup) / Mathf.Max(tuning.strikeActive, 1e-4f);
            else _strikeTime = ClipStartup + ClipActive + ClipRecovery * Mathf.Clamp01((t - tuning.strikeStartup - tuning.strikeActive) / Mathf.Max(tuning.strikeRecovery, 1e-4f));
            _strikeTime = Mathf.Min(_strikeTime, ClipLength * 0.999f);
            float target = 1f - Mathf.SmoothStep(0f, 1f, (_strikeTime - HoldUntil) / (ClipLength - HoldUntil));
            StrikeWeight = Mathf.Min(Mathf.MoveTowards(StrikeWeight, 1f, dt / StrikeIn), target);
        }

        void LateUpdate()
        {
            if (_spine == null || _chest == null || _head == null) return; // also during a hit-stop: the animator writes the frozen pose again every frame
            // the legs are turned toward the movement: the back turns the chest and the head toward the aim again
            float twist = Twist.Evaluate(_strikeTime) * StrikeWeight * RunWeight, yaw = twist - _legYaw;
            if (Mathf.Abs(yaw) + Mathf.Abs(twist) < 0.1f) return;
            _spine.rotation = Quaternion.AngleAxis(yaw * 0.45f, Vector3.up) * _spine.rotation;
            _chest.rotation = Quaternion.AngleAxis(yaw * 0.55f, Vector3.up) * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(-twist * 0.6f, Vector3.up) * _head.rotation; // eyes on the target
        }
    }
}
