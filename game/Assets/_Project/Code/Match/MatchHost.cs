using System;
using System.Collections.Generic;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.MapArt;
using CanapRena.Match.Demo;
using CanapRena.Match.Lobby;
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
    /// Crown (J2): vote with the gamepad (left/right + south) or the keys 1-4, reroll with north / R during the draft; non-human voters
    /// vote seeded. -demo (LaunchOptions): every player is driven by a DemoCommandSource, the draft choice, the votes and some rerolls are seeded.
    /// </summary>
    [DefaultExecutionOrder(100)] // Start after the PlayerAgents registered (default order 0).
    public sealed partial class MatchHost : MonoBehaviour, IRoundEventSink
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
        [Tooltip("Test tool: augmentation ids (AUG_..., FUS_...) every player receives at level 1 when the match starts, e.g. AUG_PRISM_NOVA. Empty = normal game. The -give command line argument adds to this list.")]
        [SerializeField] string[] debugGive = Array.Empty<string>();

        // Lobby (not in -demo, not in automated runs with -quitAfter): 4 player slots (scene player + clones, inactive until
        // they join), one device per slot. Stage Lobby -> Launching (slots activated one per frame, so the simulation ids
        // follow the slot order, hence the colours) -> Running (the match; `players` then holds the joined agents).
        enum Stage { Lobby, Launching, Running }

        Stage _stage = Stage.Running;
        bool _lobbyMode;
        PlayerAgent[] _slots;
        LobbyRoster _roster;
        LobbyScreen _lobbyScreen;
        readonly string[] _slotLabels = new string[LobbyRoster.MaxPlayers];
        int _launchIndex;
        int[] _focus = new int[LobbyRoster.MaxPlayers];
        bool[] _stickLatched = new bool[LobbyRoster.MaxPlayers];
        Gamepad[] _pads = new Gamepad[LobbyRoster.MaxPlayers]; // by index in players; null = keyboard
        MatchHud _hud;
        PauseMenu _pause;
        MatchEndMenu _endMenu;
        float _endShownFor;
        RoundPhase _lastPhase = RoundPhase.Active;

        MatchDriver _driver; // null = the local game
        ArenaMap _map;
        GridTerrain _terrain;
        RoundController _round;
        ArenaBlock[] _blocks;
        TemporaryBlockPool _temporaryBlocks;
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
            bool chosen = LoadChosenMap();
            if (mapJson == null)
            {
                Debug.LogError("[MatchHost] no map JSON assigned.", this);
                enabled = false;
                return;
            }
            _map = ArenaMap.Parse(mapJson.text);
            _terrain = ArenaTerrain.Build(_map);
            if (StreetView.Draws(_map.View))
            {
                if (arenaRoot == null) arenaRoot = new GameObject("Arena_" + _map.Id).transform;
                StreetView.Create(_map, _terrain, arenaRoot); // draws the map and its own sudden death, no unit blocks
            }
            else if (arenaRoot == null) arenaRoot = ArenaBuilder.Build(_map, Vector3.zero).Root;
            _blocks = ArenaBuilder.CollectBlocks(arenaRoot);
            _temporaryBlocks = TemporaryBlockPool.Create(arenaRoot);
            if (_map.CameraFov > 0f || chosen) GroupCamera.Create(arenaRoot, _map); // frames the living players; maps without it keep the scene camera
            if (roundTuning == null) roundTuning = ScriptableObject.CreateInstance<RoundTuning>();
            if (!float.IsNaN(LaunchOptions.SuddenDeathStart))
            {
                roundTuning = Instantiate(roundTuning); // in-memory copy: the asset on disk is never touched
                roundTuning.suddenDeathStart = LaunchOptions.SuddenDeathStart;
                Debug.Log($"[MatchHost] suddenDeathStart={LaunchOptions.SuddenDeathStart.ToString(System.Globalization.CultureInfo.InvariantCulture)}", this);
            }

            if (!float.IsNaN(_map.CollapseInterval) || !float.IsNaN(_map.CollapseAnnounce))
            {
                roundTuning = Instantiate(roundTuning); // the map sets the pace of its own sudden death
                if (!float.IsNaN(_map.CollapseInterval)) roundTuning.ringInterval = _map.CollapseInterval;
                if (!float.IsNaN(_map.CollapseAnnounce)) roundTuning.ringAnnounceLead = _map.CollapseAnnounce;
            }

            _driver = MatchDriver.Current;
            var host = GameplayWorldHost.Instance;
            if (_driver != null)
            {
                matchSeed = _driver.Seed;
                host.Stepper = _driver.Step; // no step at all before everybody is there
                OnlineMatchLine.Create(transform, () => _round != null && _round.Phase == RoundPhase.MatchEnd);
            }
            host.World.Terrain = _terrain;
            _round = new RoundController(host.World, roundTuning, this);
            host.World.Arena?.Stop();
            ConfigureArenaEvents(host.World);

            _demo = LaunchOptions.Demo;
            if (_demo) InstallDemo();
            else if (LaunchOptions.QuitAfter <= 0f || _driver != null) SetupLobby();
            if (_lobbyMode && _driver == null) matchSeed = (int)(System.DateTime.UtcNow.Ticks & 0x7FFFFFFF); // a real game: never the same draws twice
            ConfigureDraft();
        }

        /// <summary>
        /// Swaps the scene's map for the one picked in the menus (Resources/Maps). Empty or unknown id: the scene keeps its own.
        /// True when the map changed: whatever the scene had built or aimed for its own map is then left out.
        /// </summary>
        bool LoadChosenMap()
        {
            if (string.IsNullOrEmpty(MatchSettings.MapId)) return false;
            var picked = Resources.Load<TextAsset>("Maps/" + MatchSettings.MapId);
            if (picked == null) Debug.LogWarning($"[MatchHost] unknown map '{MatchSettings.MapId}', the scene keeps its own.", this);
            if (picked == null || picked == mapJson) return false;
            mapJson = picked;
            if (arenaRoot != null) arenaRoot.gameObject.SetActive(false);
            arenaRoot = null;
            return true;
        }

        // ---- Lobby --------------------------------------------------------------------------------------------------

        void SetupLobby()
        {
            PlayerAgent template = null;
            for (int i = 0; i < players.Length && template == null; i++)
                if (players[i] != null && players[i].GetComponent<IDeviceBoundSource>() != null) template = players[i];
            if (template == null)
            {
                Debug.LogWarning("[MatchHost] lobby off: no scene player with a device-bound source, scene players are used as they are.", this);
                return;
            }
            _slots = new PlayerAgent[LobbyRoster.MaxPlayers];
            for (int i = 0; i < _slots.Length; i++)
            {
                var a = i < players.Length ? players[i] : null;
                if (a == null || a.GetComponent<IDeviceBoundSource>() == null)
                {
                    // Clone of the scene player: fresh instance, not started yet (its Start registers it when it is activated).
                    var go = Instantiate(template.gameObject, template.transform.parent);
                    go.name = "Player " + (i + 1);
                    a = go.GetComponent<PlayerAgent>();
                }
                _slots[i] = a;
            }
            // Scene players that are not a slot (more than 4) never play in the lobby flow.
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && Array.IndexOf(_slots, players[i]) < 0) players[i].gameObject.SetActive(false);
            // Awake runs before any Start: deactivating now keeps every slot unregistered until it joins and the match launches.
            for (int i = 0; i < _slots.Length; i++) _slots[i].gameObject.SetActive(false);

            _roster = new LobbyRoster();
            _lobbyMode = true;
            _stage = Stage.Lobby;
            _lobbyScreen = LobbyScreen.Create(transform, true);
            RefreshLobbyScreen();
            if (_driver != null) { _driver.FillRoster(_roster, _slotLabels); BeginLaunch(); return; }
            if (MenuSession.CopyTo(_roster, _slotLabels)) { BeginLaunch(); return; } // players already joined in the Boot menus
            _lobbyScreen.Show(true);
            Debug.Log("[MatchHost] lobby: press Enter (keyboard) or A/south (gamepad) to join, 2 to 4 players.", this);
        }

        void RefreshLobbyScreen()
        {
            PlayerPalette.Apply(_roster.ColorsOfSlots());
            for (int s = 0; s < LobbyRoster.MaxPlayers; s++)
                _lobbyScreen.SetSlot(s, _roster.IsSlotJoined(s), _roster.IsSlotJoined(s) ? _slotLabels[s] : "");
            _lobbyScreen.SetReady(CanStartMatch);
        }

        static bool EnterPressed(Keyboard k) => k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;

        string LabelOf(Gamepad pad)
        {
            var all = Gamepad.all;
            for (int i = 0; i < all.Count; i++)
                if (all[i] == pad) return UiStrings.PadLabel + " " + (i + 1);
            return UiStrings.PadLabel;
        }

        void UpdateLobby()
        {
            var k = Keyboard.current;
            var pads = Gamepad.all;

            // Start first: only a player who joined before this frame can start, so the press that joins never also starts.
            if (CanStartMatch)
            {
                bool start = k != null && EnterPressed(k) && _roster.IsJoined(LobbyRoster.KeyboardDevice);
                for (int i = 0; i < pads.Count && !start; i++)
                    if (pads[i].startButton.wasPressedThisFrame && _roster.IsJoined(pads[i].deviceId)) start = true;
                if (start)
                {
                    BeginLaunch();
                    return;
                }
            }

            bool changed = false;
            if (k != null)
            {
                if (EnterPressed(k) && _roster.TryJoin(LobbyRoster.KeyboardDevice, out int s))
                {
                    _slotLabels[s] = UiStrings.KeyboardLabel;
                    changed = true;
                    UiCue.Raise(Cue.Join);
                }
                if (k.escapeKey.wasPressedThisFrame) changed |= LeaveLobby(LobbyRoster.KeyboardDevice);
            }
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad.buttonSouth.wasPressedThisFrame && _roster.TryJoin(pad.deviceId, out int s))
                {
                    _slotLabels[s] = LabelOf(pad);
                    changed = true;
                    UiCue.Raise(Cue.Join);
                }
                if (pad.buttonEast.wasPressedThisFrame) changed |= LeaveLobby(pad.deviceId);
            }
            if (changed) RefreshLobbyScreen();
        }

        // Leaving shifts the players after it up one slot: shift their labels too.
        bool LeaveLobby(int deviceId)
        {
            int slot = _roster.SlotOf(deviceId);
            if (slot < 0) return false;
            int count = _roster.Count;
            for (int i = slot; i < count - 1; i++) _slotLabels[i] = _slotLabels[i + 1];
            _slotLabels[count - 1] = null;
            _roster.Leave(deviceId);
            UiCue.Raise(Cue.Back);
            return true;
        }

        void BeginLaunch()
        {
            if (!MenuSession.FromMenu) UiCue.Raise(Cue.Launch); // from the menus, it has already rung
            int n = _roster.Count;
            var joined = new PlayerAgent[n];
            for (int i = 0; i < n; i++)
            {
                joined[i] = _slots[i];
                int device = _roster.DeviceAt(i);
                if (device <= MatchDriver.RemoteDevice) RemoveSources(_slots[i]);
                else _slots[i].GetComponent<IDeviceBoundSource>().BindDevice(device);
                _pads[i] = device >= 0 ? InputSystem.GetDeviceById(device) as Gamepad : null;
            }
            PlayerPalette.Apply(_roster.ColorsOfSlots()); // the bots take colours nobody holds
            players = AddBots(joined);
            _lobbyScreen.Show(false);
            _lobbyScreen.Decor.Stage.Release(); // the menu heroes are destroyed and their texture freed when the match starts
            _launchIndex = 0;
            _stage = Stage.Launching;
        }

        // A player of another computer reads no device here.
        static void RemoveSources(PlayerAgent agent)
        {
            var sources = agent.GetComponents<PlayerCommandSource>();
            for (int s = 0; s < sources.Length; s++) DestroyImmediate(sources[s]);
        }

        // One slot per frame, waiting for the previous one to register: simulation id i = slot i.
        void UpdateLaunch()
        {
            if (_launchIndex > 0 && players[_launchIndex - 1].Simulation == null) return;
            if (_launchIndex < players.Length)
            {
                players[_launchIndex].gameObject.SetActive(true);
                _launchIndex++;
                return;
            }
            _stage = Stage.Running;
            TryStartMatch();
        }

        void ConfigureDraft()
        {
            // Registry sorted by id (editor and player alike): the draw only depends on the seed.
            var registry = AugmentationRegistry.Discover();
            for (int i = 0; i < registry.Errors.Count; i++) Debug.LogWarning("[MatchHost] registry: " + registry.Errors[i], this);
            MatchHud.Prepare(registry.All, KitCatalog.DraftSpells()); // its pictures are drawn on the other cores meanwhile
            var rules = AssetDiscovery.FindAll<SynergyRule>();
            rules.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            IDraftChooser chooser = _demo ? new DemoDraftChooser(matchSeed)
                : RequestedBots > 0 ? new SeededRandomDraftChooser(matchSeed) : (IDraftChooser)null;
            _round.ConfigureDraft(registry.All, matchSeed, chooser, rules);
            if (useKit && MatchSettings.KitEnabled)
            {
                _round.ConfigureKit(KitCatalog.Weapons(), KitCatalog.DraftSpells());
                if (!MatchRules.RogueliteLayer) _round.ConfigurePicks(2); // BUILDS: two cards after each round, the first for a spell already owned
                if (MatchRules.RogueliteLayer) // cut for now (BUILDS.md): no law, no morph, every family and every card in the draw
                {
                    _round.ConfigureMorphs(MorphCatalog.Coded());
                    _round.ConfigureRules(MatchRules.Draw(matchSeed, LawCatalog.Coded())); // the law, 4 families and half of the cards
                }
            }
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
            _driver?.SceneClosed();
        }

        /// <summary>
        /// Start slot of each of <paramref name="count"/> players. Player i takes spawnSlots[i] when it is set and still free;
        /// otherwise (no slot defined, or already taken) the first free slot. Never two players on the same slot.
        /// </summary>
        public static int[] AssignSpawnSlots(int count, int[] spawnSlots)
        {
            var result = new int[count];
            var used = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                int slot = spawnSlots != null && i < spawnSlots.Length ? spawnSlots[i] : -1;
                if (slot < 0 || used.Contains(slot))
                {
                    slot = 0;
                    while (used.Contains(slot)) slot++;
                }
                used.Add(slot);
                result[i] = slot;
            }
            return result;
        }

        void TryStartMatch()
        {
            if (_started || _round == null) return;
            if (_lobbyMode && _stage != Stage.Running) return; // still in the lobby / activating the slots
            var ids = new List<int>();
            var spawns = new List<Vector3>();
            var yaws = new List<float>();
            int[] slots = AssignSpawnSlots(players.Length, spawnSlots);
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null) continue;
                if (agent.Simulation == null) return; // not registered yet: retry next frame
                int slot = slots[i];
                var spawn = FindSpawn(slot);
                ids.Add(agent.Simulation.Id);
                spawns.Add(_map.SpawnPosition(spawn));
                yaws.Add(spawn.YawDegrees);
            }
            if (ids.Count == 0) return;
            if (_lobbyMode)
            {
                // Every human picks: the keyboard player with 1/2/3, each gamepad player with left/right + south.
                for (int i = 0; i < players.Length; i++)
                {
                    if (IsBot(i)) continue; // bots pick at once
                    int id = players[i].Simulation.Id;
                    _round.SetDraftManual(id, true);
                    if (_roster.DeviceAt(i) == LobbyRoster.KeyboardDevice) _keyboardPlayerId = id;
                }
            }
            else if (!_demo && keyboardPlayerIndex >= 0 && keyboardPlayerIndex < players.Length && players[keyboardPlayerIndex] != null)
            {
                _keyboardPlayerId = players[keyboardPlayerIndex].Simulation.Id;
                _round.SetDraftManual(_keyboardPlayerId, true);
            }
            var rings = _map.CollapseRings != null && _map.CollapseRings.Count > 0 ? _map.CollapseRings : null;
            _round.StartMatch(spawns, ids, rings, yaws);
            if (_driver == null) GiveDebugAugmentations();
            GameplayWorldHost.Instance.Round = _round;
            _started = true;
            BuildHud();
            _driver?.Begin(this, GameplayWorldHost.Instance, _round, roundTuning, _roster.Count);
        }

        // Test tool (debugGive field, -give argument): unknown id = warning, never an exception.
        void GiveDebugAugmentations()
        {
            var wanted = new List<string>(debugGive ?? Array.Empty<string>());
            wanted.AddRange(LaunchOptions.Give);
            if (wanted.Count == 0) return;
            var registry = AugmentationRegistry.Discover();
            foreach (string raw in wanted)
            {
                string id = raw == null ? string.Empty : raw.Trim();
                if (!registry.TryGet(id, out var definition))
                {
                    Debug.LogWarning($"[MatchHost] give: unknown augmentation '{id}', ignored.", this);
                    continue;
                }
                for (int i = 0; i < players.Length; i++)
                    if (players[i] != null && players[i].Simulation != null) players[i].Simulation.Loadout.Acquire(definition);
                Debug.Log($"[MatchHost] give: {id} to {players.Length} player(s).", this);
            }
        }

        void BuildHud()
        {
            var sims = new List<PlayerSimulation>(players.Length);
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && players[i].Simulation != null) sims.Add(players[i].Simulation);
            _hud = MatchHud.Create(transform, _round, sims.ToArray(), _keyboardPlayerId);
            _hud.SetCrown(-1);
            _hud.ShowReplayHint(!MenuSession.FromMenu && _driver == null);
            if (_round.Rules != MatchRules.Open) _hud.ShowLaw(_round.Rules);
            _pause = PauseMenu.Create(transform);
            if (_driver != null) _pause.Asked = _driver.AskPause;
            for (int i = 0; i < sims.Count; i++) _hud.SetRerolls(sims[i].Id, _round.RerollsLeft(sims[i].Id));
            // the keys of each quarter follow the device of its player
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] == null || players[i].Simulation == null) continue;
                _hud.SetPlayerFamily(players[i].Simulation.Id, i < _pads.Length && _pads[i] != null ? MenuInput.FamilyOf(_pads[i]) : InputFamily.Keyboard);
            }
        }

        // End of match: Enter or the gamepad south button reloads the active scene (launch options stay, so -demo replays in demo).
        // Never with -quitAfter: a capture run must be able to finish.
        void ReadRestart()
        {
            if (_round == null || _round.Phase != RoundPhase.MatchEnd) return;
            // timed here: the round controller stops stepping (and PhaseTime stays 0) once the match is over
            _endShownFor += Time.unscaledDeltaTime;
            if (_endShownFor < RestartDelay) return;
            if (LaunchOptions.QuitAfter > 0f) return;
            if (MenuSession.FromMenu && _driver == null)
            {
                if (_endMenu == null) _endMenu = MatchEndMenu.Create(transform);
                return;
            }
            bool pressed = false;
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) pressed = true;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count && !pressed; i++)
                if (pads[i].buttonSouth.wasPressedThisFrame) pressed = true;
            if (!pressed) return;
            if (_driver != null) _driver.AskReturn();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
            if (!_started) SpriteStore.Advance();
            if (_stage == Stage.Lobby) { UpdateLobby(); return; }
            if (_stage == Stage.Launching) { UpdateLaunch(); return; }
            if (!_started) TryStartMatch();
            if (_pause != null && _pause.Tick(_round.Phase != RoundPhase.MatchEnd)) return;
            if (_terrain != null && _terrain.Version != _drawnVersion)
            {
                _drawnVersion = _terrain.Version;
                ArenaBuilder.Sync(_blocks, _terrain);
                _temporaryBlocks?.Sync(_terrain);
            }
#if UNITY_EDITOR
            UpdateSpellTry();
#endif
            bool announcing = _hud != null && _hud.LawPanelVisible;
            if (announcing && _hud.LawCanBePassed && LawPassPressed()) _hud.DismissLaw();
            GameplayWorldHost.Instance.Hold = _hud != null && _hud.LawPanelVisible;
            if (!announcing) ReadDraftInput(); // the press that passes the announcement never picks the card behind it
            ReadRestart();
        }

        // Every choice of a player goes through here: applied now in the local game, sent as an input online (true = it can be asked).
        bool Choose(int id, ChoiceKind kind, int index = 0)
        {
            var choice = new ChoiceCommand(kind, index);
            if (_driver == null) return _round.Apply(id, choice);
            if (!_round.CanApply(id, choice)) return false;
            _driver.Choose(id, choice);
            return true;
        }

        /// <summary>The card asked for on the keyboard: 1 to 4, above the letters or on the numeric pad. -1 = none.</summary>
        static int CardKey(Keyboard k)
        {
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 0;
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 1;
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 2;
            return k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame ? 3 : -1;
        }

        // Draft choice. Keyboard player: 1-4 = card 0-3. Gamepad players (lobby): left stick or d-pad left/right moves the
        // focus, south confirms. The HUD focus is set when the draft opens (card 0), on each move, and cleared on a choice
        // and when the draft closes. Nobody pressing: the existing automatic choice at the timeout.
        void ReadDraftInput()
        {
            if (_round == null || !_started) return;
            var phase = _round.Phase;
            bool drafting = phase == RoundPhase.Draft;
            if (drafting != (_lastPhase == RoundPhase.Draft)) SetAllFocus(drafting ? 0 : -1);
            if (_lastPhase == RoundPhase.Vote && phase != RoundPhase.Vote) _hud?.HideVote();
            MouseScreen(phase);
            _lastPhase = phase;
            if (phase == RoundPhase.Vote) { ReadVoteInput(); return; }
            if (!drafting) return;

            var k = Keyboard.current;
            if (_keyboardPlayerId >= 0 && k != null)
            {
                if (k.rKey.wasPressedThisFrame && Choose(_keyboardPlayerId, ChoiceKind.Reroll)) UiCue.Raise(Cue.Aim);
                int index = CardKey(k); // four cards after the golden chicken; a number without a card does nothing
                if (index >= 0 && Choose(_keyboardPlayerId, ChoiceKind.Offer, index)) { UiCue.Raise(Cue.Choose); _hud?.SetDraftFocus(_keyboardPlayerId, -1); }
                ReadCarrierKeys(k);
            }
            ReadDraftMouse();
            if (!_lobbyMode) return;
            for (int i = 0; i < players.Length; i++)
            {
                var pad = _pads[i];
                var agent = players[i];
                if (pad == null || !pad.added || agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                var draft = _round.GetDraft(id);
                if (draft == null) continue;
                if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot) { ReadCarrierPad(pad, id); continue; }
                bool kitOffers = draft.Step == DraftStep.Weapon || draft.Step == DraftStep.Spell;
                int cardCount = kitOffers ? draft.Offers.Count : draft.Cards.Count;
                if (draft.HasChosen || cardCount == 0) continue;
                int dir = DraftFocusNav.StickStep(pad.leftStick.ReadValue().x, ref _stickLatched[i]);
                if (pad.dpad.left.wasPressedThisFrame) dir = -1;
                else if (pad.dpad.right.wasPressedThisFrame) dir = 1;
                if (dir != 0)
                {
                    int next = DraftFocusNav.Move(_focus[i], dir, cardCount);
                    if (next != _focus[i])
                    {
                        _focus[i] = next;
                        _hud?.SetDraftFocus(id, next);
                        UiCue.Raise(Cue.Aim);
                    }
                }
                if (pad.buttonNorth.wasPressedThisFrame && Choose(id, ChoiceKind.Reroll)) UiCue.Raise(Cue.Aim);
                if (pad.buttonSouth.wasPressedThisFrame && Choose(id, ChoiceKind.Offer, Mathf.Max(0, _focus[i])))
                {
                    UiCue.Raise(Cue.Choose);
                    // the weapon leads to the spell at once: the aim restarts on the first offer; a card or a spell ends the choice
                    bool more = draft.Step == DraftStep.Weapon || draft.Step == DraftStep.Spell;
                    if (more) _focus[i] = 0;
                    _hud?.SetDraftFocus(id, more ? 0 : -1);
                }
            }
        }

        // "Sur quoi ?": the card (or the spell) goes on the action whose button is pressed; back returns to the offers.
        static readonly Carrier[] CarrierOrder = { Carrier.Strike, Carrier.Dash, Carrier.Parry, Carrier.Spell1, Carrier.Spell2, Carrier.Spell3 };

        void ReadCarrierKeys(Keyboard k)
        {
            var draft = _round.GetDraft(_keyboardPlayerId);
            if (draft == null || (draft.Step != DraftStep.Carrier && draft.Step != DraftStep.SpellSlot)) return;
            if (k.backspaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) { if (Choose(_keyboardPlayerId, ChoiceKind.Cancel)) UiCue.Raise(Cue.Back); return; }
            bool[] down = { k.jKey.wasPressedThisFrame, k.spaceKey.wasPressedThisFrame, k.fKey.wasPressedThisFrame, k.kKey.wasPressedThisFrame,
                k.qKey.wasPressedThisFrame, k.eKey.wasPressedThisFrame };
            for (int c = 0; c < down.Length; c++)
            {
                if (!down[c]) continue;
                if (Choose(_keyboardPlayerId, ChoiceKind.Carrier, (int)CarrierOrder[c])) { UiCue.Raise(Cue.Place); return; }
                _hud?.ShowRefusal(_keyboardPlayerId, CarrierOrder[c]);
                UiCue.Raise(Cue.Refused);
            }
        }

        void ReadCarrierPad(Gamepad pad, int id)
        {
            if (pad.buttonNorth.wasPressedThisFrame) { if (Choose(id, ChoiceKind.Cancel)) UiCue.Raise(Cue.Back); return; }
            bool[] down = { pad.buttonWest.wasPressedThisFrame, pad.buttonSouth.wasPressedThisFrame, pad.buttonEast.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame, pad.leftShoulder.wasPressedThisFrame,
                pad.rightShoulder.wasPressedThisFrame, pad.rightTrigger.wasPressedThisFrame };
            for (int c = 0; c < down.Length; c++)
            {
                if (!down[c]) continue;
                if (Choose(id, ChoiceKind.Carrier, (int)CarrierOrder[c])) { UiCue.Raise(Cue.Place); return; }
                // Circle is the parry; on a card that has no parry (or a spell) it is the way back (KIT §9)
                if (c == 2 && pad.buttonEast.wasPressedThisFrame && CircleIsBack(id)) { if (Choose(id, ChoiceKind.Cancel)) UiCue.Raise(Cue.Back); return; }
                _hud?.ShowRefusal(id, CarrierOrder[c]);
                UiCue.Raise(Cue.Refused);
            }
        }

        bool CircleIsBack(int playerId)
        {
            var draft = _round.GetDraft(playerId);
            if (draft == null) return false;
            if (draft.Step == DraftStep.SpellSlot) return true;
            var offer = draft.ChosenIndex >= 0 && draft.ChosenIndex < draft.Offers.Count ? draft.Offers[draft.ChosenIndex] : default;
            return offer.Card == null || (offer.Card.accepts & CarrierMask.Parry) == 0;
        }

        // Crown vote. Keyboard player: 1-4 = card 0-3 (votes at once). Gamepad players (lobby): left stick or d-pad left/right moves
        // the cursor (shown to everybody), south votes (again to change). The crown holder never votes.
        void ReadVoteInput()
        {
            int holder = _round.CrownHolder;
            int count = _round.VoteCards.Count;
            var k = Keyboard.current;
            if (_keyboardPlayerId >= 0 && _keyboardPlayerId != holder && k != null)
            {
                int index = CardKey(k);
                if (index >= 0) HumanVote(_keyboardPlayerId, index);
            }
            ReadVoteMouse(holder);
            if (!_lobbyMode) return;
            for (int i = 0; i < players.Length; i++)
            {
                var pad = _pads[i];
                var agent = players[i];
                if (pad == null || !pad.added || agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                if (id == holder) continue;
                int dir = DraftFocusNav.StickStep(pad.leftStick.ReadValue().x, ref _stickLatched[i]);
                if (pad.dpad.left.wasPressedThisFrame) dir = -1;
                else if (pad.dpad.right.wasPressedThisFrame) dir = 1;
                if (dir != 0)
                {
                    int next = DraftFocusNav.Move(_focus[i], dir, count);
                    if (next != _focus[i])
                    {
                        _focus[i] = next;
                        _hud?.SetVoteCursor(id, next);
                        UiCue.Raise(Cue.Aim);
                    }
                }
                if (pad.buttonSouth.wasPressedThisFrame) HumanVote(id, Mathf.Max(0, _focus[i]));
            }
        }

        // The cue only when the vote counts: a second press on the same card says nothing.
        void HumanVote(int id, int index)
        {
            if (Choose(id, ChoiceKind.Vote, index)) UiCue.Raise(Cue.Vote);
        }

        // Players the match does not read a device for (bots, -demo, scene players without keyboard): their votes are seeded.
        bool IsHuman(int playerId) => !_demo && !IsBotPlayer(playerId) && (_lobbyMode || playerId == _keyboardPlayerId);

        void OnVoteOpened()
        {
            var cards = _round.VoteCards;
            var ids = new string[cards.Count];
            var malus = new bool[cards.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = cards[i].AugmentationId;
                malus[i] = cards[i].IsMalus;
            }
            int holder = _round.CrownHolder;
            _hud?.SetVoteCards(holder, ids, malus);
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                if (i < _focus.Length) { _focus[i] = 0; _stickLatched[i] = false; }
                bool padPlayer = i < _pads.Length && _pads[i] != null && id != holder;
                _hud?.SetVoteCursor(id, padPlayer ? 0 : -1);
            }
            if (_driver != null) return; // online, the bots vote inside the simulation
            // Non-human voters vote at once (seeded: same seed, same votes); they never change their mind.
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                if (id == holder || IsHuman(id) || cards.Count == 0) continue;
                var rng = new DraftRandom(DraftRandom.Derive(matchSeed ^ 0x51ED270B, _round.RoundNumber, id));
                _round.CastVote(id, IsBot(i) ? BotVote(ref rng, cards) : rng.NextInt(cards.Count));
            }
        }

        // -demo: some players reroll their offer (seeded), so the capture shows the reroll too.
        void DemoRerolls()
        {
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                var rng = new DraftRandom(DraftRandom.Derive(matchSeed ^ 0x2F0B4A27, _round.RoundNumber, id));
                if (rng.NextInt(3) == 0) _round.TryReroll(id);
            }
        }

        void RefreshAllRerolls()
        {
            if (_hud == null) return;
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && players[i].Simulation != null) _hud.SetRerolls(players[i].Simulation.Id, _round.RerollsLeft(players[i].Simulation.Id));
        }

        // Names of the malus a player carries (the temporary instances of a malus rarity), for the HUD tags.
        void RefreshMalusTags()
        {
            if (_hud == null) return;
            for (int i = 0; i < players.Length; i++)
            {
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                var instances = agent.Simulation.Loadout.Instances;
                int n = 0;
                for (int c = 0; c < instances.Count; c++)
                    if (instances[c].Definition.rarity != null && instances[c].Definition.rarity.isMalus) n++;
                var tags = new string[n];
                n = 0;
                for (int c = 0; c < instances.Count; c++)
                    if (instances[c].Definition.rarity != null && instances[c].Definition.rarity.isMalus) tags[n++] = instances[c].Definition.id;
                _hud.SetMalusTags(agent.Simulation.Id, tags);
            }
        }

        // Podium: the winner first, then by rounds won (ties: lower id first).
        void ShowPodium(int winnerId)
        {
            if (_hud == null) return;
            var ids = new List<int>(players.Length);
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && players[i].Simulation != null) ids.Add(players[i].Simulation.Id);
            ids.Sort((a, b) =>
            {
                int sa = a == winnerId ? int.MaxValue : _round.GetScore(a);
                int sb = b == winnerId ? int.MaxValue : _round.GetScore(b);
                return sa != sb ? sb.CompareTo(sa) : a.CompareTo(b);
            });
            var ranked = ids.ToArray();
            var scores = new int[ranked.Length];
            for (int i = 0; i < ranked.Length; i++) scores[i] = _round.GetScore(ranked[i]);
            _hud.ShowPodium(ranked, scores);
        }

        // Focus of every human player (-1 = none) on the HUD; the local focus restarts on card 0 each draft.
        void SetAllFocus(int index)
        {
            if (_demo || (!_lobbyMode && _keyboardPlayerId < 0)) return;
            for (int i = 0; i < players.Length && i < _focus.Length; i++)
            {
                _focus[i] = Mathf.Max(0, index);
                _stickLatched[i] = false;
                var agent = players[i];
                if (agent == null || agent.Simulation == null) continue;
                int id = agent.Simulation.Id;
                // Gamepads only: the keyboard picks directly with 1/2/3, so it has no focus to show.
                if (_pads[i] != null && _hud != null) _hud.SetDraftFocus(id, index);
            }
        }

        public void OnRoundEvent(in RoundEvent e)
        {
            if (_driver == null || !_driver.Hold(e)) TellRoundEvent(e);
        }

        /// <summary>A round event for the screen: at once in the local game, when it is certain online.</summary>
        public void TellRoundEvent(RoundEvent e)
        {
            TellRarity(e);
            switch (e.Kind)
            {
                case RoundEventKind.RoundStarted:
                    RefreshAllRerolls(); // a free reroll expires when the round opens
                    if (e.Round > 1 && _round.Rules.Law != LawKind.None) _hud?.ShowBanner(LawReminder(_round.Rules.Law), false); // the law, recalled at each round
                    break;
                case RoundEventKind.RoundWon: _lastEvent = $"Round {e.Round} : joueur {e.PlayerId}"; break;
                case RoundEventKind.RoundDrawn: _lastEvent = $"Round {e.Round} : égalité"; break;
                case RoundEventKind.MatchWon: _lastEvent = $"Partie : joueur {e.PlayerId}"; ShowPodium(e.PlayerId); break;
                case RoundEventKind.RingAnnounced: _lastEvent = $"Anneau {e.Ring} dans {e.Delay:0.0} s"; break;
                case RoundEventKind.RingCollapsed: _lastEvent = $"Anneau {e.Ring} effondré"; break;
                case RoundEventKind.SuddenDeathStarted: _lastEvent = "Mort subite"; break;
                case RoundEventKind.DraftOpened:
                    _lastEvent = "Tirage ouvert";
                    RefreshAllRerolls();
                    if (_demo) DemoRerolls();
                    break;
                case RoundEventKind.CrownAwarded: _lastEvent = $"Couronne : joueur {e.PlayerId}"; _hud?.SetCrown(e.PlayerId); break;
                case RoundEventKind.CrownLost: _lastEvent = $"Couronne perdue : joueur {e.PlayerId}"; _hud?.SetCrown(-1); break;
                case RoundEventKind.VoteOpened: _lastEvent = "Vote ouvert"; OnVoteOpened(); break;
                case RoundEventKind.VoteCast: _hud?.SetVoteCursor(e.PlayerId, e.CardIndex); break;
                case RoundEventKind.VoteResolved:
                    _lastEvent = $"Vote : {e.AugmentationId}{(e.Amount == 1 ? " (tirage)" : "")}";
                    _hud?.ShowVoteResult(e.CardIndex, e.Amount == 1);
                    UiCue.Raise(Cue.VoteResult);
                    RefreshMalusTags();
                    break;
                case RoundEventKind.MalusExpired: _lastEvent = $"Malus fini : joueur {e.PlayerId} {e.AugmentationId}"; RefreshMalusTags(); break;
                case RoundEventKind.PrimeAwarded:
                    _lastEvent = $"Prime : joueur {e.PlayerId}";
                    _hud?.ShowBanner(MatchTexts.Prime, false, e.PlayerId);
                    RefreshAllRerolls();
                    break;
                case RoundEventKind.Rerolled: RefreshAllRerolls(); break;
                case RoundEventKind.DraftBonus:
                    _lastEvent = $"Bonus tirage : joueur {e.PlayerId} type {e.Amount}";
                    _hud?.ShowBanner(MatchTexts.ForBonus((DraftBonusKind)e.Amount), e.Amount == (int)DraftBonusKind.RarityUp, e.PlayerId);
                    RefreshAllRerolls();
                    break;
                case RoundEventKind.PrismaticRound: _lastEvent = "Round prismatique"; _hud?.ShowBanner(MatchTexts.PrismaticRound, true); break;
                case RoundEventKind.DraftCardChosen: _lastEvent = $"Tirage : joueur {e.PlayerId} prend {e.AugmentationId}"; break;
            }
            if (e.Kind == RoundEventKind.DraftCardChosen || e.Kind == RoundEventKind.VoteResolved || e.Kind == RoundEventKind.CrownAwarded)
                Debug.Log("[MatchHost] " + _lastEvent);
            RoundEventRaised?.Invoke(e);
            RoundEventBus.Publish(e); // camera rotation (presentation has no Match reference)
        }

        static bool LawPassPressed()
        {
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            foreach (var pad in Gamepad.all) if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) return true;
            return false;
        }

        static string LawReminder(LawKind law)
        {
            var sb = new StringBuilder();
            AugmentationTexts.AppendName(sb, LawCatalog.IdOf(law));
            return string.Format(UiStrings.LawReminderFormat, sb);
        }

        void OnGUI()
        {
#if UNITY_EDITOR
            DrawSpellTry();
#endif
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
