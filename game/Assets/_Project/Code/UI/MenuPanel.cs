using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// Generic placeholder menu (title, a column of rows with an optional value, a hint line). Shows state only: the caller
    /// reads the devices and moves <see cref="Focus"/>. All looks come from <see cref="UiStyle"/>. No mouse needed.
    /// </summary>
    public sealed class MenuPanel : MonoBehaviour
    {
        sealed class Row
        {
            public Image Back;
            public Text Label, Value;
        }

        readonly List<Row> _rows = new List<Row>();
        RectTransform _root, _column;
        Text _title, _hint;
        int _focus;
        float _bottom = float.NaN;

        /// <param name="dim">Full-screen veil behind the menu (false = the game stays fully visible around it).</param>
        /// <param name="bottomOffset">NaN = centred column; otherwise the column sits that far above the bottom of the screen.</param>
        public static MenuPanel Create(Transform parent, string name, bool dim = true, float bottomOffset = float.NaN, int sortingOrder = 130)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var panel = go.AddComponent<MenuPanel>();
            panel._bottom = bottomOffset;
            panel.Build(dim, sortingOrder);
            return panel;
        }

        public int Focus
        {
            get => _focus;
            set
            {
                if (_rows.Count == 0) return;
                _focus = (value % _rows.Count + _rows.Count) % _rows.Count;
                Paint();
            }
        }

        public int Count => _rows.Count;
        public bool Visible => _root.gameObject.activeSelf;
        public void Show(bool visible) => _root.gameObject.SetActive(visible);
        public void SetTitle(string title) => _title.text = title ?? "";
        public void SetHint(string hint) => _hint.text = hint ?? "";
        public string ValueOf(int row) => _rows[row].Value.text;

        public void SetRows(params string[] labels)
        {
            for (int i = 0; i < _rows.Count; i++) DestroyImmediate(_rows[i].Back.gameObject);
            _rows.Clear();
            float step = UiStyle.MenuRowHeight + UiStyle.MenuRowGap;
            float height = labels.Length * step - UiStyle.MenuRowGap;
            for (int i = 0; i < labels.Length; i++)
            {
                var row = new Row { Back = MakeImage(_column, "Row" + i, UiStyle.Card) };
                var rt = row.Back.rectTransform;
                Center(rt, UiStyle.MenuRowWidth, UiStyle.MenuRowHeight);
                rt.anchoredPosition = new Vector2(0f, height * 0.5f - UiStyle.MenuRowHeight * 0.5f - i * step);
                row.Label = MakeText(rt, "Label", UiStyle.SizeMenuRow, TextAnchor.MiddleCenter);
                row.Value = MakeText(rt, "Value", UiStyle.SizeMenuRow, TextAnchor.MiddleRight);
                Fill(row.Label.rectTransform, 30f);
                Fill(row.Value.rectTransform, 30f);
                row.Label.text = labels[i];
                _rows.Add(row);
            }
            // title above the rows, hint below them
            _title.rectTransform.anchoredPosition = new Vector2(0f, height * 0.5f + 100f);
            _hint.rectTransform.anchoredPosition = new Vector2(0f, -height * 0.5f - 50f);
            if (!float.IsNaN(_bottom))
            {
                _column.anchorMin = _column.anchorMax = new Vector2(0.5f, 0f);
                _column.anchoredPosition = new Vector2(0f, _bottom + height * 0.5f);
            }
            _focus = Mathf.Clamp(_focus, 0, Mathf.Max(0, _rows.Count - 1));
            Paint();
        }

        public void SetValue(int row, string value)
        {
            if (row < 0 || row >= _rows.Count) return;
            _rows[row].Value.text = value ?? "";
            _rows[row].Label.alignment = string.IsNullOrEmpty(value) ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        }

        void Paint()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                bool on = i == _focus;
                _rows[i].Back.color = on ? UiStyle.Text : UiStyle.Card;
                _rows[i].Label.color = on ? UiStyle.Card : UiStyle.Text;
                _rows[i].Value.color = on ? UiStyle.Card : UiStyle.Text;
            }
        }

        void Build(bool dim, int sortingOrder)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            _root = MakeImage(transform, "Root", dim ? UiStyle.Panel : Color.clear).rectTransform;
            Fill(_root, 0f);
            _column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            _column.SetParent(_root, false);
            Center(_column, 0f, 0f);
            _title = MakeText(_column, "Title", UiStyle.SizeLobbyTitle, TextAnchor.MiddleCenter);
            Center(_title.rectTransform, 1400f, 120f);
            _hint = MakeText(_column, "Hint", UiStyle.SizeBody, TextAnchor.MiddleCenter);
            _hint.color = UiStyle.TextDim;
            Center(_hint.rectTransform, 1600f, 50f);
        }

        static void Center(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Fill(RectTransform rt, float horizontalInset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(horizontalInset, 0f);
            rt.offsetMax = new Vector2(-horizontalInset, 0f);
        }

        static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = UiStyle.BoxSprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text MakeText(Transform parent, string name, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.Font;
            t.fontStyle = UiStyle.TextStyle;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = UiStyle.Text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
