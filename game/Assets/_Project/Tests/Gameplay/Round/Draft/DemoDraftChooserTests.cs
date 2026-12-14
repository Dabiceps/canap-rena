using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match.Demo;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public class DemoDraftChooserTests
    {
        static AugmentationDefinition Aug(string id)
        {
            var a = ScriptableObject.CreateInstance<AugmentationDefinition>();
            a.id = id;
            return a;
        }

        [Test]
        public void PrefersTheOnlyCardNeverPicked()
        {
            var a = Aug("A"); var b = Aug("B"); var c = Aug("C"); var d = Aug("D");
            var chooser = new DemoDraftChooser(42);
            int first = chooser.Choose(0, new List<AugmentationDefinition> { a, b, c }, 1);
            Assert.GreaterOrEqual(first, 0);
            // Offer the picked card, one other picked-or-fresh set where only D is new: D must win.
            var picked = new List<AugmentationDefinition> { a, b, c }[first];
            var offer = new List<AugmentationDefinition> { picked, d, picked == a ? b : a };
            // Make every other card already picked.
            chooser.Choose(1, new List<AugmentationDefinition> { b }, 1);
            chooser.Choose(1, new List<AugmentationDefinition> { a }, 1);
            Assert.AreEqual(1, chooser.Choose(0, offer, 2));
        }

        [Test]
        public void FallsBackToSeededPickWhenNothingIsNew()
        {
            var a = Aug("A"); var b = Aug("B"); var c = Aug("C");
            var cards = new List<AugmentationDefinition> { a, b, c };
            var chooser = new DemoDraftChooser(7);
            chooser.Choose(0, new List<AugmentationDefinition> { a }, 1);
            chooser.Choose(0, new List<AugmentationDefinition> { b }, 1);
            chooser.Choose(0, new List<AugmentationDefinition> { c }, 1);
            int expected = new SeededRandomDraftChooser(7).Choose(2, cards, 3);
            Assert.AreEqual(expected, chooser.Choose(2, cards, 3));
        }

        [Test]
        public void SameSeedGivesSameChoices()
        {
            var cards = new List<AugmentationDefinition> { Aug("A"), Aug("B"), Aug("C") };
            var x = new DemoDraftChooser(5);
            var y = new DemoDraftChooser(5);
            for (int r = 1; r <= 4; r++)
                for (int p = 0; p < 2; p++)
                    Assert.AreEqual(x.Choose(p, cards, r), y.Choose(p, cards, r));
        }

        [Test]
        public void SuddenDeathStartIsParsedAndDefaultsToNaN()
        {
            LaunchOptions.Parse(new[] { "-demo", "-suddenDeathStart", "12.5" });
            Assert.AreEqual(12.5f, LaunchOptions.SuddenDeathStart, 1e-4f);
            LaunchOptions.Parse(new[] { "-demo" });
            Assert.IsTrue(float.IsNaN(LaunchOptions.SuddenDeathStart));
        }
    }
}
