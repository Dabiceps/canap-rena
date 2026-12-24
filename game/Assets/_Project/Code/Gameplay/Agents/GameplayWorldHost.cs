using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Owns the scene's GameplayWorld and steps it in FixedUpdate with the commands of the registered PlayerAgents.
    /// Created on demand by the first PlayerAgent. Presentation listens to GameplayEventRaised.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameplayWorldHost : MonoBehaviour, IGameplayEventSink, IAugmentationEventSink
    {
        [Tooltip("Layers that count as ground.")]
        [SerializeField] LayerMask groundMask = ~0;
        [Tooltip("Ray start above the player's feet, and depth below them.")]
        [SerializeField] float probeHeight = 0.5f;
        [SerializeField] float probeDepth = 1.5f;

        static GameplayWorldHost _instance;
        readonly List<PlayerAgent> _agents = new List<PlayerAgent>();

        public GameplayWorld World { get; private set; }
        /// <summary>
        /// Optional round driver, set by the match host (null = free play, e.g. ControllerTest). Each fixed step:
        /// commands (empty while !Round.AcceptsInput), World.Step, then Round.Step.
        /// </summary>
        public RoundController Round { get; set; }
        public event Action<GameplayEvent> GameplayEventRaised;
        /// <summary>Augmentation presentation hooks (VFX / SFX ids, icon id), relayed from the loadouts.</summary>
        public event Action<AugmentationTriggeredEvent> AugmentationTriggered;
        public event Action<AugmentationAcquiredEvent> AugmentationAcquired;
        /// <summary>A system that handles GameplayWorld.UnhandledSpawns sets this to silence the one-time warning.</summary>
        public bool UnhandledSpawnsConsumed { get; set; }
        bool _warnedUnhandledSpawns;

        /// <summary>Online: makes the fixed steps in place of this class (null = the local game).</summary>
        public Action<float> Stepper { get; set; }
        /// <summary>Online: hears the simulation first and gives back what the screen may show, once, through the Tell methods.</summary>
        public IGameplayEventSink EventRelay { get; set; }
        public IAugmentationEventSink AugmentationRelay { get; set; }

        /// <summary>Online: the body of a player who left the session goes away (the simulation already removed them).</summary>
        public void Hide(int playerId)
        {
            for (int i = 0; i < _agents.Count; i++)
                if (_agents[i] != null && _agents[i].Simulation != null && _agents[i].Simulation.Id == playerId && _agents[i].gameObject.activeSelf) _agents[i].gameObject.SetActive(false);
        }

        /// <summary>Online: see PlayerAgent.Soften.</summary>
        public void Soften(int playerId, Vector3 jump)
        {
            for (int i = 0; i < _agents.Count; i++)
                if (_agents[i] != null && _agents[i].Simulation != null && _agents[i].Simulation.Id == playerId) _agents[i].Soften(jump);
        }

        /// <summary>The command of a player of this computer now (consumes its presses).</summary>
        public PlayerCommand ReadCommandOf(int playerId)
        {
            for (int i = 0; i < _agents.Count; i++)
                if (_agents[i] != null && _agents[i].Simulation != null && _agents[i].Simulation.Id == playerId) return _agents[i].ReadCommand();
            return default;
        }

        public static GameplayWorldHost Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<GameplayWorldHost>();
                if (_instance == null) _instance = new GameObject(nameof(GameplayWorldHost)).AddComponent<GameplayWorldHost>();
                _instance.EnsureWorld();
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }
            _instance = this;
            EnsureWorld();
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void EnsureWorld()
        {
            if (World != null) return;
            World = new GameplayWorld(new PhysicsGroundProbe(groundMask, probeHeight, probeDepth), this, this);
            World.Reactions = Resources.Load<ReactionTable>("ReactionTable"); // elemental reactions as data (null = none)
        }

        internal PlayerSimulation Register(PlayerAgent agent, PlayerTuning tuning, Vector3 position)
        {
            _agents.Add(agent);
            return World.AddPlayer(tuning, position);
        }

        /// <summary>The live host, or null. Never creates one (safe in OnDestroy).</summary>
        public static GameplayWorldHost Current => _instance;

        internal void Unregister(PlayerAgent agent)
        {
            _agents.Remove(agent);
            if (World != null && agent.Simulation != null) World.RemovePlayer(agent.Simulation.Id);
        }

        /// <summary>True while a full screen (the announcement of the law) holds the match: nothing is simulated, the inputs pressed meanwhile are dropped.</summary>
        public bool Hold { get; set; }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (Stepper != null) { Stepper(dt); return; }
            if (Hold)
            {
                for (int i = 0; i < _agents.Count; i++) if (_agents[i] != null && _agents[i].Simulation != null) _agents[i].ReadCommand();
                return;
            }
            bool acceptsInput = Round == null || Round.AcceptsInput;
            for (int i = 0; i < _agents.Count; i++)
            {
                var agent = _agents[i];
                if (agent == null || agent.Simulation == null) continue;
                // Always read (consumes the latched presses); send nothing while the round refuses input.
                var command = agent.ReadCommand();
                World.SetCommand(agent.Simulation.Id, acceptsInput ? command : default);
            }
            World.Step(dt);
            Round?.Step(dt);

            if (!_warnedUnhandledSpawns && !UnhandledSpawnsConsumed && World.UnhandledSpawns.Count > 0)
            {
                _warnedUnhandledSpawns = true;
                Debug.LogWarning($"[GameplayWorldHost] {World.UnhandledSpawns.Count} effect spawn(s) of kind {World.UnhandledSpawns[0].Kind} "
                    + "are not simulated yet (J1 step 4) and nobody reads GameplayWorld.UnhandledSpawns: they do nothing. "
                    + "Set UnhandledSpawnsConsumed once a system handles them.", this);
            }
        }

        public void OnGameplayEvent(in GameplayEvent e) { if (EventRelay != null) EventRelay.OnGameplayEvent(e); else Tell(e); }

        public void OnAugmentationAcquired(in AugmentationAcquiredEvent e) { if (AugmentationRelay != null) AugmentationRelay.OnAugmentationAcquired(e); else Tell(e); }

        public void OnAugmentationTriggered(in AugmentationTriggeredEvent e) { if (AugmentationRelay != null) AugmentationRelay.OnAugmentationTriggered(e); else Tell(e); }

        public void Tell(GameplayEvent e) => GameplayEventRaised?.Invoke(e);
        public void Tell(AugmentationAcquiredEvent e) => AugmentationAcquired?.Invoke(e);
        public void Tell(AugmentationTriggeredEvent e) => AugmentationTriggered?.Invoke(e);
    }
}
