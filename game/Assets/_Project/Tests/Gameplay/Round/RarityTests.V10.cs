using System.Collections.Generic;
using System.Linq;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Passe v10: one pick per round, Interdite rounds rarer and never twice in a row, new cards and spells first.</summary>
    public sealed partial class RarityTests
    {
        sealed class Stats
        {
            public int Offers, Distinct, SpellOffers, SpellDistinct, Held, Forbidden, Players;
            public List<string> Rarities = new List<string>();
        }

        // Plays a whole match of `rounds` rounds, every player choosing a random card; counts what each was offered.
        static Stats PlayStats(int seed, int rounds, int picks, bool fresh)
        {
            var s = new Sim(4, seed, Registry.All, kit: true, picks: picks);
            s.Tuning.freshOffersFirst = fresh;
            s.Start();
            var rng = new System.Random(seed);
            var st = new Stats { Players = 4 };
            var cards = new HashSet<AugmentationDefinition>[4];
            var spells = new HashSet<SpellDefinition>[4];
            for (int i = 0; i < 4; i++) { cards[i] = new HashSet<AugmentationDefinition>(); spells[i] = new HashSet<SpellDefinition>(); }
            for (int r = 1; r <= rounds; r++)
            {
                s.PlayToDraft(r % 4);
                st.Rarities.Add(s.Round.RoundRarityId);
                for (int id = 0; id < 4; id++)
                {
                    var d = s.Round.GetDraft(id);
                    var p = s.World.GetPlayer(id);
                    for (int guard = 0; !d.Finished; guard++)
                    {
                        Assert.Less(guard, 10);
                        if (d.Step == DraftStep.Card)
                        {
                            foreach (var c in d.Cards) if (c != null) { st.Offers++; cards[id].Add(c); }
                            foreach (var o in d.Offers) if (o.Spell != null) { st.SpellOffers++; spells[id].Add(o.Spell); }
                        }
                        Assert.IsTrue(s.Round.ChooseDraftCard(id, rng.Next(d.Cards.Count)));
                        if (d.Step == DraftStep.Carrier)
                        {
                            var places = Enumerable.Range(1, Carriers.Count - 1).Where(c => p.Kit.CanPlace(d.Chosen, (Carrier)c)).ToList();
                            Assert.IsTrue(s.Round.ChooseCarrier(id, (Carrier)places[rng.Next(places.Count)]));
                        }
                        else if (d.Step == DraftStep.SpellSlot) Assert.IsTrue(s.Round.ChooseCarrier(id, Carrier.Spell1));
                    }
                }
            }
            for (int i = 0; i < 4; i++)
            {
                st.Distinct += cards[i].Count;
                st.SpellDistinct += spells[i].Count;
                var p = s.World.GetPlayer(i);
                st.Held += Held(p).Count + p.Loadout.Instances.Count(x => x.Definition != null && !x.Definition.transformation);
                if (Held(p).Any(h => h.card.rarity.id == Prismatic) || p.Loadout.Instances.Any(x => x.Definition != null && x.Definition.rarity.id == Prismatic)) st.Forbidden++;
            }
            return st;
        }

        [Test]
        public void OnePickPerRound_ByDefault()
        {
            var s = new Sim(2, 5, Registry.All, kit: false, picks: 1);
            s.Start();
            s.PlayToDraft(0);
            var d = s.Round.GetDraft(0);
            Assert.AreEqual(1, d.PicksLeft);
            Assert.AreEqual(3, d.Cards.Count);
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 0));
            if (d.Step == DraftStep.Carrier) Assert.IsTrue(s.Round.ChooseCarrier(0, s.World.GetPlayer(0).Kit.FirstFree(d.Chosen)));
            Assert.IsTrue(d.Finished, "one card, then done");
            Assert.AreEqual(0, d.Pick);
        }

        [Test]
        public void OnePick_TheFirstCardFitsASpellTheyOwn_WhenOneDoes()
        {
            int fits = 0, total = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var s = new Sim(2, seed, Registry.All, kit: true, picks: 1);
                s.Start();
                s.PlayToDraft(0);
                for (int id = 0; id < 2; id++)
                {
                    var d = s.Round.GetDraft(id);
                    total++;
                    if (d.Cards.Count > 0 && d.Cards[0] != null && FitsASpell(s.World.GetPlayer(id), d.Cards[0])) fits++;
                }
            }
            Assert.AreEqual(total, fits, "a card for an owned spell is always among the three");
        }

        [Test]
        public void InterditeRounds_AreRarer_NeverTwiceInARow_AndComeAtLeastOnce()
        {
            int top = 0, late = 0;
            for (int seed = 0; seed < 150; seed++)
            {
                var st = PlayStats(7000 + seed, 9, 1, true);
                bool any = false;
                for (int r = 0; r < st.Rarities.Count; r++)
                {
                    bool isTop = st.Rarities[r] == Prismatic;
                    any |= isTop;
                    if (r > 0) Assert.IsFalse(isTop && st.Rarities[r - 1] == Prismatic, $"seed {seed}: two Interdite rounds in a row at {r}");
                    if (r >= 3) { late++; if (isTop) top++; }
                }
                Assert.IsTrue(any, $"seed {seed}: no Interdite in 9 rounds");
            }
            float rate = top / (float)late;
            UnityEngine.Debug.Log($"[V10] Interdite rounds from round 4: {top}/{late} = {rate:P1}");
            Assert.That(rate, Is.InRange(0.10f, 0.22f));
        }

        [Test]
        public void NewCardsAndSpellsComeFirst_MeasureBeforeAfter()
        {
            const int matches = 120;
            var before = new Stats(); var after = new Stats();
            for (int m = 0; m < matches; m++)
            {
                foreach (var (fresh, into) in new[] { (false, before), (true, after) })
                {
                    var st = PlayStats(9000 + m, 6, 1, fresh);
                    into.Offers += st.Offers; into.Distinct += st.Distinct; into.SpellOffers += st.SpellOffers; into.SpellDistinct += st.SpellDistinct;
                    into.Held += st.Held; into.Forbidden += st.Forbidden;
                }
            }
            string Line(string name, Stats s) =>
                $"[V10] {name}: cards offered {s.Offers / (4f * matches):F1} per player, distinct {s.Distinct / (4f * matches):F1}, repeats {100f * (s.Offers - s.Distinct) / s.Offers:F0} %"
                + $" | spells offered {s.SpellOffers / (4f * matches):F1}, distinct {s.SpellDistinct / (4f * matches):F1}, repeats {100f * (s.SpellOffers - s.SpellDistinct) / System.Math.Max(1, s.SpellOffers):F0} %"
                + $" | held at the end {s.Held / (4f * matches):F1}, with an Interdite {100f * s.Forbidden / (4f * matches):F0} %";
            UnityEngine.Debug.Log(Line("before (old draw)", before));
            UnityEngine.Debug.Log(Line("after (new first)", after));
            Assert.Less(after.Offers - after.Distinct, before.Offers - before.Distinct, "fewer repeated cards");
            Assert.GreaterOrEqual(after.SpellDistinct, before.SpellDistinct, "no fewer different spells");
        }

        [Test]
        public void OnePickVsTwo_WhatABuildHoldsAtTheEnd()
        {
            const int matches = 60;
            var one = new Stats(); var two = new Stats();
            for (int m = 0; m < matches; m++)
            {
                foreach (var (picks, into) in new[] { (1, one), (2, two) })
                {
                    var st = PlayStats(12000 + m, 6, picks, true);
                    into.Held += st.Held; into.Forbidden += st.Forbidden;
                }
            }
            UnityEngine.Debug.Log($"[V10] after 6 rounds: one pick holds {one.Held / (4f * matches):F1} cards ({100f * one.Forbidden / (4f * matches):F0} % with an Interdite), two picks hold {two.Held / (4f * matches):F1} ({100f * two.Forbidden / (4f * matches):F0} %)");
            Assert.Greater(two.Held, one.Held);
        }
    }
}
