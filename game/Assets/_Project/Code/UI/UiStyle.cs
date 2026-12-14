using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>Colours and sizes of the in-game uGUI (reference resolution 1920 x 1080). Rarity colours stay away from the player palette hues.</summary>
    public static class UiStyle
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        public static readonly Color Panel = new Color(0.05f, 0.06f, 0.09f, 0.88f);
        public static readonly Color Card = new Color(0.14f, 0.15f, 0.2f, 1f);
        public static readonly Color CardChosen = new Color(0.26f, 0.28f, 0.36f, 1f);
        public static readonly Color Text = new Color(0.95f, 0.95f, 0.97f, 1f);
        public static readonly Color TextDim = new Color(0.7f, 0.72f, 0.78f, 1f);
        public static readonly Color Dimmed = new Color(1f, 1f, 1f, 0.35f);

        static readonly Color Silver = new Color(0.75f, 0.78f, 0.82f, 1f);
        static readonly Color Gold = new Color(0.95f, 0.72f, 0.2f, 1f);
        static readonly Color Prismatic = new Color(0.75f, 0.4f, 0.95f, 1f);
        static readonly Color Fusion = new Color(0.2f, 0.85f, 0.85f, 1f);
        static readonly Color Malus = new Color(0.45f, 0.15f, 0.2f, 1f);

        /// <summary>Frame colour of a rarity: its data (frameColor) at the given time (animatedFrame cycles the hue slowly).</summary>
        public static Color Frame(RarityDefinition rarity, float time)
        {
            if (rarity == null) return Silver;
            if (rarity.animatedFrame) return Color.HSVToRGB(Mathf.Repeat(time * 0.15f, 1f), 0.55f, 1f);
            if (rarity.frameColor.a > 0f) return rarity.frameColor;
            return Rarity(rarity); // asset without frameColor yet
        }

        public static Color CrownColor => Gold;
        public static Color MalusColor => new Color(0.85f, 0.25f, 0.3f, 1f);

        static Color Rarity(RarityDefinition rarity)
        {
            if (rarity == null) return Silver;
            if (rarity.isMalus) return Malus;
            if (rarity.requiresFusionParents) return Fusion;
            string id = rarity.id ?? "";
            if (id.IndexOf("PRISM", System.StringComparison.OrdinalIgnoreCase) >= 0) return Prismatic;
            if (id.IndexOf("GOLD", System.StringComparison.OrdinalIgnoreCase) >= 0) return Gold;
            return Silver;
        }
    }
}
