using System.Collections.Generic;
using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// Generic menu in the "La lame" style: a title at the top left, a column of rows, a line of key hints. The selected row is
    /// shown by a blade drawn left to right, with a hilt in the player colour sticking out on its left. Shows state only: the caller
    /// reads the devices and moves <see cref="Focus"/>. All looks come from <see cref="UiStyle"/>. No mouse needed.
    /// </summary>
    public sealed partial class MenuPanel : MonoBehaviour
    {
        public enum Layout { Page, Pause, Bottom }

        sealed class Row
        {
            public RectTransform Rt;
            public Image Blade, Guard, Track, Fill;
            public float Slider = -1f, Top;
            public bool Scrolled; // pushed out of the page by a scroll: not drawn, not clickable
            public Text Label, Value;
            public CanvasGroup Group;
            public string Raw = "";
            public float Reveal, Hit = -1f, Width;
        }

        const float GuardOffset = 128f, ValueRowWidth = 900f, LabelPad = 34f, TipPad = 104f, SlideIn = 46f;

        readonly List<Row> _rows = new List<Row>();
        RectTransform _root, _rowsRoot;
        MenuDecor _decor;
        Text _title, _note;
        HintBar _hint;
        Layout _layout;
        int _focus;
        float _bottom = float.NaN, _openTime, _usedStep, _usedHeight;
        Canvas _canvas;
        HintItem[] _hintItems;
        InputFamily _family;
        Color _hiltColor = PlayerPalette.Get(0);

        /// <summary>X of the left edge of the blades (the hilt sticks out to the left of it).</summary>
        public float RowX { get; set; } = 196f;
        /// <summary>Y of the first row from the top of the 1080p canvas.</summary>
        public float RowTop { get; set; } = 250f;
        /// <summary>Bottom layout: how far above the bottom edge the column ends (set before SetRows).</summary>
        public float BottomOffset { get => _bottom; set => _bottom = value; }
        /// <summary>Bottom layout: width of the blades.</summary>
        public float BottomWidth { get; set; } = ValueRowWidth - 80f;
        public float RowStep { get; set; } = UiStyle.MenuRowStep;
        public float RowHeight { get; set; } = UiStyle.MenuRowHeight;
        public int RowFont { get; set; } = UiStyle.SizeMenuRow;

        /// <param name="dim">Pause look: the game stays visible behind, the menu sits on a night slab.</param>
        /// <param name="bottomOffset">NaN = page at the top left; otherwise a short column at the bottom, that far above the bottom edge.</param>
        public static MenuPanel Create(Transform parent, string name, bool dim = false, float bottomOffset = float.NaN, int sortingOrder = 130)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var panel = go.AddComponent<MenuPanel>();
            panel._bottom = bottomOffset;
            panel._layout = !float.IsNaN(bottomOffset) ? Layout.Bottom : dim ? Layout.Pause : Layout.Page;
            panel.Build(sortingOrder);
            return panel;
        }

        public int Focus
        {
            get => _focus;
            set
            {
                if (_rows.Count == 0) return;
                _focus = (value % _rows.Count + _rows.Count) % _rows.Count;
                EnsureVisible(_focus);
                Paint();
            }
        }

        public int Count => _rows.Count;
        /// <summary>Full-screen rect for decorations that belong to the page (logo, intro line).</summary>
        public RectTransform Root => _root;
        public bool Visible => _root.gameObject.activeSelf;
        public string ValueOf(int row) => _rows[row].Raw;
        public string LabelOf(int row) => _rows[row].Label.text;
        public string Title => _title.text;
        public string HintText => _hint == null ? "" : _hint.Plain;
        public string Note => _note.text;

        public void Show(bool visible)
        {
            _root.gameObject.SetActive(visible);
            if (visible) _openTime = 0f;
        }

        public void SetTitle(string title) => _title.text = title ?? "";

        /// <summary>One line of message under the rows (for example why "Lancer" does nothing).</summary>
        public void SetNote(string note) => _note.text = note ?? "";

        public void SetHint(InputFamily family, params HintItem[] items)
        {
            _family = family;
            _hintItems = items;
            if (_hint != null) _hint.Set(family, items);
        }

        /// <summary>The standard line: confirm and back.</summary>
        public void SetStandardHint(InputFamily family) => SetHint(family, new HintItem(HintAction.Confirm, UiStrings.HintConfirm), new HintItem(HintAction.Back, UiStrings.HintBack));

        /// <summary>The keys follow the device in use.</summary>
        public void SetFamily(InputFamily family)
        {
            if (family == _family || _hintItems == null) return;
            SetHint(family, _hintItems);
        }

        /// <summary>The player whose colour the hilt takes (the one who opened the menu).</summary>
        public void SetHiltPlayer(int player)
        {
            _hiltColor = PlayerPalette.Get(player);
            for (int i = 0; i < _rows.Count; i++) _rows[i].Guard.sprite = UiShapes.Guard(Mathf.RoundToInt(RowHeight), _hiltColor);
        }

        /// <summary>One shot: the next SetRows reveals its rows after this many seconds.</summary>
        public float OpenDelay;

        public void SetRows(params string[] labels)
        {
            PlaceChrome();
            for (int i = 0; i < _rows.Count; i++) DestroyImmediate(_rows[i].Rt.gameObject);
            _rows.Clear();
            float top = RowTop;
            float step = RowStep;
            if (_layout == Layout.Bottom) top = ReferenceHeight - _bottom - labels.Length * step + (step - RowHeight);
            for (int i = 0; i < labels.Length; i++)
            {
                var row = new Row();
                var go = new GameObject("Row" + i, typeof(RectTransform), typeof(CanvasGroup));
                go.transform.SetParent(_rowsRoot, false);
                row.Rt = (RectTransform)go.transform;
                row.Rt.anchorMin = row.Rt.anchorMax = new Vector2(0f, 1f);
                row.Rt.pivot = new Vector2(0f, 1f);
                row.Group = go.GetComponent<CanvasGroup>();
                row.Blade = MakeImage(row.Rt, "Blade");
                row.Blade.type = Image.Type.Filled;
                row.Blade.fillMethod = Image.FillMethod.Horizontal;
                row.Blade.fillAmount = 0f;
                row.Guard = MakeImage(row.Rt, "Hilt");
                row.Guard.sprite = UiShapes.Guard(Mathf.RoundToInt(RowHeight), _hiltColor);
                var g = row.Guard.rectTransform;
                g.anchorMin = g.anchorMax = g.pivot = new Vector2(0f, 1f);
                g.sizeDelta = new Vector2(row.Guard.sprite.rect.width, row.Guard.sprite.rect.height);
                row.Label = MakeText(row.Rt, "Label", RowFont, TextAnchor.MiddleLeft);
                row.Value = MakeText(row.Rt, "Value", UiStyle.SizeMenuValue, TextAnchor.MiddleRight);
                row.Track = MakeImage(row.Rt, "Track");
                row.Fill = MakeImage(row.Rt, "Fill");
                row.Track.gameObject.SetActive(false);
                row.Fill.gameObject.SetActive(false);
                row.Label.text = labels[i];
                row.Top = top + i * step;
                row.Rt.anchoredPosition = new Vector2(RowX, -row.Top);
                Resize(row);
                _rows.Add(row);
            }
            _usedStep = step;
            _usedHeight = RowHeight;
            _scroll = 0f;
            _focus = Mathf.Clamp(_focus, 0, Mathf.Max(0, _rows.Count - 1));
            _openTime = -OpenDelay; // rows appear after this wait (the logo is still climbing); never blocks input
            OpenDelay = 0f;
            Paint();
            Animate(0f, true);
            if (_layout == Layout.Page) _note.rectTransform.anchoredPosition = new Vector2(LeftX, -(top + labels.Length * step + 8f));
        }

        /// <summary>X of the title, note and hint: follows the rows so the whole page can sit in the middle of the screen.</summary>
        float LeftX => _layout == Layout.Page ? RowX - 54f : 96f;

        /// <summary>The floor, the rings and the heroes behind the page (null for the bottom column, which has none).</summary>
        public MenuDecor Decor => _decor;

        void PlaceChrome()
        {
            var t = _title.rectTransform;
            t.anchoredPosition = new Vector2(LeftX, t.anchoredPosition.y);
            var n = _note.rectTransform;
            n.anchoredPosition = new Vector2(LeftX, n.anchoredPosition.y);
            if (_hint != null)
            {
                var h = (RectTransform)_hint.transform;
                h.anchoredPosition = new Vector2(LeftX, h.anchoredPosition.y);
            }
        }

        public void SetValue(int row, string value)
        {
            if (row < 0 || row >= _rows.Count) return;
            _rows[row].Raw = value ?? "";
            Resize(_rows[row]);
            Paint();
        }

        /// <summary>Validation: the row jumps to the right and comes back (0.14 s).</summary>
        public void Hit() { if (_focus >= 0 && _focus < _rows.Count) _rows[_focus].Hit = 0f; }

        void Resize(Row r)
        {
            bool hasValue = r.Raw.Length > 0;
            float labelW = r.Label.preferredWidth;
            r.Width = hasValue ? Mathf.Max(ValueRowWidth, labelW + LabelPad + TipPad + 260f) : Mathf.Max(360f, labelW + LabelPad + TipPad);
            if (_layout == Layout.Bottom) r.Width = BottomWidth;
            int w = Mathf.RoundToInt(r.Width), h = Mathf.RoundToInt(RowHeight);
            r.Rt.sizeDelta = new Vector2(w, h);
            r.Blade.sprite = UiShapes.Blade(w, h);
            r.Blade.rectTransform.anchorMin = r.Blade.rectTransform.anchorMax = r.Blade.rectTransform.pivot = new Vector2(0f, 1f);
            r.Blade.rectTransform.sizeDelta = new Vector2(w, h);
            r.Blade.rectTransform.anchoredPosition = Vector2.zero;
            float inset = _layout == Layout.Bottom ? (w - labelW) * 0.5f : LabelPad;
            Place(r.Label.rectTransform, inset, 0f, w - inset - TipPad, h);
            Place(r.Value.rectTransform, LabelPad, 0f, w - LabelPad - TipPad, h);
            r.Label.alignment = _layout == Layout.Bottom ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            if (_layout == Layout.Bottom) Place(r.Label.rectTransform, 0f, 0f, w, h);
            PlaceTrack(r);
        }

        void Paint()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                bool on = i == _focus;
                r.Label.color = on ? UiStyle.Ink : UiStyle.Bone;
                r.Value.color = on ? UiStyle.Ink : UiStyle.Bone;
                r.Value.text = r.Raw.Length == 0 ? "" : on ? "<  " + r.Raw + "  >" : r.Raw;
                PaintSlider(r, on);
            }
        }

        void Update()
        {
            Animate(Time.unscaledDeltaTime, false);
            FitToWindow();
        }

        void Animate(float dt, bool snap)
        {
            _openTime += dt;
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                float target = i == _focus ? 1f : 0f;
                r.Reveal = snap || ScreenCut.Skip ? target : Mathf.MoveTowards(r.Reveal, target, dt / UiStyle.BladeRevealTime);
                r.Blade.fillAmount = r.Reveal;
                var g = r.Guard.rectTransform;
                g.anchoredPosition = new Vector2(-GuardOffset - (1f - r.Reveal) * 32f, 18f);
                r.Guard.color = new Color(1f, 1f, 1f, Mathf.Clamp01(r.Reveal * 3f));
                float x = 0f;
                if (r.Hit >= 0f)
                {
                    r.Hit += dt;
                    float k = r.Hit / UiStyle.HitTime;
                    x = 34f * (k < 0.4f ? k / 0.4f : Mathf.Max(0f, 1f - (k - 0.4f) / 0.6f));
                    if (k >= 1f) r.Hit = -1f;
                }
                float open = ScreenCut.Skip ? 1f : Mathf.Clamp01((_openTime - i * 0.035f) / 0.2f);
                open = 1f - (1f - open) * (1f - open) * (1f - open);
                r.Scrolled = _scroll > 0.5f && r.Top - _scroll < RowTop - _usedStep * 0.4f;
                r.Group.alpha = r.Scrolled ? 0f : open;
                var p = r.Rt.anchoredPosition;
                r.Rt.anchoredPosition = new Vector2(RowX + x - (1f - open) * SlideIn, p.y);
            }
        }

        void Build(int sortingOrder)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            _canvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            var rootGo = new GameObject("Root", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            _root = (RectTransform)rootGo.transform;
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;

            if (_layout == Layout.Page) _decor = MenuDecor.Create(_root);
            if (_layout == Layout.Pause)
            {
                var veil = MakeImage(_root, "Veil");
                veil.color = new Color(UiStyle.Night.r, UiStyle.Night.g, UiStyle.Night.b, 0.4f);
                veil.rectTransform.anchorMin = Vector2.zero;
                veil.rectTransform.anchorMax = Vector2.one;
                veil.rectTransform.offsetMin = veil.rectTransform.offsetMax = Vector2.zero;
                var slab = UiSlab.Create(_root, "Slab", 2800f, 3000f, true, false);
                slab.anchoredPosition = new Vector2(1545f, 0f);
                slab.anchorMin = slab.anchorMax = new Vector2(0f, 0.5f);
                // the floor lines stay on the plain night plate: they fade out before its edge so the game behind is never crossed
                _decor = MenuDecor.Create(_root, false);
                _decor.SetFloor(500f, 600f, 760f);
            }

            var rows = new GameObject("Rows", typeof(RectTransform));
            rows.transform.SetParent(_root, false);
            _rowsRoot = (RectTransform)rows.transform;
            _rowsRoot.anchorMin = new Vector2(0f, 1f);
            _rowsRoot.anchorMax = new Vector2(0f, 1f);
            _rowsRoot.pivot = new Vector2(0f, 1f);
            _rowsRoot.sizeDelta = Vector2.zero;

            _title = MakeText(_root, "Title", UiStyle.SizeMenuTitle, TextAnchor.MiddleLeft);
            _title.font = UiStyle.TitleFont;
            _title.fontStyle = UiStyle.TitleStyle;
            Place(_title.rectTransform, 96f, 64f, 1400f, 124f);
            _note = MakeText(_root, "Note", UiStyle.SizeHint + 2, TextAnchor.MiddleLeft);
            _note.color = UiStyle.SteelDeep;
            _note.rectTransform.anchorMin = _note.rectTransform.anchorMax = new Vector2(0f, 1f);
            _note.rectTransform.pivot = new Vector2(0f, 0.5f);
            _note.rectTransform.sizeDelta = new Vector2(1400f, 40f);
            _note.rectTransform.anchoredPosition = new Vector2(96f, -940f);
            if (_layout != Layout.Bottom) _hint = HintBar.Create(_root, new Vector2(96f, 1000f));
            if (_layout == Layout.Bottom) _title.gameObject.SetActive(false);
        }

        const float ReferenceHeight = 1080f;

        /// <summary>Top-left anchored placement in 1080p canvas units.</summary>
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        static Image MakeImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        static Text MakeText(Transform parent, string name, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = UiStyle.Bone;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
