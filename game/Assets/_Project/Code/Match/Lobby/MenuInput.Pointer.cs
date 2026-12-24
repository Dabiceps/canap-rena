using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// The mouse side of <see cref="MenuInput"/>: one call turns what the mouse does over a <see cref="MenuPanel"/> into the same actions
    /// the keyboard and the pads give. Hovering moves the one selection, a click confirms, the right button goes back, the wheel scrolls a
    /// page that does not fit, a slider is dragged. Every menu (and the online menu to come) calls <see cref="Drive"/> once after
    /// <see cref="Read"/> and then reads Confirm / Back / Vertical as before.
    /// </summary>
    public sealed partial class MenuInput
    {
        const float WheelStep = 74f;

        int _drag = -1;

        /// <summary>Which way a mouse click steps a "&lt; value &gt;" row: -1 on its left arrow, +1 anywhere else (and for every other device).</summary>
        public int ConfirmStep { get; private set; } = 1;
        /// <summary>The click of this frame, from the mouse in use (a menu with no rows, such as the title screen, still reads it).</summary>
        public bool Click => MenuPointer.Click;
        /// <summary>Confirm came from the mouse (a slider then takes the click as a position, not as one more step).</summary>
        public bool ClickedByMouse { get; private set; }
        /// <summary>The row under the mouse, -1 when none.</summary>
        public int PointerRow { get; private set; } = -1;
        /// <summary>While a slider is dragged: its row and where the mouse is along it (0..1); -1 otherwise.</summary>
        public int SlideRow { get; private set; } = -1;
        public float Slide { get; private set; } = -1f;

        /// <summary>Applies the mouse to <paramref name="panel"/>: hover moves its focus, a click confirms, the right button goes back.</summary>
        public void Drive(MenuPanel panel)
        {
            ConfirmStep = 1;
            ClickedByMouse = false;
            PointerRow = SlideRow = -1;
            Slide = -1f;
            if (!MenuPointer.Active) _drag = -1;
            if (panel == null || !panel.Visible || !MenuPointer.Active) return;
            var pos = MenuPointer.Position;
            int row = panel.RowAt(pos, panel.Focus);
            PointerRow = row;
            if (MenuPointer.Moved && row >= 0 && row != panel.Focus)
            {
                panel.Focus = row;
                UiCue.Raise(Cue.Move);
            }
            if (MenuPointer.Scroll != 0f) panel.ScrollBy(-MenuPointer.Scroll * WheelStep);
            if (MenuPointer.Pressed || MenuPointer.RightPressed) MenuPointer.Consume(); // this press belongs to the menu, used or not
            if (MenuPointer.RightClick) Back = true;
            if (MenuPointer.Click && row >= 0)
            {
                panel.Focus = row;
                if (panel.IsSlider(row)) { if (panel.OnTrack(row, pos)) _drag = row; }
                else
                {
                    Confirm = true;
                    ClickedByMouse = true;
                    ConfirmStep = panel.ClickStep(row, pos);
                }
            }
            if (_drag < 0) return;
            if (!MenuPointer.Held) { _drag = -1; return; }
            SlideRow = _drag;
            Slide = panel.SliderFraction(_drag, pos);
        }
    }
}
