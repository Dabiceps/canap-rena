using CanapRena.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// In-match pause (Start / Escape): resume, options, quit to the title. Ticked by the match host, which reads no game
    /// input while <see cref="Tick"/> returns true. Time stops through Time.timeScale (the simulation runs in FixedUpdate).
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        const int ResumeRow = 0, OptionsRow = 1, QuitRow = 2;

        readonly MenuInput _input = new MenuInput();
        MenuPanel _panel;
        OptionsMenu _optionsMenu;
        bool _options, _byOther, _heard;
        int _first; // the first row shown: 1 when only somebody else may resume

        public bool Paused { get; private set; }
        /// <summary>Online: the pause is asked to everybody, who stops the time (null = the time stops here).</summary>
        public System.Action<bool> Asked { get; set; }
        public MenuPanel Panel => _panel;

        public static PauseMenu Create(Transform parent)
        {
            var go = new GameObject("PauseMenu");
            go.transform.SetParent(parent, false);
            var menu = go.AddComponent<PauseMenu>();
            menu._panel = MenuPanel.Create(go.transform, "Panel", true, float.NaN, 140);
            menu._panel.Show(false);
            menu._optionsMenu = new OptionsMenu(menu._panel);
            return menu;
        }

        /// <param name="allowed">False outside a running match (end screen).</param>
        /// <returns>True while paused, and on the frame it closes (that press must not reach the game).</returns>
        public bool Tick(bool allowed)
        {
            _input.Read();
            MenuPointer.ApplyCursor(Paused);
            if (Paused) _panel.SetFamily(_input.Family);
            if (Asked != null && FollowOthers()) return true;
            var k = Keyboard.current;
            bool toggle = _input.Start || (k != null && k.escapeKey.wasPressedThisFrame);
            if (!Paused)
            {
                if (!allowed || !toggle) return false;
                Open(false);
                SetTime(false);
                return true;
            }
            if (_options)
            {
                if (_optionsMenu.Tick(_input)) OpenRoot(OptionsRow);
                return true;
            }
            if (!ScreenCut.Busy) _input.Drive(_panel);
            if ((toggle || _input.Back) && _first > ResumeRow) { UiCue.Raise(Cue.Refused); return true; }
            if (toggle || _input.Back) { UiCue.Raise(Cue.Back); Resume(); return true; }
            if (ScreenCut.Busy) return true;
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (!_input.Confirm) return true;
            int row = _panel.Focus + _first;
            UiCue.Raise(row == ResumeRow ? Cue.Back : Cue.Confirm);
            if (row == ResumeRow) Resume();
            else if (row == OptionsRow) { _options = true; _optionsMenu.Open(); _panel.SetStandardHint(_input.Family); }
            else if (row == QuitRow)
            {
                _panel.Hit();
                MenuSession.ReturnTo = MenuSession.Entry.Title;
                ScreenCut.Run(() =>
                {
                    Resume();
                    SceneManager.LoadScene(MenuSession.BootScene);
                });
            }
            return true;
        }

        void Open(bool byOther)
        {
            Paused = true;
            _byOther = byOther;
            _heard = false;
            MenuPointer.Arm();
            _panel.Show(true);
            OpenRoot(ResumeRow);
            UiCue.Raise(Cue.Pause);
        }

        // Online, the pause of one is the pause of all: it opens and closes here too. True = this frame is taken.
        bool FollowOthers()
        {
            var net = OnlineServices.Current;
            if (net.Phase != OnlinePhase.Playing) return false;
            bool byOther = net.Paused && !net.PausedHere;
            if (byOther && (!Paused || !_byOther)) { Open(true); return true; }
            if (!Paused) return false;
            if (net.Paused) _heard = true;
            else if (_heard || _byOther) { Close(); return true; } // somebody else resumed
            if (!_options && _first != FirstRow()) OpenRoot(ResumeRow); // the host left: it may be up to us now
            return false;
        }

        int FirstRow() => _byOther && !OnlineServices.Current.CanResume ? OptionsRow : ResumeRow;

        void OpenRoot(int row)
        {
            _options = false;
            _first = FirstRow();
            _panel.RowX = 150f;
            _panel.RowTop = 300f;
            _panel.RowStep = 112f;
            _panel.RowHeight = 80f;
            _panel.SetTitle(UiStrings.PauseTitle);
            _panel.SetNote(_byOther ? string.Format(UiStrings.OnlinePausedFormat, OnlineServices.Current.PausedBy) : "");
            if (_first == ResumeRow)
            {
                _panel.SetRows(UiStrings.PauseResume, UiStrings.MenuOptions, UiStrings.PauseQuit);
                _panel.SetHint(_input.Family, new HintItem(HintAction.Confirm, UiStrings.HintConfirm), new HintItem(HintAction.Pause, UiStrings.PauseResume));
            }
            else
            {
                _panel.SetRows(UiStrings.MenuOptions, UiStrings.PauseQuit);
                _panel.SetHint(_input.Family, new HintItem(HintAction.Confirm, UiStrings.HintConfirm));
            }
            _panel.Focus = Mathf.Max(0, row - _first);
        }

        void Resume()
        {
            Close();
            SetTime(true);
        }

        void Close()
        {
            Paused = _byOther = _options = false;
            _panel.Show(false);
        }

        void SetTime(bool runs)
        {
            if (Asked != null) Asked(!runs);
            else Time.timeScale = runs ? 1f : 0f;
        }

        void OnDestroy()
        {
            MenuPointer.ApplyCursor(false);
            if (Paused) Time.timeScale = 1f;
        }
    }
}
