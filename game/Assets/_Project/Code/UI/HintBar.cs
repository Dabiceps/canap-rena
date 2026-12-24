using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>The device whose keys a hint shows. Mouse = keyboard and mouse, the mouse having been moved last.</summary>
    public enum InputFamily { Keyboard, Xbox, PlayStation, Mouse }

    public enum HintAction { Confirm, Back, Start, Pause }

    public readonly struct HintItem
    {
        public readonly HintAction Action;
        public readonly string Label;
        /// <summary>When set, the item shows this kit key (card screens) instead of a menu action.</summary>
        public readonly PadKey? Pad;
        public HintItem(HintAction action, string label) { Action = action; Label = label; Pad = null; }
        public HintItem(PadKey pad, string label) { Action = HintAction.Confirm; Label = label; Pad = pad; }
    }

    /// <summary>
    /// One line of "key + what it does" at the bottom of a screen. The keys follow the device that is being used:
    /// PlayStation shapes, Xbox letters or keyboard names.
    /// </summary>
    public sealed class HintBar : MonoBehaviour
    {
        const float Gap = 36f, KeySize = 44f, Pad = 12f;
        RectTransform _rt;

        public static HintBar Create(Transform parent, Vector2 topLeft)
        {
            var go = new GameObject("Hint", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bar = go.AddComponent<HintBar>();
            bar._rt = (RectTransform)go.transform;
            bar._rt.anchorMin = bar._rt.anchorMax = new Vector2(0f, 1f);
            bar._rt.pivot = new Vector2(0f, 0.5f);
            bar._rt.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            bar._rt.sizeDelta = new Vector2(100f, KeySize);
            return bar;
        }

        /// <summary>Plain-text version of the line (tests, logs).</summary>
        public string Plain { get; private set; } = "";
        /// <summary>Width of the line after the last <see cref="Set"/>.</summary>
        public float Width { get; private set; }
        /// <summary>Where each item of the line sits (key and label), in the bar's own units: lets a mouse click a hint.</summary>
        public int ItemCount => _items.Count;
        readonly System.Collections.Generic.List<Rect> _items = new System.Collections.Generic.List<Rect>();

        /// <summary>Centre of an item in screen pixels, given the screen rectangle of the bar (tests, tools).</summary>
        public Vector2 ItemCentre(int item, Rect bar, Canvas canvas)
        {
            float s = UiPointer.Scale(canvas);
            var r = _items[item];
            return new Vector2(bar.xMin + (r.xMin + r.xMax) * 0.5f * s, bar.center.y);
        }

        /// <summary>The item of the line under a screen point, grown by <paramref name="grow"/> canvas units; -1 when none.</summary>
        public int ItemAt(Vector2 screen, Canvas canvas, float grow = 12f)
        {
            if (!gameObject.activeInHierarchy) return -1;
            var bar = UiPointer.ScreenRect(_rt, canvas);
            float s = UiPointer.Scale(canvas);
            for (int i = 0; i < _items.Count; i++)
            {
                var r = _items[i];
                var box = Rect.MinMaxRect(bar.xMin + r.xMin * s - grow * s, bar.center.y - (KeySize * 0.5f + grow) * s, bar.xMin + r.xMax * s + grow * s, bar.center.y + (KeySize * 0.5f + grow) * s);
                if (box.Contains(screen)) return i;
            }
            return -1;
        }

        /// <summary>Moves the line so that it ends at <paramref name="right"/> (canvas x) / is centred on <paramref name="centre"/>.</summary>
        public void AlignRight(float right) => _rt.anchoredPosition = new Vector2(right - Width, _rt.anchoredPosition.y);
        public void AlignCentre(float centre) => _rt.anchoredPosition = new Vector2(centre - Width * 0.5f, _rt.anchoredPosition.y);

        public void Set(InputFamily family, params HintItem[] items)
        {
            for (int i = _rt.childCount - 1; i >= 0; i--) Destroy(_rt.GetChild(i).gameObject);
            Plain = "";
            _items.Clear();
            float x = 0f;
            foreach (var item in items)
            {
                float itemStart = x;
                x += item.Pad.HasValue ? PadCap(family, item.Pad.Value, x) : Key(family, item.Action, x);
                var t = MakeText("Label", item.Label, UiStyle.SizeHint, TextAnchor.MiddleLeft, UiStyle.Bone);
                t.rectTransform.anchoredPosition = new Vector2(x + 12f, 0f);
                float w = t.preferredWidth + 4f;
                t.rectTransform.sizeDelta = new Vector2(w, KeySize);
                x += 12f + w + Gap;
                _items.Add(Rect.MinMaxRect(itemStart, 0f, x - Gap, KeySize));
                Plain += (Plain.Length > 0 ? "   " : "") + (item.Pad.HasValue ? KeyCaps.Name(family, item.Pad.Value) : KeyName(family, item.Action)) + " : " + item.Label;
            }
            Width = Mathf.Max(0f, x - Gap);
        }

        public static string KeyName(InputFamily family, HintAction a)
        {
            switch (family)
            {
                case InputFamily.PlayStation: return a == HintAction.Confirm ? "Croix" : a == HintAction.Back ? "Rond" : "Options";
                case InputFamily.Xbox: return a == HintAction.Confirm ? "A" : a == HintAction.Back ? "B" : "Menu";
                case InputFamily.Mouse: return a == HintAction.Confirm || a == HintAction.Start ? "Clic" : a == HintAction.Back ? "Clic droit" : "Échap";
                default: return a == HintAction.Confirm || a == HintAction.Start ? "Entrée" : "Échap";
            }
        }

        float PadCap(InputFamily family, PadKey key, float x)
        {
            var rt = KeyCaps.Build(_rt, family, key, KeySize, out float w);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            return w;
        }

        /// <summary>Builds one key cap at x and returns its width.</summary>
        float Key(InputFamily family, HintAction a, float x)
        {
            string name = KeyName(family, a);
            bool shape = family == InputFamily.PlayStation || (family == InputFamily.Xbox && (a == HintAction.Start || a == HintAction.Pause));
            float w = shape || name.Length == 1 ? KeySize : 0f;
            Text text = null;
            if (w == 0f)
            {
                text = MakeText("KeyText", name, 22, TextAnchor.MiddleCenter, UiStyle.Ink);
                w = Mathf.Max(KeySize, text.preferredWidth + 2f * Pad);
            }
            var plate = new GameObject("Key", typeof(RectTransform), typeof(Image));
            plate.transform.SetParent(_rt, false);
            var prt = (RectTransform)plate.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
            prt.pivot = new Vector2(0f, 0.5f);
            prt.anchoredPosition = new Vector2(x, 0f);
            prt.sizeDelta = new Vector2(w, KeySize);
            var img = plate.GetComponent<Image>();
            img.sprite = UiShapes.KeyPlate(Mathf.RoundToInt(w), Mathf.RoundToInt(KeySize));
            img.raycastTarget = false;
            if (text != null)
            {
                text.transform.SetParent(prt, false);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
                text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                return w;
            }
            if (shape)
            {
                var g = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
                g.transform.SetParent(prt, false);
                var grt = (RectTransform)g.transform;
                grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0.5f, 0.5f);
                grt.sizeDelta = new Vector2(30f, 30f);
                var gi = g.GetComponent<Image>();
                gi.sprite = UiShapes.GlyphShape(family == InputFamily.PlayStation ? (a == HintAction.Confirm ? UiShapes.Glyph.Cross : a == HintAction.Back ? UiShapes.Glyph.Circle : UiShapes.Glyph.Menu) : UiShapes.Glyph.Menu);
                gi.raycastTarget = false;
            }
            else
            {
                var l = MakeText("KeyText", name, 22, TextAnchor.MiddleCenter, UiStyle.Ink);
                l.transform.SetParent(prt, false);
                l.rectTransform.anchorMin = Vector2.zero;
                l.rectTransform.anchorMax = Vector2.one;
                l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            }
            return w;
        }

        Text MakeText(string name, string value, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_rt, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = value;
            return t;
        }
    }
}
