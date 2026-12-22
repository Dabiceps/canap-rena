using System.Collections.Generic;
using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.UI;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>No text of a card, a spell or a weapon is ever cut: each one fits its box on the choice cards (3 or 4 cards a quarter) and on the vote card.</summary>
    public sealed class CardTextTests
    {
        // (width of a card) -> the three layouts: 3 cards in a quarter, the 4th card of a bonus, the vote.
        static readonly (string where, float width, float height)[] Boxes =
        {
            ("choix, 3 cartes", 296f, 392f),
            ("choix, 4 cartes", 228f, 392f),
        };

        static List<string> AllIds()
        {
            var ids = new List<string>();
            foreach (var a in AugmentationRegistry.Discover().All) if (a != null) ids.Add(a.id);
            foreach (var s in KitCatalog.Spells()) ids.Add(s.id);
            foreach (var w in KitCatalog.Weapons()) ids.Add(w.id);
            return ids;
        }

        [Test]
        public void EveryDescriptionAndNameFitsItsCard()
        {
            var font = UiStyle.BodyFont;
            var titleFont = UiStyle.TitleFont;
            var tooLong = new List<string>();
            var sb = new StringBuilder();
            foreach (var id in AllIds())
            {
                sb.Clear();
                AugmentationTexts.AppendCardDescription(sb, id);
                string desc = sb.ToString();
                sb.Clear();
                AugmentationTexts.AppendName(sb, id);
                string name = sb.ToString();
                foreach (var (where, width, height) in Boxes)
                {
                    CardText.FitSize(desc, font, UiStyle.BodyStyle, CardText.DescWidth(width), CardText.DescHeight(height), CardText.Max, CardText.Min, out bool descFits);
                    if (!descFits) tooLong.Add($"{id} (description, {where}) : {desc.Length} signes");
                    CardText.FitSize(name, titleFont, UiStyle.TitleStyle, width - 32f, 46f, 36, 22, out bool nameFits);
                    if (!nameFits) tooLong.Add($"{id} (nom, {where})");
                }
                CardText.FitSize(desc, font, UiStyle.BodyStyle, 300f - 44f, 410f - 256f - 24f, CardText.Max, CardText.Min, out bool voteFits);
                if (!voteFits) tooLong.Add($"{id} (description, vote) : {desc.Length} signes");
            }
            Assert.IsEmpty(tooLong, "Textes trop longs pour leur carte :\n" + string.Join("\n", tooLong));
        }

        [Test]
        public void TheFitterIsStrict()
        {
            var font = UiStyle.BodyFont;
            string tiny = "Un mot.";
            CardText.FitSize(tiny, font, UiStyle.BodyStyle, 260f, 160f, CardText.Max, CardText.Min, out bool fits);
            Assert.IsTrue(fits);
            string huge = new string('x', 400).Replace("x", "mot ");
            CardText.FitSize(huge, font, UiStyle.BodyStyle, 260f, 160f, CardText.Max, CardText.Min, out fits);
            Assert.IsFalse(fits, "a text far too long must be reported");
        }
    }
}
