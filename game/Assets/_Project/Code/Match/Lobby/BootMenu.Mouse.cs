using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The mouse in the lobby of the title screens. The mouse is the keyboard player's: a click on a free seat joins with the keyboard,
    /// the arrows around the colour name of that player change it, "Retour" leaves. It never joins, moves or readies another device's player.
    /// Two buttons ("Continuer", "Retour") appear while the mouse is the device in use and are hidden for a pad or the keys.
    /// </summary>
    public sealed partial class BootMenu
    {
        const int ContinueButton = 0, BackButton = 1;
        // where the two blades sit: top right, under the hint line, clear of the seats (canvas units: first row at y = 130)
        const float ButtonsX = 1010f, ButtonsBottom = 762f;

        MenuPanel _lobbyButtons;
        InputFamily _lobbyFamily = (InputFamily)(-1);

        /// <summary>The two lobby buttons (tests, tools).</summary>
        public MenuPanel LobbyButtons => _lobbyButtons;

        void BuildLobbyButtons()
        {
            _lobbyButtons = MenuPanel.Create(transform, "LobbyButtons", false, ButtonsBottom, 120);
            _lobbyButtons.RowX = ButtonsX;
            _lobbyButtons.SetRows(UiStrings.HintContinue, UiStrings.MenuBack);
            _lobbyButtons.ClearFocus();
            _lobbyButtons.Show(false);
        }

        void SyncLobbyButtons()
        {
            bool show = Current == Page.Lobby && MenuPointer.Active;
            if (_lobbyButtons.Visible == show) return;
            _lobbyButtons.Show(show);
            if (show) _lobbyButtons.ClearFocus();
        }

        // True when the page changed (the caller stops there). `changed`: the seats need to be redrawn.
        bool TickLobbyMouse(ref bool changed)
        {
            if (!MenuPointer.Active) { _lobby.SetArrowHover(-1, 0); return false; }
            _input.Drive(_lobbyButtons);
            int keySlot = _roster.SlotOf(LobbyRoster.KeyboardDevice);
            var pos = MenuPointer.Position;
            int arrowSlot = _lobby.ArrowAt(pos, out int dir);
            bool mine = arrowSlot >= 0 && arrowSlot == keySlot;
            _lobby.SetArrowHover(mine ? arrowSlot : -1, mine ? dir : 0);
            if (_input.Back || (_input.Confirm && _lobbyButtons.Focus == BackButton))
            {
                if (_input.Back || _input.ClickedByMouse)
                {
                    if (Leave(LobbyRoster.KeyboardDevice)) { changed = true; return false; }
                    if (_input.Back && _roster.Count > 0) return false; // the right button leaves a seat, it never throws away the others
                    UiCue.Raise(Cue.Back);
                    Go(() => OpenTitle(PlayRow));
                    return true;
                }
            }
            if (_input.ClickedByMouse && _lobbyButtons.Focus == ContinueButton)
            {
                if (_roster.Count == 0) { UiCue.Raise(Cue.Refused); return false; }
                UiCue.Raise(Cue.Ready);
                Go(OpenSetup);
                return true;
            }
            if (!MenuPointer.Click || _input.PointerRow >= 0) return false;
            if (mine)
            {
                if (_roster.CycleColor(keySlot, dir)) { changed = true; UiCue.Raise(Cue.Move); }
                return false;
            }
            if (_lobby.SeatAt(pos) >= 0 && _roster.TryJoin(LobbyRoster.KeyboardDevice, out int slot))
            {
                _labels[slot] = UiStrings.KeyboardLabel;
                changed = true;
                UiCue.Raise(Cue.Join);
            }
            return false;
        }
    }
}
