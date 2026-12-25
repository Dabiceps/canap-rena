using System;
using CanapRena.Core;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The front of the game, created by code in the Boot scene: the logo, title menu, options, lobby (join), match settings, then
    /// the match scene. Keyboard and gamepads only. A change of page goes through the blade cut (<see cref="ScreenCut"/>).
    /// </summary>
    public sealed partial class BootMenu : MonoBehaviour
    {
        public enum Page { Intro, Title, Options, Lobby, Setup, Loading, Online, OnlineCode, OnlineFriends, OnlineLobby, OnlineLost }

        const int PlayRow = 0, OnlineRow = 1, OptionsRow = 2, QuitRow = 3;
        const int MapRow = 0, BotsRow = 1, EventsRow = 2, ScoreRow = 3, StartRow = 4, BackRow = 5;
        const int DefaultRoundsToWin = 5; // RoundTuning default, shown when the score is left alone

        // where the logo sits: big at the bottom while waiting for a key, then top left above the menu (docs/art/ui/ecrans.js LOGO)
        static readonly Vector3 LogoBig = new Vector3(960f, 870f, 1560f), LogoMenu = new Vector3(496f, 212f, 775f);

        /// <summary>The logo plays once per launch; coming back from a match goes straight to the menu.</summary>
        static bool _introSeen;

        readonly MenuInput _input = new MenuInput();
        readonly InputFamily[] _slotFamilies = new InputFamily[LobbyRoster.MaxPlayers];
        MenuPanel _panel;
        LobbyScreen _lobby;
        LobbyRoster _roster;
        LogoAnim _logo;
        HintBar _introHint;
        string[] _labels;
        MatchSetup _setup;
        OptionsMenu _options;

        public Page Current { get; private set; }
        public MenuPanel Panel => _panel;
        public LobbyScreen Lobby => _lobby;
        public LogoAnim Logo => _logo;

        /// <summary>Forgets the intro (tests).</summary>
        public static void ResetIntro() => _introSeen = false;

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
            if (cam != null) // flat night backdrop instead of the default sky
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UiStyle.Night;
            }
            _panel = MenuPanel.Create(transform, "Menu");
            _lobby = LobbyScreen.Create(transform, true);
            _logo = LogoAnim.Create(_panel.Root);
            _introHint = HintBar.Create(_panel.Root, new Vector2(0f, 952f));
            _options = new OptionsMenu(_panel);
            BuildLobbyButtons();
            BuildOnlineButtons();
            if (MenuSession.ReturnTo == MenuSession.Entry.Setup && MenuSession.FromMenu)
            {
                _roster = MenuSession.Roster;
                _labels = MenuSession.Labels;
                OpenSetup();
            }
            else
            {
                MenuSession.Clear();
                if (ResumeOnline()) return;
                if (_introSeen) { _logo.SetPlace(LogoMenu.x, LogoMenu.y, LogoMenu.z); _logo.Skip(); OpenTitle(PlayRow); }
                else OpenIntro();
            }
        }

        void OpenIntro()
        {
            Current = Page.Intro;
            MenuPointer.Arm();
            _panel.Decor.HideAll();
            _panel.Decor.Stage.Warm(); // the hero is loaded and drawn once while the logo plays, so the first join does not hitch
            _lobby.Show(false);
            _panel.Show(true);
            _panel.SetTitle("");
            _panel.SetRows();
            _panel.SetNote("");
            _logo.gameObject.SetActive(true);
            _logo.SetPlace(LogoBig.x, LogoBig.y, LogoBig.z);
            _introHint.gameObject.SetActive(true);
            _introHint.Set(_input.Family, new HintItem(HintAction.Confirm, UiStrings.TitleIntro));
            _introHint.AlignCentre(960f);
        }

        void OpenTitle(int focus, float rowsDelay = 0f)
        {
            _introSeen = true;
            Current = Page.Title;
            MenuPointer.Arm();
            _lobby.Show(false);
            _panel.Show(true);
            _introHint.gameObject.SetActive(false);
            _logo.gameObject.SetActive(true);
            _panel.SetTitle("");
            _panel.SetNote("");
            _panel.RowX = 196f;
            ShowTitleFloor();
            _panel.RowTop = 452f;
            _panel.RowStep = 122f;
            _panel.RowHeight = 92f;
            _panel.RowFont = UiStyle.SizeTitleRow;
            _panel.OpenDelay = rowsDelay;
            _panel.SetRows(UiStrings.MenuPlay, UiStrings.MenuOnline, UiStrings.MenuOptions, UiStrings.MenuQuit);
            _panel.SetStandardHint(_input.Family);
            _panel.Focus = focus;
        }

        void PagedPanel()
        {
            _introHint.gameObject.SetActive(false);
            _logo.gameObject.SetActive(false);
            _panel.RowX = 150f;
            _panel.Decor.HideSeats();
            _panel.Decor.SetFloor(1300f, 620f, 760f);
            _panel.RowTop = 250f;
            _panel.RowStep = UiStyle.MenuRowStep;
            _panel.RowHeight = UiStyle.MenuRowHeight;
            _panel.RowFont = UiStyle.SizeMenuRow;
            _panel.SetNote("");
        }

        // The four rings of the title: the colour of the player once a gamepad is plugged in for them, dashed grey otherwise.
        static readonly Vector2[] TitleRings = { new Vector2(1340f, 560f), new Vector2(1640f, 710f), new Vector2(1340f, 860f), new Vector2(1040f, 710f) };
        int _titlePads = -1;

        void ShowTitleFloor()
        {
            _panel.Decor.HideSeats();
            _panel.Decor.SetFloor(1340f, 710f, 760f);
            _titlePads = -1;
            RefreshTitleRings();
        }

        void RefreshTitleRings()
        {
            int pads = Mathf.Min(Gamepad.all.Count, MenuDecor.Seats);
            if (pads == _titlePads) return;
            _titlePads = pads;
            for (int i = 0; i < MenuDecor.Seats; i++)
                _panel.Decor.SetSeat(i, TitleRings[i], 92, i < pads ? PlayerPalette.Get(i) : (Color?)null, null);
        }

        // The settings: the players who joined stand in their rings, small; the other seats are free. Bots are not shown.
        static readonly Vector2[] SetupRings = { new Vector2(1400f, 520f), new Vector2(1660f, 650f), new Vector2(1400f, 780f), new Vector2(1140f, 650f) };

        void ShowSetupFloor()
        {
            _panel.Decor.SetFloor(1400f, 650f, 700f);
            _panel.Decor.SetScale(109f);
            for (int i = 0; i < MenuDecor.Seats; i++)
            {
                bool joined = _roster != null && _roster.IsSlotJoined(i);
                _panel.Decor.SetSeat(i, SetupRings[i], 84, joined ? PlayerPalette.Get(i) : (Color?)null, joined ? SeatLook.Of(i) : (SeatLook?)null);
            }
        }

        void OpenOptions()
        {
            Current = Page.Options;
            MenuPointer.Arm();
            _lobby.Show(false);
            _panel.Show(true);
            PagedPanel();
            _options.Open();
            if (GameOptions.HasMusic) _panel.SetNote(UiStrings.MusicCredit);
            _panel.SetStandardHint(_input.Family);
        }

        void OpenLobby(bool keepPlayers)
        {
            Current = Page.Lobby;
            MenuPointer.Arm();
            _panel.Decor.HideAll();
            if (!keepPlayers || _roster == null)
            {
                _roster = new LobbyRoster();
                _labels = new string[LobbyRoster.MaxPlayers];
            }
            _panel.Show(false);
            _introHint.gameObject.SetActive(false);
            _logo.gameObject.SetActive(false);
            _lobby.Show(true);
            RefreshLobby();
        }

        void RefreshLobby()
        {
            PlayerPalette.Apply(_roster.ColorsOfSlots());
            for (int s = 0; s < LobbyRoster.MaxPlayers; s++)
            {
                bool joined = _roster.IsSlotJoined(s);
                _lobby.SetSlot(s, joined, joined ? _labels[s] : "", joined ? SlotFamily(s) : _input.Family);
            }
            int n = _roster.Count;
            _lobby.SetHeader(UiStrings.LobbyWho, n == 0 ? UiStrings.LobbyNeedOne : string.Format(UiStrings.LobbyReadyFormat, n, n > 1 ? "s" : "", n));
            if (_input.Family == InputFamily.Mouse) _lobby.SetHint(_input.Family, new HintItem(HintAction.Back, n > 0 ? UiStrings.HintLeave : UiStrings.HintBack)); // "Continuer" is a button
            else if (n > 0) _lobby.SetHint(_input.Family, new HintItem(HintAction.Start, UiStrings.HintContinue), new HintItem(HintAction.Back, UiStrings.HintLeave));
            else _lobby.SetHint(_input.Family, new HintItem(HintAction.Back, UiStrings.HintBack));
        }

        InputFamily SlotFamily(int slot) => _labels[slot] == UiStrings.KeyboardLabel ? InputFamily.Keyboard : _slotFamilies[slot];

        void OpenSetup()
        {
            Current = Page.Setup;
            MenuPointer.Arm();
            PlayerPalette.Apply(_roster.ColorsOfSlots());
            _setup = new MatchSetup(_roster.Count, MatchSetup.LoadMaps());
            _lobby.Show(false);
            _panel.Show(true);
            PagedPanel();
            _panel.RowTop = 226f;
            _panel.SetTitle(UiStrings.SetupTitle);
            ShowSetupFloor();
            _panel.SetRows(UiStrings.SetupMap, UiStrings.SetupBots, UiStrings.SetupEvents, UiStrings.SetupScore, UiStrings.SetupStart, UiStrings.MenuBack);
            _panel.SetStandardHint(_input.Family);
            _panel.Focus = StartRow;
            RefreshSetup();
        }

        void RefreshSetup()
        {
            _panel.SetValue(MapRow, _setup.MapLabel);
            _panel.SetValue(BotsRow, _setup.Bots.ToString());
            _panel.SetValue(EventsRow, _setup.Events ? UiStrings.Yes : UiStrings.No);
            _panel.SetValue(ScoreRow, _setup.Score == 0 ? string.Format(UiStrings.ScoreDefaultFormat, DefaultRoundsToWin) : _setup.Score.ToString());
            _panel.SetNote(_setup.CanStart ? "" : UiStrings.SetupNeedOpponent);
        }

        // A page change is a cut of the blade; while it runs nothing is read, and a press that changes page is never read twice.
        void Go(Action open)
        {
            _panel.Hit();
            ScreenCut.Run(() => { if (this != null) open(); }); // the scene may be left (an online match that starts) while the screen closes
        }

        void OnDestroy() { UnhookText(); MenuPointer.ApplyCursor(false); }

        void Update()
        {
            _input.Read();
            MenuPointer.ApplyCursor(true);
            SyncLobbyButtons();
            if (ScreenCut.Busy) return;
            _panel.SetFamily(_input.Family);
            _lobby.SetFamily(_input.Family);
            if (Net.AcceptInvite()) { Go(OpenOnlineLobby); return; }
            switch (Current)
            {
                case Page.Intro: TickIntro(); break;
                case Page.Title: RefreshTitleRings(); TickTitle(); break;
                case Page.Options: if (_options.Tick(_input)) Go(() => OpenTitle(OptionsRow)); break;
                case Page.Lobby: TickLobby(); break;
                case Page.Setup: TickSetup(); break;
                case Page.Online: TickOnline(); break;
                case Page.OnlineCode: TickOnlineCode(); break;
                case Page.OnlineFriends: TickOnlineFriends(); break;
                case Page.OnlineLobby: TickOnlineLobby(); break;
                case Page.OnlineLost: TickOnlineLost(); break;
            }
        }

        void TickIntro()
        {
            _introHint.Set(_input.Family, new HintItem(HintAction.Confirm, UiStrings.TitleIntro));
            _introHint.AlignCentre(960f);
            if (!_input.Confirm && !_input.Start && !_input.Click) return;
            MenuPointer.Consume();
            UiCue.Raise(Cue.Confirm);
            // the logo climbs to its place while the menu rows slide in
            _logo.MoveTo(LogoMenu.x, LogoMenu.y, LogoMenu.z);
            OpenTitle(PlayRow, UiStyle.LogoMoveTime);
        }

        void TickTitle()
        {
            _input.Drive(_panel);
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (!_input.Confirm) return;
            UiCue.Raise(Cue.Confirm);
            if (_panel.Focus == PlayRow) Go(() => OpenLobby(false));
            else if (_panel.Focus == OnlineRow) Go(() => OpenOnline(OnCreateRow));
            else if (_panel.Focus == OptionsRow) Go(OpenOptions);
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
            if (_input.Family != _lobbyFamily) { _lobbyFamily = _input.Family; RefreshLobby(); } // the join line follows the device in use
            var k = Keyboard.current;
            var pads = Gamepad.all;
            bool enter = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);

            // Continue first: only a player who joined before this frame can continue, so the joining press never also does.
            bool go = enter && _roster.IsJoined(LobbyRoster.KeyboardDevice);
            for (int i = 0; i < pads.Count && !go; i++)
                if (pads[i].startButton.wasPressedThisFrame && _roster.IsJoined(pads[i].deviceId)) go = true;
            if (go) { UiCue.Raise(Cue.Ready); Go(OpenSetup); return; }

            bool changed = false;
            if (k != null)
            {
                if (enter && _roster.TryJoin(LobbyRoster.KeyboardDevice, out int s)) { _labels[s] = UiStrings.KeyboardLabel; changed = true; UiCue.Raise(Cue.Join); }
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (Leave(LobbyRoster.KeyboardDevice)) changed = true;
                    else if (_roster.Count == 0) { UiCue.Raise(Cue.Back); Go(() => OpenTitle(PlayRow)); return; }
                }
            }
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad.buttonSouth.wasPressedThisFrame && _roster.TryJoin(pad.deviceId, out int s))
                {
                    _labels[s] = UiStrings.PadLabel + " " + (i + 1);
                    _slotFamilies[s] = MenuInput.FamilyOf(pad);
                    changed = true;
                    UiCue.Raise(Cue.Join);
                }
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    if (Leave(pad.deviceId)) changed = true;
                    else if (_roster.Count == 0) { UiCue.Raise(Cue.Back); Go(() => OpenTitle(PlayRow)); return; }
                }
            }
            if (TickLobbyMouse(ref changed)) return;
            // a player who joined changes colour with left / right (d-pad, stick, arrows or A / D); a colour another player holds is skipped
            for (int slot = 0; slot < _roster.Count; slot++)
            {
                int dir = ColorStep(slot, k, pads);
                if (dir != 0 && _roster.CycleColor(slot, dir)) { changed = true; UiCue.Raise(Cue.Move); }
            }
            if (changed) RefreshLobby();
        }

        readonly int[] _stickDir = new int[LobbyRoster.MaxPlayers];

        int ColorStep(int slot, Keyboard k, UnityEngine.InputSystem.Utilities.ReadOnlyArray<Gamepad> pads)
        {
            int device = _roster.DeviceAt(slot);
            if (device == LobbyRoster.KeyboardDevice)
            {
                if (k == null) return 0;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) return -1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) return 1;
                return 0;
            }
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad.deviceId != device) continue;
                if (pad.dpad.left.wasPressedThisFrame) return -1;
                if (pad.dpad.right.wasPressedThisFrame) return 1;
                float x = pad.leftStick.x.ReadValue();
                int held = x < -0.6f ? -1 : x > 0.6f ? 1 : Mathf.Abs(x) < 0.3f ? 0 : _stickDir[slot];
                int step = held != 0 && held != _stickDir[slot] ? held : 0; // one step per push of the stick
                _stickDir[slot] = held;
                return step;
            }
            return 0;
        }

        // Leaving shifts the players after it up one slot, labels too. False when the device had not joined.
        bool Leave(int device)
        {
            int slot = _roster.SlotOf(device);
            if (slot < 0) return false;
            for (int i = slot; i < _roster.Count - 1; i++) { _labels[i] = _labels[i + 1]; _slotFamilies[i] = _slotFamilies[i + 1]; }
            _roster.Leave(device);
            UiCue.Raise(Cue.Back);
            return true;
        }

        void TickSetup()
        {
            _input.Drive(_panel);
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (_input.Back || (_input.Confirm && _panel.Focus == BackRow))
            {
                _setup.Apply();
                UiCue.Raise(Cue.Back);
                Go(() => OpenLobby(true));
                return;
            }
            if (_input.Start || (_input.Confirm && _panel.Focus == StartRow))
            {
                if (_setup.CanStart) Launch(); else UiCue.Raise(Cue.Refused);
                return;
            }
            int step = _input.Horizontal != 0 ? _input.Horizontal : _input.Confirm ? _input.ConfirmStep : 0;
            if (step == 0) return;
            if (_panel.Focus == MapRow) _setup.StepMap(step);
            else if (_panel.Focus == BotsRow) _setup.StepBots(step);
            else if (_panel.Focus == EventsRow) _setup.ToggleEvents();
            else if (_panel.Focus == ScoreRow) _setup.StepScore(step);
            _panel.Hit();
            UiCue.Raise(Cue.Move);
            RefreshSetup();
        }

        void Launch()
        {
            Current = Page.Loading;
            UiCue.Raise(Cue.Launch);
            _setup.Apply();
            MenuSession.Roster = _roster;
            MenuSession.Labels = _labels;
            _panel.Hit();
            ScreenCut.Run(() => SceneManager.LoadScene(MenuSession.MatchScene));
        }
    }
}
