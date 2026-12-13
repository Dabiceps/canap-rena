using System;
using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Owns the scene's GameplayWorld and steps it in FixedUpdate with the commands of the registered PlayerAgents.
    /// Created on demand by the first PlayerAgent. Presentation listens to GameplayEventRaised.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameplayWorldHost : MonoBehaviour, IGameplayEventSink
    {
        [Tooltip("Layers that count as ground.")]
        [SerializeField] LayerMask groundMask = ~0;
        [Tooltip("Ray start above the player's feet, and depth below them.")]
        [SerializeField] float probeHeight = 0.5f;
        [SerializeField] float probeDepth = 1.5f;

        static GameplayWorldHost _instance;
        readonly List<PlayerAgent> _agents = new List<PlayerAgent>();

        public GameplayWorld World { get; private set; }
        public event Action<GameplayEvent> GameplayEventRaised;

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
            if (World == null) World = new GameplayWorld(new PhysicsGroundProbe(groundMask, probeHeight, probeDepth), this);
        }

        internal PlayerSimulation Register(PlayerAgent agent, PlayerTuning tuning, Vector3 position)
        {
            _agents.Add(agent);
            return World.AddPlayer(tuning, position);
        }

        void FixedUpdate()
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                var agent = _agents[i];
                if (agent != null && agent.Simulation != null) World.SetCommand(agent.Simulation.Id, agent.ReadCommand());
            }
            World.Step(Time.fixedDeltaTime);
        }

        public void OnGameplayEvent(in GameplayEvent e) => GameplayEventRaised?.Invoke(e);
    }
}
