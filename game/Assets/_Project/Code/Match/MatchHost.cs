using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.Match
{
    /// <summary>
    /// Match assembly glue (sees Core, Gameplay and Level; neither of those sees the other two):
    /// map JSON -> GridTerrain plugged into GameplayWorld.Terrain, RoundController driven by GameplayWorldHost
    /// (commands, World.Step, Round.Step), arena blocks hidden when the terrain Version moves (collapsed rings,
    /// destroyed blocks), debug text (phase, time, score). Simulation coordinates = grid coordinates: the arena
    /// must be built with its grid corner at the world origin.
    /// </summary>
    [DefaultExecutionOrder(100)] // Start after the PlayerAgents registered (default order 0).
    public sealed class MatchHost : MonoBehaviour, IRoundEventSink
    {
        [SerializeField] TextAsset mapJson;
        [Tooltip("Empty = RoundTuning defaults (GDD §5).")]
        [SerializeField] RoundTuning roundTuning;
        [Tooltip("Root built by ArenaBuilder with origin (0,0,0). Empty = built at runtime.")]
        [SerializeField] Transform arenaRoot;
        [Tooltip("Players of the match, in order. Player i spawns on spawnSlots[i] (map slot).")]
        [SerializeField] PlayerAgent[] players = Array.Empty<PlayerAgent>();
        [SerializeField] int[] spawnSlots = Array.Empty<int>();
        [SerializeField] bool showDebugText = true;

        ArenaMap _map;
        GridTerrain _terrain;
        RoundController _round;
        ArenaBlock[] _blocks;
        int _drawnVersion = int.MinValue;
        bool _started;
        string _lastEvent = "";
        GUIStyle _style;

        public RoundController Round => _round;
        public ITerrain Terrain => _terrain;
        /// <summary>Round events for presentation (UI, VFX, SFX, camera).</summary>
        public event Action<RoundEvent> RoundEventRaised;

        void Awake()
        {
            if (mapJson == null)
            {
                Debug.LogError("[MatchHost] no map JSON assigned.", this);
                enabled = false;
                return;
            }
            _map = ArenaMap.Parse(mapJson.text);
            _terrain = ArenaTerrain.Build(_map);
            if (arenaRoot == null) arenaRoot = ArenaBuilder.Build(_map, Vector3.zero).Root;
            _blocks = ArenaBuilder.CollectBlocks(arenaRoot);
            if (roundTuning == null) roundTuning = ScriptableObject.CreateInstance<RoundTuning>();

            var host = GameplayWorldHost.Instance;
            host.World.Terrain = _terrain;
            _round = new RoundController(host.World, roundTuning, this);
        }

        void Start() => TryStartMatch();

        void OnDestroy()
        {
            var host = FindAnyObjectByType<GameplayWorldHost>();
            if (host != null && host.Round == _round) host.Round = null;
        }

        void TryStartMatch()
        {
            if (_started || _round == null) return;
            var ids = new List<int>();
            var spawns = new List<Vector3>();
            var yaws = new List<float>();
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null) continue;
                if (agent.Simulation == null) return; // not registered yet: retry next frame
                int slot = i < spawnSlots.Length ? spawnSlots[i] : i;
                var spawn = FindSpawn(slot);
                ids.Add(agent.Simulation.Id);
                spawns.Add(_map.SpawnPosition(spawn));
                yaws.Add(spawn.YawDegrees);
            }
            if (ids.Count == 0) return;
            var rings = _map.CollapseRings != null && _map.CollapseRings.Count > 0 ? _map.CollapseRings : null;
            _round.StartMatch(spawns, ids, rings, yaws);
            GameplayWorldHost.Instance.Round = _round;
            _started = true;
        }

        ArenaSpawn FindSpawn(int slot)
        {
            var all = _map.Spawns;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Slot == slot) return all[i];
            Debug.LogWarning($"[MatchHost] map {_map.Id} has no spawn slot {slot}, using the first one.", this);
            return all[0];
        }

        void Update()
        {
            if (!_started) TryStartMatch();
            if (_terrain != null && _terrain.Version != _drawnVersion)
            {
                _drawnVersion = _terrain.Version;
                ArenaBuilder.Sync(_blocks, _terrain);
            }
        }

        public void OnRoundEvent(in RoundEvent e)
        {
            switch (e.Kind)
            {
                case RoundEventKind.RoundWon: _lastEvent = $"Round {e.Round} : joueur {e.PlayerId}"; break;
                case RoundEventKind.RoundDrawn: _lastEvent = $"Round {e.Round} : égalité"; break;
                case RoundEventKind.MatchWon: _lastEvent = $"Partie : joueur {e.PlayerId}"; break;
                case RoundEventKind.RingAnnounced: _lastEvent = $"Anneau {e.Ring} dans {e.Delay:0.0} s"; break;
                case RoundEventKind.RingCollapsed: _lastEvent = $"Anneau {e.Ring} effondré"; break;
                case RoundEventKind.SuddenDeathStarted: _lastEvent = "Mort subite"; break;
            }
            RoundEventRaised?.Invoke(e);
        }

        void OnGUI()
        {
            if (!showDebugText || _round == null) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            string scores = "";
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                scores += $"  J{agent.Simulation.Id} : {_round.GetScore(agent.Simulation.Id)}";
            }
            string text = $"{_round.Phase}  round {_round.RoundNumber}  {_round.PhaseTime:0.0} s (combat {_round.RoundTime:0.0} s)\n"
                + $"Score (premier à {_round.RoundsToWin}) :{scores}\n{_lastEvent}";
            GUI.Label(new Rect(12f, 8f, 900f, 100f), text, _style);
        }
    }
}
