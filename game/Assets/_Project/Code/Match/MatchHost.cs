using System;
using System.Collections.Generic;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.Match.Demo;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.Match
{
    /// <summary>
    /// Match assembly glue (sees Core, Gameplay and Level; neither of those sees the other two):
    /// map JSON -> GridTerrain plugged into GameplayWorld.Terrain, RoundController driven by GameplayWorldHost
    /// (commands, World.Step, Round.Step), arena blocks hidden when the terrain Version moves (collapsed rings,
    /// destroyed blocks), debug text (phase, time, score, draft cards, loadouts). Simulation coordinates = grid
    /// coordinates: the arena must be built with its grid corner at the world origin.
    /// Draft (J1 pass 4): every augmentation of the registry is a candidate, seeded by matchSeed; the keyboard player
    /// picks with the 1/2/3 keys (auto after RoundTuning.draftTimeout), the others are auto (first card).
    /// -demo (LaunchOptions): every player is driven by a DemoCommandSource and the draft choice is seeded random.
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
        [Tooltip("Legacy OnGUI debug text (the uGUI HUD replaces it). Off by default.")]
        [SerializeField] bool showDebugText = false;
        const float RestartDelay = 1f; // seconds of MatchEnd before Enter/A replays (no accidental skip)
        [Tooltip("Seed of the match: draft cards (and demo script). Same seed, same draws.")]
        [SerializeField] int matchSeed = 20261214;
        [Tooltip("Index in players of the keyboard player who picks draft cards with 1/2/3. -1 = everybody auto.")]
        [SerializeField] int keyboardPlayerIndex = 0;

        ArenaMap _map;
        GridTerrain _terrain;
        RoundController _round;
        ArenaBlock[] _blocks;
        int _drawnVersion = int.MinValue;
        bool _started;
        bool _demo;
        int _keyboardPlayerId = -1;
        string _lastEvent = "";
        GUIStyle _style;
        readonly StringBuilder _text = new StringBuilder(512);

        public RoundController Round => _round;
        public ITerrain Terrain => _terrain;
        /// <summary>True when the players are driven by the -demo script.</summary>
        public bool IsDemo => _demo;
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
            if (!float.IsNaN(LaunchOptions.SuddenDeathStart))
            {
                roundTuning = Instantiate(roundTuning); // in-memory copy: the asset on disk is never touched
                roundTuning.suddenDeathStart = LaunchOptions.SuddenDeathStart;
                Debug.Log($"[MatchHost] suddenDeathStart={LaunchOptions.SuddenDeathStart.ToString(System.Globalization.CultureInfo.InvariantCulture)}", this);
            }

            var host = GameplayWorldHost.Instance;
            host.World.Terrain = _terrain;
            _round = new RoundController(host.World, roundTuning, this);

            _demo = LaunchOptions.Demo;
            if (_demo) InstallDemo();
            ConfigureDraft();
        }

        void ConfigureDraft()
        {
            // Registry sorted by id (editor and player alike): the draw only depends on the seed.
            var registry = AugmentationRegistry.Discover();
            for (int i = 0; i < registry.Errors.Count; i++) Debug.LogWarning("[MatchHost] registry: " + registry.Errors[i], this);
            var rules = AssetDiscovery.FindAll<SynergyRule>();
            rules.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            IDraftChooser chooser = _demo ? new DemoDraftChooser(matchSeed) : null;
            _round.ConfigureDraft(registry.All, matchSeed, chooser, rules);
            Debug.Log($"[MatchHost] draft: {registry.All.Count} augmentations, seed {matchSeed}{(_demo ? ", demo" : "")}.", this);
        }

        // Runs in Awake, before the PlayerAgents' Start: they then pick the DemoCommandSource (their serialized
        // source is destroyed, so it reads as null and PlayerAgent falls back to GetComponent).
        void InstallDemo()
        {
            var center = new Vector3(_map.Width * 0.5f, 0f, _map.Depth * 0.5f);
            float safeRadius = Mathf.Max(2f, Mathf.Min(_map.Width, _map.Depth) * 0.5f - 1f); // ILOT: spawns sit 7.1 m from the centre, open edge from 7.6 m
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null) continue;
                var sources = agent.GetComponents<PlayerCommandSource>();
                for (int s = 0; s < sources.Length; s++) DestroyImmediate(sources[s]);
                var demo = agent.gameObject.AddComponent<DemoCommandSource>();
                demo.Configure(matchSeed + 7919 * (i + 1), center, safeRadius);
            }
            Debug.Log($"[MatchHost] -demo: {players.Length} players scripted.", this);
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
            if (!_demo && keyboardPlayerIndex >= 0 && keyboardPlayerIndex < players.Length && players[keyboardPlayerIndex] != null)
            {
                _keyboardPlayerId = players[keyboardPlayerIndex].Simulation.Id;
                _round.SetDraftManual(_keyboardPlayerId, true);
            }
            var rings = _map.CollapseRings != null && _map.CollapseRings.Count > 0 ? _map.CollapseRings : null;
            _round.StartMatch(spawns, ids, rings, yaws);
            GameplayWorldHost.Instance.Round = _round;
            _started = true;
            BuildHud();
        }

        void BuildHud()
        {
            var sims = new List<PlayerSimulation>(players.Length);
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && players[i].Simulation != null) sims.Add(players[i].Simulation);
            MatchHud.Create(transform, _round, sims.ToArray(), _keyboardPlayerId);
        }

        // End of match: Enter or the gamepad south button reloads the active scene (launch options stay, so -demo replays in demo).
        // Never with -quitAfter: a capture run must be able to finish.
        void ReadRestart()
        {
            if (_round == null || _round.Phase != RoundPhase.MatchEnd || _round.PhaseTime < RestartDelay) return;
            if (LaunchOptions.QuitAfter > 0f) return;
            bool pressed = false;
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) pressed = true;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count && !pressed; i++)
                if (pads[i].buttonSouth.wasPressedThisFrame) pressed = true;
            if (pressed) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
            ReadDraftKeys();
            ReadRestart();
        }

        // Debug draft choice of the keyboard player (no UI yet): 1/2/3 = card 0/1/2.
        void ReadDraftKeys()
        {
            if (_keyboardPlayerId < 0 || _round == null || _round.Phase != RoundPhase.Draft) return;
            var k = Keyboard.current;
            if (k == null) return;
            int index = -1;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) index = 0;
            else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) index = 1;
            else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) index = 2;
            if (index >= 0) _round.ChooseDraftCard(_keyboardPlayerId, index);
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
                case RoundEventKind.DraftOpened: _lastEvent = "Tirage ouvert"; break;
                case RoundEventKind.DraftCardChosen: _lastEvent = $"Tirage : joueur {e.PlayerId} prend {e.AugmentationId}"; break;
            }
            if (e.Kind == RoundEventKind.DraftCardChosen) Debug.Log("[MatchHost] " + _lastEvent);
            RoundEventRaised?.Invoke(e);
        }

        void OnGUI()
        {
            if (!showDebugText || _round == null) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            var t = _text;
            t.Clear();
            t.Append(_round.Phase).Append("  round ").Append(_round.RoundNumber).Append("  ")
                .Append(_round.PhaseTime.ToString("0.0")).Append(" s (combat ").Append(_round.RoundTime.ToString("0.0")).Append(" s)");
            if (_demo) t.Append("  [DEMO]");
            t.Append("\nScore (premier à ").Append(_round.RoundsToWin).Append(") :");
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                t.Append("  J").Append(agent.Simulation.Id).Append(" : ").Append(_round.GetScore(agent.Simulation.Id));
            }
            t.Append('\n').Append(_lastEvent);

            bool drafting = _round.Phase == RoundPhase.Draft;
            if (drafting) t.Append("\nTirage (").Append(_round.DraftTimeLeft.ToString("0")).Append(" s)");
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                if (drafting) AppendDraft(t, id);
                AppendLoadout(t, agent.Simulation);
            }
            GUI.Label(new Rect(12f, 8f, 1200f, 600f), t.ToString(), _style);
        }

        void AppendDraft(StringBuilder t, int playerId)
        {
            var draft = _round.GetDraft(playerId);
            if (draft == null || draft.Cards.Count == 0) return;
            t.Append("\n J").Append(playerId).Append(playerId == _keyboardPlayerId ? " (touches 1/2/3)" : "").Append(" :");
            for (int c = 0; c < draft.Cards.Count; c++)
            {
                var card = draft.Cards[c];
                t.Append(c == draft.ChosenIndex ? "  >[" : "  [").Append(c + 1).Append("] ").Append(card.id);
                if (card.rarity != null) t.Append(" (").Append(card.rarity.id).Append(')');
            }
            if (draft.HasChosen) t.Append("  -> ").Append(draft.Chosen.id);
        }

        static void AppendLoadout(StringBuilder t, PlayerSimulation player)
        {
            var instances = player.Loadout.Instances;
            t.Append("\n J").Append(player.Id).Append(" possède :");
            if (instances.Count == 0) t.Append(" rien");
            for (int i = 0; i < instances.Count; i++)
                t.Append(' ').Append(instances[i].Definition.id).Append(" n").Append(instances[i].Level);
        }
    }
}
