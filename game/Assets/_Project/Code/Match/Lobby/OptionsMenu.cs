using CanapRena.Core;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>Volume, camera shake, camera rotation, fullscreen: shared by the title and the pause menus. Saved on leaving.</summary>
    public static class OptionsMenu
    {
        const int VolumeRow = 0, ShakeRow = 1, RotationRow = 2, FullscreenRow = 3, BackRow = 4;

        public static void Open(MenuPanel panel)
        {
            panel.SetTitle(UiStrings.OptionsTitle);
            panel.SetRows(UiStrings.OptionVolume, UiStrings.OptionShake, UiStrings.OptionRotation, UiStrings.OptionFullscreen, UiStrings.MenuBack);
            panel.SetHint(UiStrings.MenuHint);
            panel.Focus = 0;
            Refresh(panel);
        }

        /// <summary>Applies this frame's input; true when the player leaves the options.</summary>
        public static bool Tick(MenuPanel panel, MenuInput input)
        {
            if (input.Vertical != 0) panel.Focus += input.Vertical;
            if (input.Back || (input.Confirm && panel.Focus == BackRow))
            {
                GameOptions.Save();
                return true;
            }
            int step = input.Horizontal != 0 ? input.Horizontal : input.Confirm ? 1 : 0;
            if (step == 0) return false;
            switch (panel.Focus)
            {
                case VolumeRow:
                    // A cycles back to 0 after 100 %, left/right stop at the ends.
                    bool wrap = input.Horizontal == 0 && GameOptions.Volume > 0.95f;
                    GameOptions.Volume = wrap ? 0f : GameOptions.Volume + step * GameOptions.VolumeStep;
                    break;
                case ShakeRow: GameOptions.CameraShake = !GameOptions.CameraShake; break;
                case RotationRow: GameOptions.CameraRotation = !GameOptions.CameraRotation; break;
                case FullscreenRow: GameOptions.Fullscreen = !GameOptions.Fullscreen; break;
            }
            Refresh(panel);
            return false;
        }

        static void Refresh(MenuPanel panel)
        {
            panel.SetValue(VolumeRow, Choice(string.Format(UiStrings.PercentFormat, Mathf.RoundToInt(GameOptions.Volume * 100f))));
            panel.SetValue(ShakeRow, Choice(GameOptions.CameraShake ? UiStrings.Yes : UiStrings.No));
            panel.SetValue(RotationRow, Choice(GameOptions.CameraRotation ? UiStrings.Yes : UiStrings.No));
            panel.SetValue(FullscreenRow, Choice(GameOptions.Fullscreen ? UiStrings.Yes : UiStrings.No));
        }

        static string Choice(string value) => string.Format(UiStrings.ValueFormat, value);
    }
}
