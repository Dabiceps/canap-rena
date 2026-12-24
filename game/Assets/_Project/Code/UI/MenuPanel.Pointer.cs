using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// What a mouse needs from a menu page: which row is under a point, which side of its value was hit, a slider to drag, a page that
    /// scrolls when it does not fit. Geometry only (the device is read elsewhere, by MenuInput): the rows stay the one and only selection.
    /// </summary>
    public sealed partial class MenuPanel
    {
        const float HoverKeep = 10f, HiltReach = 118f, TailReach = 44f, TrackGrab = 34f, SliderH = 6f, ArrowZone = 56f;
        const float BottomRoom = 124f; // the hint line stays under the last row

        float _scroll;

        public Canvas PanelCanvas => _canvas;

        // ---- the row under the mouse ------------------------------------------------------------------------------------

        /// <summary>
        /// The row under a screen point, -1 for none. The target is wider than the blade (the hilt on its left, a margin on its right) and
        /// as tall as the step between two rows, so there is no dead strip between them; the row that already has the focus is kept a little
        /// longer, so a mouse that trembles on the border between two rows never makes the selection flicker.
        /// </summary>
        public int RowAt(Vector2 screen, int keep = -1)
        {
            if (!Visible || _canvas == null) return -1;
            if (keep >= 0 && keep < _rows.Count && Band(keep, HoverKeep).Contains(screen)) return keep;
            for (int i = 0; i < _rows.Count; i++)
                if (Band(i, 0f).Contains(screen)) return i;
            return -1;
        }

        Rect Band(int i, float grow)
        {
            var row = _rows[i];
            if (row.Scrolled) return new Rect(-1e6f, -1e6f, 0f, 0f);
            float s = UiPointer.Scale(_canvas);
            var r = UiPointer.ScreenRect(row.Rt, _canvas);
            float gap = Mathf.Max(0f, _usedStep - _usedHeight) * s * 0.5f + 1f; // +1 px: no seam between two rows
            float g = grow * s;
            return Rect.MinMaxRect(r.xMin - HiltReach * s - g, r.yMin - gap - g, r.xMax + TailReach * s + g, r.yMax + gap + g);
        }

        /// <summary>A row of the page, for tests and tools: its centre in screen pixels.</summary>
        public Vector2 RowCentre(int row) => UiPointer.CentreOf(_rows[row].Rt, _canvas);

        /// <summary>Which way a click on a row with a "&lt; value &gt;" steps: the left arrow goes back, anywhere else goes on.</summary>
        public int ClickStep(int row, Vector2 screen)
        {
            if (row < 0 || row >= _rows.Count || _rows[row].Raw.Length == 0 || _rows[row].Slider >= 0f) return 1;
            var r = _rows[row];
            float s = UiPointer.Scale(_canvas);
            var rect = UiPointer.ScreenRect(r.Rt, _canvas);
            float right = rect.xMax - TipPad * s;
            float left = right - r.Value.preferredWidth * s;
            return screen.x >= left - 40f * s && screen.x < left + ArrowZone * s ? -1 : 1; // the "<" and a little around it
        }

        /// <summary>Screen position of a point on the track of a slider row, 0..1 (tests, tools).</summary>
        public Vector2 TrackPoint(int row, float fraction)
        {
            var r = _rows[row];
            float s = UiPointer.Scale(_canvas);
            var rect = UiPointer.ScreenRect(r.Rt, _canvas);
            return new Vector2(rect.xMin + (TrackLeft(r) + (TrackRight(r) - TrackLeft(r)) * fraction) * s, rect.center.y);
        }

        /// <summary>Screen position of the left arrow (-1) or of the middle of the row (+1) of a "&lt; value &gt;" row (tests, tools).</summary>
        public Vector2 ValuePoint(int row, int dir)
        {
            var r = _rows[row];
            float s = UiPointer.Scale(_canvas);
            var rect = UiPointer.ScreenRect(r.Rt, _canvas);
            if (dir > 0) return rect.center;
            float left = rect.xMax - TipPad * s - r.Value.preferredWidth * s;
            return new Vector2(left + 30f * s, rect.center.y);
        }

        // ---- sliders ----------------------------------------------------------------------------------------------------

        /// <summary>Draws a thin track on a row, filled up to <paramref name="fraction"/> (0..1); a negative value removes it.</summary>
        public void SetSlider(int row, float fraction)
        {
            if (row < 0 || row >= _rows.Count) return;
            var r = _rows[row];
            r.Slider = fraction < 0f ? -1f : Mathf.Clamp01(fraction);
            bool on = r.Slider >= 0f;
            r.Track.gameObject.SetActive(on);
            r.Fill.gameObject.SetActive(on);
            PlaceTrack(r);
            PaintSlider(r, row == _focus);
        }

        public bool IsSlider(int row) => row >= 0 && row < _rows.Count && _rows[row].Slider >= 0f;

        float TrackLeft(Row r) => LabelPad + r.Label.preferredWidth + 56f;
        float TrackRight(Row r) => Mathf.Max(TrackLeft(r) + 140f, r.Width - TipPad - 250f);

        void PlaceTrack(Row r)
        {
            if (r.Track == null) return;
            float x0 = TrackLeft(r), w = TrackRight(r) - x0;
            float y = RowHeight * 0.5f - SliderH * 0.5f;
            Place(r.Track.rectTransform, x0, y, w, SliderH);
            Place(r.Fill.rectTransform, x0, y, w * Mathf.Max(0f, r.Slider), SliderH);
        }

        void PaintSlider(Row r, bool on)
        {
            if (r.Track == null || r.Slider < 0f) return;
            var ink = on ? UiStyle.Ink : UiStyle.Bone;
            r.Track.color = new Color(ink.r, ink.g, ink.b, 0.28f);
            r.Fill.color = ink;
            Place(r.Fill.rectTransform, TrackLeft(r), RowHeight * 0.5f - SliderH * 0.5f, (TrackRight(r) - TrackLeft(r)) * r.Slider, SliderH);
        }

        /// <summary>True when the point is on the track of a slider row (a little around it), where a press starts a drag.</summary>
        public bool OnTrack(int row, Vector2 screen)
        {
            if (!IsSlider(row)) return false;
            var r = _rows[row];
            float s = UiPointer.Scale(_canvas);
            var rect = UiPointer.ScreenRect(r.Rt, _canvas);
            return screen.x >= rect.xMin + (TrackLeft(r) - TrackGrab) * s && screen.x <= rect.xMin + (TrackRight(r) + TrackGrab) * s;
        }

        /// <summary>Where along the track of a slider row the point is, 0..1 (also off the row: a drag goes on while the button is held).</summary>
        public float SliderFraction(int row, Vector2 screen)
        {
            var r = _rows[row];
            float s = UiPointer.Scale(_canvas);
            var rect = UiPointer.ScreenRect(r.Rt, _canvas);
            float x0 = rect.xMin + TrackLeft(r) * s, x1 = rect.xMin + TrackRight(r) * s;
            return Mathf.Clamp01((screen.x - x0) / Mathf.Max(1f, x1 - x0));
        }

        // ---- no selection (a page whose rows are only for the mouse) ------------------------------------------------------

        /// <summary>No row selected: for a column of buttons that the keyboard and the pads never use.</summary>
        public void ClearFocus()
        {
            _focus = -1;
            Paint();
        }

        // ---- scroll -----------------------------------------------------------------------------------------------------

        float CanvasHeight => _root != null ? _root.rect.height : 0f;

        /// <summary>How far the page can scroll, in canvas units: 0 while every row fits above the hint line.</summary>
        public float ScrollRange
        {
            get
            {
                float h = CanvasHeight;
                if (h < 100f || _layout == Layout.Bottom || _rows.Count == 0) return 0f;
                float last = _rows[_rows.Count - 1].Top + _usedHeight;
                return Mathf.Max(0f, last - (h - BottomRoom));
            }
        }

        public float Scroll => _scroll;

        /// <summary>Scrolls by a number of canvas units (positive = the page moves up), within what is hidden.</summary>
        public void ScrollBy(float units)
        {
            SetScroll(_scroll + units);
        }

        void SetScroll(float value)
        {
            float range = ScrollRange;
            _scroll = Mathf.Clamp(value, 0f, range);
            _rowsRoot.anchoredPosition = new Vector2(0f, _scroll);
        }

        // The focused row is always on screen: a keyboard or a pad moving down a page that is too short for the window scrolls it.
        void EnsureVisible(int row)
        {
            if (row < 0 || row >= _rows.Count) return;
            float range = ScrollRange;
            if (range <= 0f) { if (_scroll != 0f) SetScroll(0f); return; }
            float limit = CanvasHeight - BottomRoom;
            var r = _rows[row];
            float bottom = r.Top + _usedHeight - _scroll;
            if (bottom > limit) SetScroll(r.Top + _usedHeight - limit);
            else if (r.Top - _scroll < RowTop) SetScroll(r.Top - RowTop);
        }

        // The hint line follows the bottom of a window that is shorter than the 1080p layout, and a window that got shorter re-fits the scroll.
        float _fitHeight = -1f;

        void FitToWindow()
        {
            float h = CanvasHeight;
            if (h < 100f || Mathf.Approximately(h, _fitHeight)) return;
            _fitHeight = h;
            if (_hint != null && _layout != Layout.Bottom)
            {
                var rt = (RectTransform)_hint.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -Mathf.Min(1000f, h - 56f));
            }
            SetScroll(_scroll);
            EnsureVisible(_focus);
        }
    }
}
