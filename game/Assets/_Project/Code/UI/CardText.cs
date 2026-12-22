using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// The text of a card has to fit its box, never be cut: the size is the largest between <see cref="Max"/> and <see cref="Min"/> that fits.
    /// The same measure is used by the screens and by the test that goes through every card, spell and weapon.
    /// </summary>
    public static class CardText
    {
        public const int Max = 26, Min = 20;
        public const float DescTop = 204f, DescBottom = 22f;

        public static float DescWidth(float cardWidth) => cardWidth - 36f;
        public static float DescHeight(float cardHeight) => cardHeight - DescTop - DescBottom;

        static readonly TextGenerator Generator = new TextGenerator();

        /// <summary>Height of <paramref name="text"/> wrapped in <paramref name="width"/> at <paramref name="size"/>.</summary>
        public static float Height(string text, Font font, FontStyle style, int size, float width)
        {
            var settings = new TextGenerationSettings
            {
                font = font, fontStyle = style, fontSize = size, lineSpacing = 1f, richText = false, color = Color.white,
                textAnchor = TextAnchor.UpperLeft, generateOutOfBounds = true, horizontalOverflow = HorizontalWrapMode.Wrap,
                verticalOverflow = VerticalWrapMode.Overflow, resizeTextForBestFit = false, updateBounds = false, scaleFactor = 1f,
                generationExtents = new Vector2(width, 0f), pivot = new Vector2(0f, 1f), alignByGeometry = false,
            };
            return Generator.GetPreferredHeight(text ?? "", settings);
        }

        /// <summary>Largest size from <paramref name="max"/> down to <paramref name="min"/> whose wrapped text fits the box; <paramref name="min"/> when none does.</summary>
        public static int FitSize(string text, Font font, FontStyle style, float width, float height, int max, int min, out bool fits)
        {
            for (int size = max; size >= min; size--)
                if (Height(text, font, style, size, width) <= height) { fits = true; return size; }
            fits = false;
            return min;
        }

        /// <summary>Sets text and size on a label so it fits; true when it fits at the smallest size.</summary>
        public static bool Apply(UnityEngine.UI.Text label, string text, float width, float height, int max, int min)
        {
            label.resizeTextForBestFit = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.fontSize = FitSize(text, label.font, label.fontStyle, width, height, max, min, out bool fits);
            label.text = text;
            return fits;
        }
    }
}
