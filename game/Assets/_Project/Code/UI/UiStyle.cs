using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// The ONLY place where the look of the in-game uGUI is decided: colours, sizes, font and sprites (reference
    /// resolution 1920 x 1080). Placeholder style: neutral greys, player colours, no gold, no fantasy font, no coloured
    /// background. The screens (MatchHud, LobbyScreen, PlayerMarkers) hold layout and logic only; reskinning the UI later
    /// means editing this file (or swapping its sprites/font) and nothing else.
    /// </summary>
    public static class UiStyle
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // ---- colours ---------------------------------------------------------------------------------------------
        public static readonly Color Panel = new Color(0.07f, 0.07f, 0.08f, 0.9f);
        public static readonly Color Card = new Color(0.17f, 0.17f, 0.19f, 1f);
        public static readonly Color CardChosen = new Color(0.3f, 0.3f, 0.33f, 1f);
        public static readonly Color Text = new Color(0.96f, 0.96f, 0.96f, 1f);
        public static readonly Color TextDim = new Color(0.68f, 0.68f, 0.7f, 1f);
        public static readonly Color Dimmed = new Color(1f, 1f, 1f, 0.35f);
        public static readonly Color LobbyDim = new Color(0f, 0f, 0f, 0.45f);
        public static readonly Color ScoreBack = new Color(0.05f, 0.05f, 0.06f, 0.78f);
        public static readonly Color BarBack = new Color(0f, 0f, 0f, 0.65f);
        public static readonly Color RingBack = new Color(1f, 1f, 1f, 0.22f);
        public static readonly Color CrownColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color MalusColor = new Color(0.9f, 0.4f, 0.4f, 1f);

        // Placeholder rarity frames (neutral ramp; the rarity name is always printed too). Prismatic cycles its hue.
        static readonly Color Silver = new Color(0.6f, 0.6f, 0.63f, 1f);
        static readonly Color Bright = new Color(0.97f, 0.97f, 0.97f, 1f);
        static readonly Color Fusion = new Color(0.3f, 0.85f, 0.85f, 1f);
        static readonly Color Malus = new Color(0.75f, 0.25f, 0.25f, 1f);

        // ---- font and sprites (null sprite = flat colour; swap for real art later) --------------------------------
        public static FontStyle TextStyle => FontStyle.Bold;
        public static Sprite BoxSprite => null;
        public static Sprite BarSprite => null;

        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        // ---- font sizes (readable at 3 m on a 1080p screen: body text never below 24) -----------------------------
        public const int SizeHeader = 34, SizeScore = 40, SizeSmall = 24, SizeBody = 26, SizeCardName = 32, SizeCardRarity = 24, SizeCardDesc = 26, SizeCardDescMin = 18, SizeCardNameMin = 24;
        public const int SizeTitle = 40, SizeBanner = 64, SizeEndTitle = 72, SizeEndBody = 44, SizeSlotName = 44, SizeSlotDevice = 30, SizeLobbyTitle = 72, SizeLobbyHint = 42;

        // ---- match HUD (kept minimal: round/phase at the top, scores under it) --------------------------------------
        public const float ScoreSpacing = 230f, ScoreTop = -50f, ScoreBackWidth = 200f, ScoreBackHeight = 52f;

        // ---- draft: one quarter of the screen per player ---------------------------------------------------------
        public const int DraftCards = 4;
        public const float QuadWidth = 944f, QuadHeight = 480f, DraftOffsetY = -52f, BannerY = 488f, QuadGap = 16f, QuadPad = 20f, CardGap = 12f;
        public const float QuadHeaderHeight = 84f, CardBorder = 5f, CardIcon = 88f, VoteIcon = 80f;

        // ---- vote: 4 cards at the centre -----------------------------------------------------------------------------
        public const int VoteSlots = 4;
        public const float VoteCardWidth = 420f, VoteCardHeight = 280f, VoteCardGap = 20f, VotePad = 30f;

        // ---- lobby: 4 slots at the bottom ----------------------------------------------------------------------------
        public const float SlotWidth = 420f, SlotHeight = 280f, SlotGap = 30f, SlotBottom = 90f;

        // ---- menus (title, settings, pause, options, end of match) : "La lame" ---------------------------------------
        public const float MenuRowWidth = 820f, MenuRowHeight = 84f, MenuRowStep = 104f, EndMenuBottom = 8f;
        public static readonly Color MenuBack = Night;
        public const int SizeMenuTitle = 104, SizeMenuSub = 56, SizeMenuRow = 46, SizeTitleRow = 62, SizeMenuValue = 36, SizeHint = 26;

        // ---- "La lame" palette (docs/art/ui) -------------------------------------------------------------------------
        public static readonly Color Night = new Color32(0x17, 0x15, 0x2A, 255);
        public static readonly Color Steel = new Color32(0xE6, 0xED, 0xF4, 255);
        public static readonly Color SteelShade = new Color32(0xBF, 0xCC, 0xDA, 255);
        public static readonly Color SteelDeep = new Color32(0x8F, 0xA1, 0xB6, 255);
        public static readonly Color Ink = new Color32(0x1B, 0x15, 0x28, 255);
        public static readonly Color Bone = new Color32(0xF4, 0xEF, 0xE6, 255);
        public static readonly Color KeyPlate = new Color32(0xCB, 0xD6, 0xE2, 255);
        public static readonly Color Grip = new Color32(0x4C, 0x2B, 0x31, 255);
        public static readonly Color CardOff = new Color32(0x2B, 0x2A, 0x3A, 255);
        public static readonly Color CardOffShade = new Color32(0x23, 0x22, 0x32, 255);
        public static readonly Color Cooling = new Color32(0x8E, 0x84, 0xA6, 255);

        // ---- durations (seconds, real time: menus also run while the game is paused) ---------------------------------
        public const float CutTime = 0.23f, HitTime = 0.14f, BladeRevealTime = 0.13f, LogoMoveTime = 0.42f;

        // The two weights: Alegreya Sans Black (titles) and ExtraBold (the rest), SIL OFL, in Resources/Fonts. If a font is missing or
        // lacks a character the card texts use, the old font (bold) is used instead.
        const string Needed = "àâäéèêëîïôöùûüçÀÉÈÊŒœ«»×’…–°";
        static Font _title, _body;
        static bool _fontsChecked, _custom;

        static void CheckFonts()
        {
            if (_fontsChecked) return;
            _fontsChecked = true;
            _title = Resources.Load<Font>("Fonts/AlegreyaSans-Black");
            _body = Resources.Load<Font>("Fonts/AlegreyaSans-ExtraBold");
            _custom = _title != null && _body != null && Covers(_title) && Covers(_body);
        }

        static bool Covers(Font f)
        {
            f.RequestCharactersInTexture(Needed, 24, FontStyle.Normal);
            foreach (char c in Needed) if (!f.HasCharacter(c)) return false;
            return true;
        }

        public static bool UsesCustomFont { get { CheckFonts(); return _custom; } }
        public static Font TitleFont { get { CheckFonts(); return _custom ? _title : Font; } }
        public static FontStyle TitleStyle => UsesCustomFont ? FontStyle.Normal : FontStyle.Bold;
        public static Font BodyFont { get { CheckFonts(); return _custom ? _body : Font; } }
        public static FontStyle BodyStyle => UsesCustomFont ? FontStyle.Normal : FontStyle.Bold;

        // ---- in-world markers (ring on the ground + bar above the head) -----------------------------------------------
        public const float RingRadius = 0.85f, RingWidth = 0.14f, RingLift = 0.04f;
        public const int RingSegments = 48;
        public const float BarWidth = 110f, BarHeight = 14f, BarHeadHeight = 2.35f, BarBorder = 2f;

        /// <summary>Frame colour of a rarity at the given time (animated rarities cycle their hue slowly).</summary>
        public static Color Frame(RarityDefinition rarity, float time)
        {
            if (rarity == null) return Silver;
            if (rarity.animatedFrame) return Color.HSVToRGB(Mathf.Repeat(time * 0.15f, 1f), 0.45f, 1f);
            if (rarity.isMalus) return Malus;
            if (rarity.requiresFusionParents) return Fusion;
            string id = rarity.id ?? "";
            if (id.IndexOf("PRISM", System.StringComparison.OrdinalIgnoreCase) >= 0) return Color.HSVToRGB(Mathf.Repeat(time * 0.15f, 1f), 0.45f, 1f);
            if (id.IndexOf("GOLD", System.StringComparison.OrdinalIgnoreCase) >= 0) return Bright;
            return Silver;
        }
    }
}
