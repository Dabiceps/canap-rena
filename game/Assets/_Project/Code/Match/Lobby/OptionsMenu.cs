using CanapRena.Core;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// Volume, camera shake, camera rotation, reduced flashes, fullscreen and the vibration of each player: shared by the title and
    /// the pause menus (it drives the panel it is given). Saved on leaving.
    /// </summary>
    public sealed class OptionsMenu
    {
        const int VolumeRow = 0, ShakeRow = 1, RotationRow = 2, FlashRow = 3, FullscreenRow = 4, RumbleRow = 5, BackRow = 6, MusicRow = 7;
        const float RumbleStep = 0.25f;

        readonly MenuPanel _panel;
        bool _rumblePage;
        // The music line sits under the volume, only when there is music: the other rows keep their number, shifted on screen.
        static int Extra => GameOptions.HasMusic ? 1 : 0;
        static int ScreenRow(int row) => row == MusicRow ? 1 : row == VolumeRow ? 0 : row + Extra;
        int FocusedRow => _panel.Focus == 0 ? VolumeRow : _panel.Focus == 1 && Extra == 1 ? MusicRow : _panel.Focus - Extra;

        public OptionsMenu(MenuPanel panel) { _panel = panel; }

        public bool OnRumblePage => _rumblePage;

        public void Open()
        {
            _rumblePage = false;
            _panel.RowTop = 214f;
            _panel.RowStep = Extra == 1 ? 84f : 94f;
            _panel.RowHeight = Extra == 1 ? 74f : 80f;
            _panel.SetTitle(UiStrings.OptionsTitle);
            var rows = new System.Collections.Generic.List<string> { UiStrings.OptionVolume, UiStrings.OptionShake, UiStrings.OptionRotation, UiStrings.OptionReducedFlashes, UiStrings.OptionFullscreen, UiStrings.OptionRumble, UiStrings.MenuBack };
            if (Extra == 1) rows.Insert(1, UiStrings.OptionMusic);
            _panel.SetRows(rows.ToArray());
            _panel.Focus = 0;
            Refresh();
        }

        void OpenRumble()
        {
            _rumblePage = true;
            _panel.SetTitle(UiStrings.RumbleTitle);
            _panel.SetRows(PlayerPalette.Name(0), PlayerPalette.Name(1), PlayerPalette.Name(2), PlayerPalette.Name(3), UiStrings.MenuBack);
            _panel.Focus = 0;
            RefreshRumble();
        }

        /// <summary>Applies this frame's input; true when the player leaves the options.</summary>
        public bool Tick(MenuInput input)
        {
            input.Drive(_panel);
            if (input.Vertical != 0) { _panel.Focus += input.Vertical; UiCue.Raise(Cue.Move); }
            if (input.SlideRow >= 0 && TickSlide(input)) return false;
            if (_rumblePage) return TickRumble(input);
            if (input.Back || (input.Confirm && FocusedRow == BackRow))
            {
                GameOptions.Save();
                UiCue.Raise(Cue.Back);
                return true;
            }
            if (input.Confirm && FocusedRow == RumbleRow) { UiCue.Raise(Cue.Confirm); OpenRumble(); return false; }
            int step = input.Horizontal != 0 ? input.Horizontal : input.Confirm ? input.ConfirmStep : 0;
            if (step == 0) return false;
            switch (FocusedRow)
            {
                case VolumeRow:
                    // A cycles back to 0 after 100 %, left/right stop at the ends.
                    bool wrap = input.Horizontal == 0 && !input.ClickedByMouse && GameOptions.Volume > 0.95f;
                    GameOptions.Volume = wrap ? 0f : GameOptions.Volume + step * GameOptions.VolumeStep;
                    break;
                case MusicRow:
                    GameOptions.MusicVolume = input.Horizontal == 0 && !input.ClickedByMouse && GameOptions.MusicVolume > 0.95f ? 0f : GameOptions.MusicVolume + step * GameOptions.VolumeStep;
                    break;
                case ShakeRow: GameOptions.CameraShake = !GameOptions.CameraShake; break;
                case RotationRow: GameOptions.CameraRotation = !GameOptions.CameraRotation; break;
                case FlashRow: GameOptions.ReducedFlashes = !GameOptions.ReducedFlashes; break;
                case FullscreenRow: GameOptions.Fullscreen = !GameOptions.Fullscreen; break;
                default: return false;
            }
            _panel.Hit();
            UiCue.Raise(Cue.Move);
            Refresh();
            return false;
        }

        bool TickRumble(MenuInput input)
        {
            if (input.Back || (input.Confirm && _panel.Focus == 4))
            {
                UiCue.Raise(Cue.Back);
                Open();
                _panel.Focus = ScreenRow(RumbleRow);
                return false;
            }
            if (input.SlideRow >= 0 && TickSlide(input)) return false;
            int step = input.Horizontal != 0 ? input.Horizontal : input.Confirm ? input.ConfirmStep : 0;
            int p = _panel.Focus;
            if (step == 0 || p > 3) return false;
            float v = GameOptions.RumbleScale(p);
            bool wrap = input.Horizontal == 0 && !input.ClickedByMouse && v > 0.95f;
            GameOptions.SetRumbleScale(p, wrap ? 0f : Mathf.Round((v + step * RumbleStep) / RumbleStep) * RumbleStep);
            _panel.Hit();
            UiCue.Raise(Cue.Move);
            RefreshRumble();
            return false;
        }

        // A slider dragged with the mouse: the value follows the pointer along the track (volumes by whole steps, vibrations by quarters).
        // The cue sounds when the value moves to another step, not on every frame of the drag.
        bool TickSlide(MenuInput input)
        {
            int row = input.SlideRow;
            if (_rumblePage)
            {
                if (row > 3) return false;
                float v = Snap(input.Slide, RumbleStep);
                if (Mathf.Approximately(v, GameOptions.RumbleScale(row))) return true;
                GameOptions.SetRumbleScale(row, v);
                UiCue.Raise(Cue.Move);
                RefreshRumble();
                return true;
            }
            int logical = row == 0 ? VolumeRow : row == 1 && Extra == 1 ? MusicRow : row - Extra;
            if (logical != VolumeRow && logical != MusicRow) return false;
            float value = Snap(input.Slide, GameOptions.VolumeStep);
            float now = logical == VolumeRow ? GameOptions.Volume : GameOptions.MusicVolume;
            if (Mathf.Approximately(value, now)) return true;
            if (logical == VolumeRow) GameOptions.Volume = value; else GameOptions.MusicVolume = value;
            UiCue.Raise(Cue.Move);
            Refresh();
            return true;
        }

        static float Snap(float fraction, float step) => Mathf.Clamp01(Mathf.Round(fraction / step) * step);

        void Refresh()
        {
            _panel.SetValue(ScreenRow(VolumeRow), Percent(GameOptions.Volume));
            _panel.SetSlider(ScreenRow(VolumeRow), GameOptions.Volume);
            if (Extra == 1) { _panel.SetValue(ScreenRow(MusicRow), Percent(GameOptions.MusicVolume)); _panel.SetSlider(ScreenRow(MusicRow), GameOptions.MusicVolume); }
            _panel.SetValue(ScreenRow(ShakeRow), YesNo(GameOptions.CameraShake));
            _panel.SetValue(ScreenRow(RotationRow), YesNo(GameOptions.CameraRotation));
            _panel.SetValue(ScreenRow(FlashRow), YesNo(GameOptions.ReducedFlashes));
            _panel.SetValue(ScreenRow(FullscreenRow), YesNo(GameOptions.Fullscreen));
        }

        void RefreshRumble()
        {
            for (int p = 0; p < 4; p++) { _panel.SetValue(p, Percent(GameOptions.RumbleScale(p))); _panel.SetSlider(p, GameOptions.RumbleScale(p)); }
        }

        static string Percent(float v) => string.Format(UiStrings.PercentFormat, Mathf.RoundToInt(v * 100f));
        static string YesNo(bool v) => v ? UiStrings.Yes : UiStrings.No;
    }
}
