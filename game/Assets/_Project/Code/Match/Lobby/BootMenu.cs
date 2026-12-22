using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The front of the game, created by code in the Boot scene: title, options, lobby (join, colours), match settings,
    /// then the match scene. Keyboard and gamepads only.
    /// </summary>
    public sealed class BootMenu : MonoBehaviour
    {
        public enum Page { Title, Options, Lobby, Setup, Loading }

        const int PlayRow = 0, OptionsRow = 1, QuitRow = 2;
        const int MapRow = 0, BotsRow = 1, EventsRow = 2, ScoreRow = 3, StartRow = 4, BackRow = 5;
        const int DefaultRoundsToWin = 5; // RoundTuning default, shown when the score is left alone

        readonly MenuInput _input = new MenuInput();
        MenuPanel _panel;
        LobbyScreen _lobby;
        LobbyRoster _roster;
        string[] _labels;
        MatchSetup _setup;

        public Page Current { get; private set; }
        public MenuPanel Panel => _panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != MenuSession.BootScene) return;
            var go = new GameObject("BootMenu");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BootMenu>();
        }

        void Awake()
        {
            Time.timeScale = 1f;
            var cam = Camera.main;
            if (cam != null) // flat neutral backdrop instead of the default sky
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UiStyle.MenuBack;
            }
            _panel = MenuPanel.Create(transform, "Menu", false);
            _lobby = LobbyScreen.Create(transform);
            if (MenuSession.ReturnTo == MenuSession.Entry.Setup && MenuSession.FromMenu)
            {
                _roster = MenuSession.Roster;
                _labels = MenuSession.Labels;
                OpenSetup();
            }
            else
            {
                MenuSession.Clear();
                OpenTitle(PlayRow);
            }
        }

        void OpenTitle(int focus)
        {
            Current = Page.Title;
            _lobby.Show(false);
            _panel.Show(true);
            _panel.SetTitle(UiStrings.GameTitle);
            _panel.SetRows(UiStrings.MenuPlay, UiStrings.MenuOptions, UiStrings.MenuQuit);
            _panel.SetHint(UiStrings.MenuHint);
            _panel.Focus = focus;
        }

        void OpenLobby(bool keepPlayers)
        {
            Current = Page.Lobby;
            if (!keepPlayers || _roster == null)
            {
                _roster = new LobbyRoster();
                _labels = new string[LobbyRoster.MaxPlayers];
            }
            _panel.Show(false);
            _lobby.Show(true);
            RefreshLobby();
        }

        void RefreshLobby()
        {
            for (int s = 0; s < LobbyRoster.MaxPlayers; s++)
                _lobby.SetSlot(s, _roster.IsSlotJoined(s), _roster.IsSlotJoined(s) ? _labels[s] : "");
            bool any = _roster.Count > 0;
            _lobby.SetHint(any ? UiStrings.LobbyContinueHint : UiStrings.LobbyBackHint, any);
        }

        void OpenSetup()
        {
            Current = Page.Setup;
            _setup = new MatchSetup(_roster.Count, MatchSetup.LoadMaps());
            _lobby.Show(false);
            _panel.Show(true);
            _panel.SetTitle(UiStrings.SetupTitle);
            _panel.SetRows(UiStrings.SetupMap, UiStrings.SetupBots, UiStrings.SetupEvents, UiStrings.SetupScore, UiStrings.SetupStart, UiStrings.MenuBack);
            _panel.Focus = StartRow;
            RefreshSetup();
        }

        void RefreshSetup()
        {
            _panel.SetValue(MapRow, Choice(_setup.MapLabel));
            _panel.SetValue(BotsRow, Choice(_setup.Bots.ToString()));
            _panel.SetValue(EventsRow, Choice(_setup.Events ? UiStrings.Yes : UiStrings.No));
            _panel.SetValue(ScoreRow, Choice(_setup.Score == 0 ? string.Format(UiStrings.ScoreDefaultFormat, DefaultRoundsToWin) : _setup.Score.ToString()));
            _panel.SetHint(_setup.CanStart ? UiStrings.MenuHint : UiStrings.SetupNeedOpponent);
        }

        static string Choice(string value) => string.Format(UiStrings.ValueFormat, value);

        // One page per frame: a press that changes page is never read twice.
        void Update()
        {
            _input.Read();
            switch (Current)
            {
                case Page.Title: TickTitle(); break;
                case Page.Options: if (OptionsMenu.Tick(_panel, _input)) OpenTitle(OptionsRow); break;
                case Page.Lobby: TickLobby(); break;
                case Page.Setup: TickSetup(); break;
            }
        }

        void TickTitle()
        {
            if (_input.Vertical != 0) _panel.Focus += _input.Vertical;
            if (!_input.Confirm) return;
            if (_panel.Focus == PlayRow) OpenLobby(false);
            else if (_panel.Focus == OptionsRow) { Current = Page.Options; OptionsMenu.Open(_panel); }
            else if (_panel.Focus == QuitRow) Quit();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void TickLobby()
        {
            var k = Keyboard.current;
            var pads = Gamepad.all;
            bool enter = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);

            // Continue first: only a player who joined before this frame can continue, so the joining press never also does.
            bool go = enter && _roster.IsJoined(LobbyRoster.KeyboardDevice);
            for (int i = 0; i < pads.Count && !go; i++)
                if (pads[i].startButton.wasPressedThisFrame && _roster.IsJoined(pads[i].deviceId)) go = true;
            if (go) { OpenSetup(); return; }

            bool changed = false;
            if (k != null)
            {
                if (enter && _roster.TryJoin(LobbyRoster.KeyboardDevice, out int s)) { _labels[s] = UiStrings.KeyboardLabel; changed = true; }
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (Leave(LobbyRoster.KeyboardDevice)) changed = true;
                    else if (_roster.Count == 0) { OpenTitle(PlayRow); return; }
                }
            }
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad.buttonSouth.wasPressedThisFrame && _roster.TryJoin(pad.deviceId, out int s)) { _labels[s] = UiStrings.PadLabel + " " + (i + 1); changed = true; }
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    if (Leave(pad.deviceId)) changed = true;
                    else if (_roster.Count == 0) { OpenTitle(PlayRow); return; }
                }
            }
            if (changed) RefreshLobby();
        }

        // Leaving shifts the players after it up one slot, labels too. False when the device had not joined.
        bool Leave(int device)
        {
            int slot = _roster.SlotOf(device);
            if (slot < 0) return false;
            for (int i = slot; i < _roster.Count - 1; i++) _labels[i] = _labels[i + 1];
            _roster.Leave(device);
            return true;
        }

        void TickSetup()
        {
            if (_input.Vertical != 0) _panel.Focus += _input.Vertical;
            if (_input.Back || (_input.Confirm && _panel.Focus == BackRow))
            {
                _setup.Apply();
                OpenLobby(true);
                return;
            }
            if (_input.Start || (_input.Confirm && _panel.Focus == StartRow))
            {
                if (_setup.CanStart) Launch();
                return;
            }
            int step = _input.Horizontal != 0 ? _input.Horizontal : _input.Confirm ? 1 : 0;
            if (step == 0) return;
            if (_panel.Focus == MapRow) _setup.StepMap(step);
            else if (_panel.Focus == BotsRow) _setup.StepBots(step);
            else if (_panel.Focus == EventsRow) _setup.ToggleEvents();
            else if (_panel.Focus == ScoreRow) _setup.StepScore(step);
            RefreshSetup();
        }

        void Launch()
        {
            Current = Page.Loading;
            _setup.Apply();
            MenuSession.Roster = _roster;
            MenuSession.Labels = _labels;
            SceneManager.LoadScene(MenuSession.MatchScene);
        }
    }
}
