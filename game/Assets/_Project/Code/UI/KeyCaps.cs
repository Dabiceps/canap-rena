using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>The actions of the kit with the key that does them (KIT.md §1), for the three families of device.</summary>
    public enum PadKey { Strike, Dash, Parry, Reroll, Back, BackCircle, Pick, L1, R1, L2, R2 }

    /// <summary>Builds the key plate of an action: PlayStation shapes, Xbox letters or keyboard names, following the device of each player.</summary>
    public static class KeyCaps
    {
        const float TextPad = 12f;

        public static string Name(InputFamily family, PadKey key)
        {
            if (family == InputFamily.Mouse)
            {
                // keyboard and mouse: a card is taken with a click, the way back is the right click, the rest stays on the keys
                if (key == PadKey.Pick) return "Clic";
                if (key == PadKey.Back || key == PadKey.BackCircle) return "Clic droit";
                family = InputFamily.Keyboard;
            }
            switch (family)
            {
                case InputFamily.PlayStation:
                    switch (key)
                    {
                        case PadKey.Strike: return "Carré";
                        case PadKey.Dash: case PadKey.Pick: return "Croix";
                        case PadKey.Parry: case PadKey.BackCircle: return "Rond";
                        case PadKey.Reroll: case PadKey.Back: return "Triangle";
                        default: return key.ToString();
                    }
                case InputFamily.Xbox:
                    switch (key)
                    {
                        case PadKey.Strike: return "X";
                        case PadKey.Dash: case PadKey.Pick: return "A";
                        case PadKey.Parry: case PadKey.BackCircle: return "B";
                        case PadKey.Reroll: case PadKey.Back: return "Y";
                        case PadKey.L1: return "LB";
                        case PadKey.R1: return "RB";
                        case PadKey.L2: return "LT";
                        default: return "RT";
                    }
                default:
                    switch (key)
                    {
                        case PadKey.Strike: return "J";
                        case PadKey.Dash: return "Espace";
                        case PadKey.Parry: return "F";
                        case PadKey.Reroll: return "R";
                        case PadKey.Back: case PadKey.BackCircle: return "Échap";
                        case PadKey.Pick: return "1 2 3";
                        case PadKey.L1: return "K";
                        case PadKey.R1: return "Q";
                        case PadKey.L2: return "F";
                        default: return "E";
                    }
            }
        }

        static UiShapes.Glyph? ShapeOf(InputFamily family, PadKey key)
        {
            if (family != InputFamily.PlayStation) return null;
            switch (key)
            {
                case PadKey.Strike: return UiShapes.Glyph.Square;
                case PadKey.Dash: case PadKey.Pick: return UiShapes.Glyph.Cross;
                case PadKey.Parry: case PadKey.BackCircle: return UiShapes.Glyph.Circle;
                case PadKey.Reroll: case PadKey.Back: return UiShapes.Glyph.Triangle;
                default: return null;
            }
        }

        /// <summary>
        /// Builds the plate under <paramref name="parent"/> (anchored top-left, pivot left-middle: the caller sets anchoredPosition) and
        /// returns its rect; <paramref name="width"/> is its width. The glyphs and text are children of the plate.
        /// </summary>
        public static RectTransform Build(Transform parent, InputFamily family, PadKey key, float size, out float width)
        {
            string name = Name(family, key);
            var shape = ShapeOf(family, key);
            Text label = null;
            width = size;
            if (shape == null)
            {
                label = NewText("KeyText", name, Mathf.RoundToInt(size * 0.5f));
                if (name.Length > 1) width = Mathf.Max(size, label.preferredWidth + 2f * TextPad);
            }
            var plate = new GameObject("Key_" + key, typeof(RectTransform), typeof(Image));
            plate.transform.SetParent(parent, false);
            var rt = (RectTransform)plate.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(width, size);
            var img = plate.GetComponent<Image>();
            img.sprite = UiShapes.KeyPlate(Mathf.RoundToInt(width), Mathf.RoundToInt(size));
            img.raycastTarget = false;
            if (label != null)
            {
                label.transform.SetParent(rt, false);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                var g = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
                g.transform.SetParent(rt, false);
                var grt = (RectTransform)g.transform;
                grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0.5f, 0.5f);
                grt.sizeDelta = new Vector2(size * 0.68f, size * 0.68f);
                var gi = g.GetComponent<Image>();
                gi.sprite = UiShapes.GlyphShape(shape.Value);
                gi.raycastTarget = false;
            }
            return rt;
        }

        static Text NewText(string name, string value, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var t = go.GetComponent<Text>();
            t.font = UiStyle.BodyFont;
            t.fontStyle = UiStyle.BodyStyle;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = UiStyle.Ink;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = value;
            return t;
        }
    }
}
