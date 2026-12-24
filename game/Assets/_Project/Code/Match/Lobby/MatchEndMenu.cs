using CanapRena.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CanapRena.Match.Lobby
{
    /// <summary>Under the podium of a match started from the menus: replay, change map, back to the title.</summary>
    public sealed class MatchEndMenu : MonoBehaviour
    {
        const int ReplayRow = 0, MapRow = 1;

        readonly MenuInput _input = new MenuInput();
        MenuPanel _panel;
        bool _left;

        public MenuPanel Panel => _panel;

        public static MatchEndMenu Create(Transform parent)
        {
            var go = new GameObject("MatchEndMenu");
            go.transform.SetParent(parent, false);
            var menu = go.AddComponent<MatchEndMenu>();
            menu._panel = MenuPanel.Create(go.transform, "Panel", false, UiStyle.EndMenuBottom);
            menu._panel.SetRows(UiStrings.EndReplay, UiStrings.EndChangeMap, UiStrings.EndTitle);
            MenuPointer.Arm();
            return menu;
        }

        void OnDestroy() => MenuPointer.ApplyCursor(false);

        void Update()
        {
            _input.Read();
            MenuPointer.ApplyCursor(true);
            if (_left) return;
            _input.Drive(_panel);
            if (_input.Vertical != 0) { _panel.Focus += _input.Vertical; UiCue.Raise(Cue.Move); }
            if (!_input.Confirm) return;
            _left = true;
            UiCue.Raise(_panel.Focus == ReplayRow ? Cue.Launch : Cue.Confirm);
            _panel.Hit();
            if (_panel.Focus == ReplayRow)
            {
                string scene = SceneManager.GetActiveScene().name;
                ScreenCut.Run(() => SceneManager.LoadScene(scene));
                return;
            }
            MenuSession.ReturnTo = _panel.Focus == MapRow ? MenuSession.Entry.Setup : MenuSession.Entry.Title;
            ScreenCut.Run(() => SceneManager.LoadScene(MenuSession.BootScene));
        }
    }
}
