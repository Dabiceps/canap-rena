using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>The pictures of the match, drawn ahead on the other cores (<see cref="SpriteStore"/>): the draft, the score and the podium open without a stop.</summary>
    public sealed partial class MatchHud
    {
        /// <summary>What does not depend on the players. First what the HUD needs at once, then the first draft, then the cards.</summary>
        public static void Prepare(IReadOnlyList<AugmentationDefinition> cards, IReadOnlyList<SpellDefinition> spells) => SpriteStore.Prepare(() =>
        {
            PlayerMarkers.EmptyBar(); for (int p = 0; p < 4; p++) PlayerMarkers.FullBar(PlayerPalette.Get(p));
            UiShapes.SlotPlate(Mathf.RoundToInt((1920f - 2f * OvMargin - 3f * OvGap) / 4f), Mathf.RoundToInt(1080f - OvTop - 24f), false); UiShapes.Tab(46, 46); // four players: the usual match
            for (int rank = 1; rank <= 3; rank++) RarityStyle.ChipFrame(170, 38, rank);
            UiShapes.Chrono(260, 66); UiShapes.Chrono(124, 64); UiShapes.Tab(44, 44); UiShapes.Tab(64, 44); UiShapes.Pip(true); UiShapes.Pip(false);
            UiShapes.Card(214, 350, true); UiShapes.Blade(870, 140);
            for (int p = 0; p < 4; p++) PrepareFor(PlayerPalette.Get(p));
            foreach (int w in new[] { 296, 228 }) { UiShapes.Card(w, (int)CardH, true); UiShapes.Card(w, (int)CardH, false); }
            foreach (UiShapes.WeaponGlyph g in System.Enum.GetValues(typeof(UiShapes.WeaponGlyph))) UiShapes.Weapon(g);
            if (spells != null) for (int i = 0; i < spells.Count; i++) if (spells[i] != null) { SpellIcons.Get(spells[i].id, true); SpellIcons.Get(spells[i].id, false); }
            UiShapes.Port((int)PortRect[0][2], (int)PortRect[0][3], true); UiShapes.Port((int)PortRect[0][2], (int)PortRect[0][3], false);
            UiShapes.ActionIcon(true); UiShapes.ActionIcon(false);
            for (int rank = RarityStyle.Scribbled; rank <= RarityStyle.Forbidden; rank++)
            {
                RarityStyle.CardFrame(296, (int)CardH, rank); RarityStyle.CardFrame(228, (int)CardH, rank);
                RarityStyle.FlagFrame(262, 44, rank); RarityStyle.ChipFrame(28, 28, rank);
            }
            if (cards != null) for (int i = 0; i < cards.Count; i++) if (cards[i] != null) AugmentationIcons.Get(cards[i].id, cards[i]);
        });

        static void PrepareFor(Color player)
        {
            PlayerMarkers.FullBar(player);
            foreach (int w in new[] { 238, 296 + 24, 228 + 24 }) UiShapes.GuardBar(w, player);
            UiShapes.Guard((int)RowBladeH, player); UiShapes.Guard(140, player);
        }

        // The colours of the players, and a blade for each score.
        void PrepareForPlayers() => SpriteStore.Prepare(() =>
        {
            foreach (var v in _views) PrepareFor(v.Color); // nothing to do unless the colours were changed since
            int target = Mathf.Max(1, _round.RoundsToWin);
            for (int score = 0; score <= target; score++)
            {
                int w = Mathf.RoundToInt(RowMinW + RowMaxExtra * Mathf.Clamp01(score / (float)target));
                UiShapes.Blade(w, (int)RowBladeH, UiStyle.Steel, UiStyle.SteelShade); UiShapes.Blade(w, (int)RowBladeH, UiStyle.SteelShade, UiStyle.SteelDeep);
            }
        });
    }
}
