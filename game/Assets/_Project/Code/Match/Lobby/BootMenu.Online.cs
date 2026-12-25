using System.Collections.Generic;
using System.Text;
using CanapRena.Core;
using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The online pages of the title screens (docs/tech/MULTI_ECRANS.md): "En ligne", join with a code, the games of friends, the online lobby,
    /// the wait and the lost connection. Same panels as every other page ("La lame", "Le sol"); each one answers the keyboard, the pads and
    /// the mouse like the rest of the menus. Everything the network says comes from <see cref="OnlineServices.Current"/>: this file never
    /// touches a transport, a Steam call or the match, and the screens only show what the service tells them.
    /// </summary>
    public sealed partial class BootMenu
    {
        const int OnCreateRow = 0, OnCodeRow = 1, OnFriendsRow = 2, OnBackRow = 3;
        const int CodeRow = 0, PasteRow = 1, JoinRow = 2, CodeBackRow = 3;
        const int MaxFriendRows = 6;
        const string CodeSigns = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        const int CodeLength = 8;

        static IOnlineService Net => OnlineServices.Current;

        readonly StringBuilder _code = new StringBuilder(CodeLength);
        int _codeCursor;
        bool _codeEditing, _textHooked;
        readonly List<OnlineGameInfo> _friendGames = new List<OnlineGameInfo>();
        MenuPanel _onlineButtons;
        string _onlineSig = "";
        OnlinePhase _lastPhase;

        /// <summary>The bottom buttons of the online lobby (tests, tools).</summary>
        public MenuPanel OnlineButtons => _onlineButtons;
        /// <summary>The code typed on the "Rejoindre" page (tests).</summary>
        public string TypedCode => _code.ToString();

        static bool IsOnlinePage(Page p) => p == Page.Online || p == Page.OnlineCode || p == Page.OnlineFriends || p == Page.OnlineLobby || p == Page.OnlineLost;

        void BuildOnlineButtons()
        {
            _onlineButtons = MenuPanel.Create(transform, "OnlineButtons", false, 600f, 120);
            _onlineButtons.RowX = 96f;
            _onlineButtons.Show(false);
        }

        // Back from an online match: its lobby again, or the reason why it stopped.
        bool ResumeOnline()
        {
            var net = Net;
            if (net.Phase == OnlinePhase.Idle && net.Problem == OnlineProblem.None) return false;
            _introSeen = true;
            if (net.Phase == OnlinePhase.Lost) OpenOnlineLost();
            else if (net.Phase == OnlinePhase.Idle) OpenOnline(OnCreateRow, ProblemText(net.Problem));
            else OpenOnlineLobby();
            return true;
        }

        void QuitOnlinePages()
        {
            UiCue.Raise(Cue.Back);
            Net.Leave(); // forgets the last message
            Go(() => OpenTitle(OnlineRow));
        }

        void HookText()
        {
            if (_textHooked || Keyboard.current == null) return;
            Keyboard.current.onTextInput += OnText;
            _textHooked = true;
        }

        void UnhookText()
        {
            if (!_textHooked) return;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
            _textHooked = false;
        }

        string ProblemText(OnlineProblem p)
        {
            switch (p)
            {
                case OnlineProblem.SteamClosed: return UiStrings.OnlineSteamClosed;
                case OnlineProblem.DifferentVersion: return UiStrings.OnlineDifferentVersion;
                case OnlineProblem.Full: return UiStrings.OnlineFull;
                case OnlineProblem.AlreadyStarted: return UiStrings.OnlineStarted;
                case OnlineProblem.NoAnswer: return UiStrings.OnlineNoAnswer;
                case OnlineProblem.WrongCode: return UiStrings.OnlineWrongCode;
                case OnlineProblem.Lost: return UiStrings.OnlineLost;
                default: return "";
            }
        }

        // ---- "En ligne" ----------------------------------------------------------------------------------------------

        void OpenOnline(int focus, string note = null)
        {
            if (this == null) return; // the menu went away behind the closing screen
            Current = Page.Online;
            UnhookText();
            MenuPointer.Arm();
            _lobby.Show(false);
            _onlineButtons.Show(false);
            _panel.Show(true);
            PagedPanel();
            _panel.SetTitle(UiStrings.MenuOnline);
            _panel.Decor.HideSeats();
            _panel.SetRows(UiStrings.OnlineCreate, UiStrings.OnlineJoinCode, UiStrings.OnlineFriends, UiStrings.MenuBack);
            _panel.SetStandardHint(_input.Family);
            _panel.SetNote(note ?? (Net.SteamOpen ? "" : UiStrings.OnlineSteamClosed));
            _panel.Focus = focus;
        }

        void TickOnline()
        {
            _input.Drive(_panel);
            TellDevice();
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (_input.Back) { QuitOnlinePages(); return; }
            if (!_input.Confirm) return;
            int row = _panel.Focus;
            if (row == OnBackRow) { QuitOnlinePages(); return; }
            if (!Net.SteamOpen) { UiCue.Raise(Cue.Refused); _panel.SetNote(UiStrings.OnlineSteamClosed); return; }
            UiCue.Raise(Cue.Confirm);
            if (row == OnCreateRow)
            {
                Net.Create(true);
                if (Net.Problem != OnlineProblem.None) { UiCue.Raise(Cue.Refused); _panel.SetNote(ProblemText(Net.Problem)); return; }
                Go(OpenOnlineLobby);
            }
            else if (row == OnCodeRow) Go(OpenOnlineCode);
            else if (row == OnFriendsRow) Go(OpenOnlineFriends);
        }

        void TellDevice() { if (_input.LastDevice.HasValue) Net.UseDevice(_input.LastDevice.Value); }

        // ---- the code ------------------------------------------------------------------------------------------------

        void OpenOnlineCode()
        {
            Current = Page.OnlineCode;
            MenuPointer.Arm();
            HookText();
            _lobby.Show(false);
            _panel.Show(true);
            PagedPanel();
            _panel.SetTitle(UiStrings.OnlineCodeTitle);
            _panel.Decor.HideSeats();
            _panel.SetRows(UiStrings.OnlineCodeRow, UiStrings.OnlineCodePaste, UiStrings.OnlineJoin, UiStrings.MenuBack);
            _panel.SetStandardHint(_input.Family);
            _codeEditing = false;
            _codeCursor = Mathf.Min(_code.Length, CodeLength - 1);
            RefreshCode();
            _panel.Focus = _code.Length == CodeLength ? JoinRow : CodeRow;
        }

        string CodeValue()
        {
            var sb = new StringBuilder(12);
            for (int i = 0; i < CodeLength; i++)
            {
                if (i == 4) sb.Append('-');
                bool on = _codeEditing && i == _codeCursor;
                char c = i < _code.Length ? _code[i] : '_';
                if (on) sb.Append('[').Append(c).Append(']'); else sb.Append(c);
            }
            return sb.ToString();
        }

        void RefreshCode()
        {
            _panel.SetValue(CodeRow, CodeValue());
            _panel.SetNote(_codeEditing ? UiStrings.OnlineCodeEditing : Current == Page.OnlineCode && _codeProblem != "" ? _codeProblem : UiStrings.OnlineCodeHelp);
        }

        string _codeProblem = "";

        static char Normal(char typed)
        {
            char c = char.ToUpperInvariant(typed);
            if (c == 'O') c = '0';
            if (c == 'I' || c == 'L') c = '1';
            return CodeSigns.IndexOf(c) >= 0 ? c : '\0';
        }

        void OnText(char typed)
        {
            if (Current != Page.OnlineCode || ScreenCut.Busy) return;
            char c = Normal(typed);
            if (c == '\0') return;
            if (_code.Length >= CodeLength) return;
            _code.Append(c);
            _codeCursor = Mathf.Min(_code.Length, CodeLength - 1);
            _codeProblem = "";
            RefreshCode();
        }

        void Paste()
        {
            var text = GUIUtility.systemCopyBuffer ?? "";
            var fresh = new StringBuilder();
            foreach (char t in text)
            {
                char c = Normal(t);
                if (c != '\0' && fresh.Length < CodeLength) fresh.Append(c);
            }
            if (fresh.Length == 0) { UiCue.Raise(Cue.Refused); return; }
            _code.Clear().Append(fresh);
            _codeCursor = Mathf.Min(_code.Length, CodeLength - 1);
            _codeProblem = "";
            UiCue.Raise(Cue.Confirm);
            RefreshCode();
        }

        void StepCodeSign(int dir)
        {
            while (_code.Length <= _codeCursor) _code.Append(CodeSigns[0]);
            int at = CodeSigns.IndexOf(_code[_codeCursor]);
            _code[_codeCursor] = CodeSigns[((at + dir) % CodeSigns.Length + CodeSigns.Length) % CodeSigns.Length];
        }

        void TickOnlineCode()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.backspaceKey.wasPressedThisFrame && _code.Length > 0) { _code.Length--; _codeCursor = Mathf.Min(_code.Length, CodeLength - 1); _codeProblem = ""; RefreshCode(); }
                if ((k.ctrlKey.isPressed || k.leftCommandKey.isPressed) && k.vKey.wasPressedThisFrame) Paste();
            }
            _input.Drive(_panel);
            TellDevice();
            bool onCode = _panel.Focus == CodeRow;
            if (_codeEditing && onCode)
            {
                // writing with a pad (or the arrows): up and down change the sign, left and right move
                if (_input.Vertical != 0) { StepCodeSign(-_input.Vertical); UiCue.Raise(Cue.Move); RefreshCode(); return; }
                if (_input.Horizontal != 0) { _codeCursor = Mathf.Clamp(_codeCursor + _input.Horizontal, 0, CodeLength - 1); UiCue.Raise(Cue.Move); RefreshCode(); return; }
                if (_input.Confirm || _input.Back) { _codeEditing = false; UiCue.Raise(Cue.Confirm); RefreshCode(); }
                return;
            }
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (_input.Back) { UiCue.Raise(Cue.Back); Go(() => OpenOnline(OnCodeRow)); return; }
            if (!_input.Confirm) return;
            int row = _panel.Focus;
            if (row == CodeRow) { _codeEditing = true; UiCue.Raise(Cue.Confirm); RefreshCode(); }
            else if (row == PasteRow) Paste();
            else if (row == CodeBackRow) { UiCue.Raise(Cue.Back); Go(() => OpenOnline(OnCodeRow)); }
            else if (row == JoinRow)
            {
                Net.JoinByCode(_code.ToString());
                if (Net.Problem != OnlineProblem.None) { UiCue.Raise(Cue.Refused); _codeProblem = ProblemText(Net.Problem); RefreshCode(); return; }
                UiCue.Raise(Cue.Confirm);
                Go(OpenOnlineLobby);
            }
        }

        // ---- the games of my friends ---------------------------------------------------------------------------------

        void OpenOnlineFriends()
        {
            Current = Page.OnlineFriends;
            UnhookText();
            MenuPointer.Arm();
            _lobby.Show(false);
            _panel.Show(true);
            PagedPanel();
            _panel.SetTitle(UiStrings.OnlineFriendsTitle);
            _panel.Decor.HideSeats();
            _friendsSig = null;
            ReadFriendGames();
            _panel.SetStandardHint(_input.Family);
            _panel.Focus = 0;
        }

        const float FriendsEvery = 1.5f;
        float _friendsAt;
        string _friendsSig;

        // Steam answers a little after the question: asked again while the page is open, drawn again only when something changed.
        void ReadFriendGames()
        {
            _friendsAt = Time.unscaledTime + FriendsEvery;
            var all = Net.FriendGames();
            var sig = new StringBuilder(64);
            for (int i = 0; i < all.Count && i < MaxFriendRows; i++) sig.Append(all[i].Id).Append(all[i].Friend).Append(all[i].FreeSeats).Append(all[i].Map).Append(all[i].SameVersion).Append('|');
            string now = sig.ToString();
            if (now == _friendsSig) return;
            _friendsSig = now;
            ulong held = _panel.Focus < _friendGames.Count ? _friendGames[_panel.Focus].Id : 0;
            _friendGames.Clear();
            for (int i = 0; i < all.Count && i < MaxFriendRows; i++) _friendGames.Add(all[i]);
            var labels = new string[_friendGames.Count + 1];
            for (int i = 0; i < _friendGames.Count; i++) labels[i] = _friendGames[i].Friend;
            labels[_friendGames.Count] = UiStrings.MenuBack;
            _panel.SetRows(labels);
            for (int i = 0; i < _friendGames.Count; i++)
            {
                var g = _friendGames[i];
                _panel.SetValue(i, g.SameVersion ? string.Format(UiStrings.OnlineFreeSeatsFormat, g.FreeSeats, g.FreeSeats > 1 ? "s" : "", g.Map) : UiStrings.OnlineOtherVersion);
            }
            _panel.SetNote(_friendGames.Count == 0 ? UiStrings.OnlineNoFriendGames : "");
            _panel.Focus = held == 0 ? _friendGames.Count : Mathf.Max(0, _friendGames.FindIndex(g => g.Id == held));
        }

        void TickOnlineFriends()
        {
            if (Time.unscaledTime >= _friendsAt) ReadFriendGames();
            _input.Drive(_panel);
            TellDevice();
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (_input.Back) { UiCue.Raise(Cue.Back); Go(() => OpenOnline(OnFriendsRow)); return; }
            if (!_input.Confirm) return;
            int row = _panel.Focus;
            if (row >= _friendGames.Count) { UiCue.Raise(Cue.Back); Go(() => OpenOnline(OnFriendsRow)); return; }
            Net.Join(_friendGames[row].Id);
            if (Net.Problem != OnlineProblem.None) { UiCue.Raise(Cue.Refused); _panel.SetNote(ProblemText(Net.Problem)); return; }
            UiCue.Raise(Cue.Confirm);
            Go(OpenOnlineLobby);
        }

        // ---- the lobby -----------------------------------------------------------------------------------------------

        void OpenOnlineLobby()
        {
            Current = Page.OnlineLobby;
            UnhookText();
            MenuPointer.Arm();
            _panel.Decor.HideAll();
            _panel.Show(false);
            _introHint.gameObject.SetActive(false);
            _logo.gameObject.SetActive(false);
            _lobby.Show(true);
            _lobby.ClearOnlineSeats();
            _onlineSig = "";
            _lastPhase = OnlinePhase.Idle;
            RefreshOnlineLobby();
        }

        bool Hosting => Net.IsHost;

        bool LocalReady()
        {
            for (int i = 0; i < 4; i++) { var s = Net.Seat(i); if (s.Present && s.Local) return s.Ready; }
            return false;
        }

        // Rebuilt only when what it shows changed.
        void RefreshOnlineLobby()
        {
            var net = Net;
            var sig = new StringBuilder(96);
            sig.Append((int)net.Phase).Append('|').Append(net.Code).Append('|').Append(net.FriendsOnly).Append('|').Append(net.IsHost).Append('|').Append(net.AllReady)
               .Append('|').Append(net.WaitingFor).Append('|').Append((int)_input.Family).Append('|').Append(net.Notice).Append('|').Append(net.Map);
            for (int i = 0; i < 4; i++) { var s = net.Seat(i); sig.Append('|').Append(s.Present).Append(s.Name).Append(s.Ready).Append(s.Host).Append(s.Color); }
            string now = sig.ToString();
            if (now == _onlineSig) return;
            _onlineSig = now;
            var colors = new int[4];
            for (int i = 0; i < 4; i++) { var s = net.Seat(i); colors[i] = s.Present ? s.Color : i; }
            PlayerPalette.Apply(colors);
            for (int i = 0; i < 4; i++)
            {
                var s = net.Seat(i);
                _lobby.SetOnlineSeat(i, s.Present, s.Name, s.Ready, s.Host, s.Local);
            }
            string code = net.Phase == OnlinePhase.Connecting || string.IsNullOrEmpty(net.Code) ? UiStrings.OnlineConnecting
                : string.Format(UiStrings.OnlineCodeFormat, net.Code) + "     " + (net.FriendsOnly ? UiStrings.OnlineFriendsOnly : UiStrings.OnlinePrivate)
                + (string.IsNullOrEmpty(net.Map) ? "" : "     " + string.Format(UiStrings.OnlineMapFormat, net.Map));
            _lobby.SetHeader(UiStrings.OnlineLobbyTitle, code);
            string note;
            if (net.Phase == OnlinePhase.Loading) note = string.Format(UiStrings.OnlineWaitingFormat, net.WaitingFor);
            else if (!string.IsNullOrEmpty(net.Notice)) note = net.Notice;
            else if (net.Phase != OnlinePhase.Lobby) note = "";
            else if (net.IsHost) note = net.AllReady ? UiStrings.LobbyEveryoneReady : UiStrings.OnlineWaitReady;
            else note = UiStrings.OnlineWaitHost;
            _lobby.SetNote(note);
            bool lobby = net.Phase == OnlinePhase.Lobby;
            if (_input.Family == InputFamily.Mouse || !lobby)
                _lobby.SetHint(_input.Family, new HintItem(HintAction.Back, UiStrings.HintLeave));
            else if (net.IsHost)
                _lobby.SetHint(_input.Family, new HintItem(HintAction.Confirm, UiStrings.OnlineLaunch),
                    new HintItem(PadKey.Reroll, UiStrings.OnlineInvite), new HintItem(HintAction.Back, UiStrings.HintLeave));
            else
                _lobby.SetHint(_input.Family, new HintItem(HintAction.Confirm, LocalReady() ? UiStrings.OnlineNotReady : UiStrings.OnlineReady), new HintItem(PadKey.Reroll, UiStrings.OnlineInvite),
                    new HintItem(HintAction.Back, UiStrings.HintLeave));
            RefreshOnlineButtons(lobby);
        }

        // Buttons for the mouse. The host is always ready: launch, invite, map, visibility, leave. A guest: ready, invite, leave.
        void RefreshOnlineButtons(bool lobby)
        {
            bool show = Current == Page.OnlineLobby && MenuPointer.Active && lobby;
            if (_onlineButtons.Visible != show) _onlineButtons.Show(show);
            if (!show) return;
            var net = Net;
            _onlineButtons.RowStep = 74f;
            _onlineButtons.RowHeight = 62f;
            _onlineButtons.RowFont = 34;
            _onlineButtons.BottomOffset = 1080f - 150f - (net.IsHost ? 5 : 3) * 74f + 12f;
            var labels = net.IsHost
                ? new[] { UiStrings.OnlineLaunch, UiStrings.OnlineInvite, UiStrings.OnlineMap, UiStrings.OnlineVisibilityFormat, UiStrings.HintLeave }
                : new[] { LocalReady() ? UiStrings.OnlineNotReady : UiStrings.OnlineReady, UiStrings.OnlineInvite, UiStrings.HintLeave };
            _onlineButtons.SetRows(labels);
            if (net.IsHost) _onlineButtons.SetValue(2, net.Map);
            if (net.IsHost) _onlineButtons.SetValue(3, net.FriendsOnly ? UiStrings.OnlineFriendsOnly : UiStrings.OnlinePrivate);
            _onlineButtons.ClearFocus();
        }

        void TickOnlineLobby()
        {
            var net = Net;
            net.Tick(Time.unscaledDeltaTime);
            TellDevice();
            if (net.Phase == OnlinePhase.Lost || net.Problem == OnlineProblem.Lost) { Go(OpenOnlineLost); return; }
            if (net.Problem != OnlineProblem.None || net.Phase == OnlinePhase.Idle)
            {
                string text = ProblemText(net.Problem);
                Go(() => OpenOnline(OnCreateRow, text));
                return;
            }
            if (net.Phase != _lastPhase) { _lastPhase = net.Phase; _onlineSig = ""; }
            if (_input.Family != _lobbyFamily) { _lobbyFamily = _input.Family; _onlineSig = ""; }
            RefreshOnlineLobby();
            if (net.Phase != OnlinePhase.Lobby) { if (_input.Back) LeaveOnline(); return; }

            var k = Keyboard.current;
            var pads = Gamepad.all;
            bool ready = _input.Confirm, start = _input.Start, invite = false, leave = _input.Back;
            if (_input.Horizontal != 0) { net.CycleColor(_input.Horizontal); UiCue.Raise(Cue.Move); }
            if (_input.Vertical != 0 && net.IsHost && !MenuPointer.Active) { net.CycleMap(_input.Vertical); UiCue.Raise(Cue.Move); }
            if (k != null) invite |= k.rKey.wasPressedThisFrame;
            for (int i = 0; i < pads.Count; i++) invite |= pads[i].buttonNorth.wasPressedThisFrame;
            if (_input.Family == InputFamily.Mouse || MenuPointer.Active)
            {
                _input.Drive(_onlineButtons);
                ready = false;
                if (_input.Confirm && _input.ClickedByMouse)
                {
                    int row = _onlineButtons.Focus;
                    int last = _onlineButtons.Count - 1;
                    if (row == 0) ready = true;
                    else if (row == last) leave = true;
                    else if (net.IsHost && row == 2) { net.CycleMap(1); UiCue.Raise(Cue.Move); }
                    else if (net.IsHost && row == 3) { net.SetFriendsOnly(!net.FriendsOnly); UiCue.Raise(Cue.Move); }
                    else invite = true;
                }
            }
            if (net.IsHost) { start |= ready; ready = false; } // the host is always ready
            if (leave) { LeaveOnline(); return; }
            if (invite) { net.Invite(); UiCue.Raise(Cue.Confirm); }
            if (ready) { net.SetReady(!LocalReady()); UiCue.Raise(LocalReady() ? Cue.Ready : Cue.Confirm); }
            if (start)
            {
                if (net.IsHost && net.AllReady) { UiCue.Raise(Cue.Launch); net.Start(); }
                else { UiCue.Raise(Cue.Refused); _lobby.SetNote(UiStrings.OnlineNeedTwo); }
            }
        }

        void LeaveOnline()
        {
            UiCue.Raise(Cue.Back);
            Net.Leave();
            _onlineButtons.Show(false);
            Go(() => OpenOnline(OnCreateRow));
        }

        // ---- the lost connection -------------------------------------------------------------------------------------

        void OpenOnlineLost()
        {
            Current = Page.OnlineLost;
            UnhookText();
            MenuPointer.Arm();
            _lobby.Show(false);
            _onlineButtons.Show(false);
            _panel.Show(true);
            PagedPanel();
            _panel.SetTitle(UiStrings.OnlineLostTitle);
            _panel.Decor.HideSeats();
            Net.Leave();
            _panel.SetRows(UiStrings.OnlineLostBack);
            _panel.SetNote("");
            _panel.SetStandardHint(_input.Family);
            _panel.Focus = 0;
        }

        void TickOnlineLost()
        {
            _input.Drive(_panel);
            if (_input.Confirm || _input.Back) { UiCue.Raise(Cue.Back); Go(() => OpenTitle(OnlineRow)); }
        }
    }
}
