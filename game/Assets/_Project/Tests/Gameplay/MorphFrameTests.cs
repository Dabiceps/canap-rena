using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The frame of the roguelite layer (ROGUELITE.md): law and families from the seed, metamorphoses offered after rounds 1, 3, 5.</summary>
    public sealed class MorphFrameTests
    {
        const float Dt = 0.02f;
        const AugTag Big3 = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK;

        sealed class Probe : IGroundProbe
        {
            readonly ITerrain _t;
            public Probe(ITerrain t) { _t = t; }
            public bool HasGround(Vector3 p) => _t.TryGetGroundHeight(p.x, p.z, out _);
        }

        sealed class Sim
        {
            public GameplayWorld World;
            public RoundController Round;
            public int Players;

            public static Sim Create(int players, IReadOnlyList<MorphDefinition> morphs)
            {
                var s = new Sim { Players = players };
                const int size = 14;
                var kinds = new TerrainCellKind[size * size];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
                var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
                s.World = GameplayTestFactory.World(new Probe(terrain), new RecordingGameplaySink());
                var tuning = ScriptableObject.CreateInstance<RoundTuning>();
                tuning.countdownDuration = 0.5f;
                tuning.roundEndPause = 0.5f;
                tuning.roundsToWin = 9;
                tuning.draftEnabled = true;
                tuning.draftTimeout = 30f;
                var pt = GameplayTestFactory.Tuning();
                for (int i = 0; i < players; i++) s.World.AddPlayer(pt, Vector3.zero);
                s.World.Terrain = terrain;
                s.Round = new RoundController(s.World, tuning);
                var silver = ScriptableObject.CreateInstance<RarityDefinition>();
                silver.id = "RAR_SILVER"; silver.offerWeight = 60f; silver.maxLevelCap = 3;
                var pool = new List<AugmentationDefinition>();
                for (int i = 0; i < 12; i++)
                {
                    var a = ScriptableObject.CreateInstance<AugmentationDefinition>();
                    a.id = "AUG_T" + i; a.rarity = silver; a.maxLevel = 3;
                    pool.Add(a);
                }
                s.Round.ConfigureDraft(pool, 4242);
                s.Round.ConfigureMorphs(morphs);
                var ids = new int[players];
                var spawns = new Vector3[players];
                for (int i = 0; i < players; i++) { ids[i] = i; spawns[i] = new Vector3(2f + i * 2f, 0f, 3f); s.Round.SetDraftManual(i, true); }
                s.Round.StartMatch(spawns, ids);
                return s;
            }

            public void TickUntil(System.Func<bool> done)
            {
                for (int n = 0; !done(); n++)
                {
                    Assert.Less(n, 20000, "never reached (phase " + Round.Phase + ")");
                    World.Step(Dt); Round.Step(Dt);
                }
            }

            /// <summary>Plays a round: player 0 wins, then the draft opens.</summary>
            public void PlayRoundUntilDraft()
            {
                TickUntil(() => Round.Phase == RoundPhase.Active);
                for (int i = 1; i < Players; i++) World.ApplyHit(null, World.GetPlayer(i), GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));
                TickUntil(() => Round.Phase == RoundPhase.Draft);
            }

            public void EveryoneTakes(System.Func<PlayerDraft, int> pick)
            {
                for (int i = 0; i < Players; i++)
                {
                    var draft = Round.GetDraft(i);
                    int index = pick(draft);
                    Assert.IsTrue(Round.ChooseDraftCard(i, index >= 0 ? index : 0));
                }
            }
        }

        static int FirstMorph(PlayerDraft d)
        {
            for (int i = 0; i < d.Offers.Count; i++) if (d.Offers[i].Morph != null) return i;
            return -1;
        }

        static int MorphCount(PlayerDraft d)
        {
            int n = 0;
            for (int i = 0; i < d.Offers.Count; i++) if (d.Offers[i].Morph != null) n++;
            return n;
        }

        [Test]
        public void Draw_SameSeedSameRules_FourFamilies_AtLeastTwoOfTheBigThree()
        {
            for (int seed = 1; seed < 300; seed++)
            {
                var a = MatchRules.Draw(seed, new[] { LawKind.Flipper, LawKind.Troc });
                var b = MatchRules.Draw(seed, new[] { LawKind.Flipper, LawKind.Troc });
                Assert.AreEqual(a.Law, b.Law);
                Assert.AreEqual(a.FamilyMask, b.FamilyMask);
                Assert.AreEqual(MatchRules.FamilyCount, a.Families.Count, "seed " + seed);
                int big = 0;
                foreach (var f in a.Families) if ((f & Big3) != 0) big++;
                Assert.GreaterOrEqual(big, 2, "seed " + seed);
            }
        }

        [Test]
        public void Draw_GamesDiffer()
        {
            var masks = new HashSet<AugTag>();
            var laws = new HashSet<LawKind>();
            for (int seed = 1; seed < 100; seed++)
            {
                var r = MatchRules.Draw(seed * 7919, new[] { LawKind.Flipper, LawKind.Troc, LawKind.LastBreath });
                masks.Add(r.FamilyMask);
                laws.Add(r.Law);
            }
            Assert.GreaterOrEqual(masks.Count, 8);
            Assert.AreEqual(3, laws.Count);
        }

        [Test]
        public void Spells_OfAnAbsentFamily_AreNeverAllowed()
        {
            var rules = MatchRules.Draw(77, null);
            int allowed = 0, all = 0;
            foreach (var s in KitCatalog.DraftSpells())
            {
                all++;
                bool ok = rules.AllowsSpell(s);
                if (ok) allowed++;
                bool inFamily = (s.element & (MatchRules.Open.FamilyMask)) != 0;
                if (inFamily) Assert.AreEqual((rules.FamilyMask & s.element) != 0, ok, s.id);
            }
            Assert.Greater(allowed, 0);
            Assert.Less(allowed, all, "four families out of seven leave some spells out");
        }

        [Test]
        public void Cards_AboutHalfStay_NoCardOfAnAbsentFamily()
        {
            var registry = AugmentationRegistry.Discover();
            for (int seed = 1; seed <= 5; seed++)
            {
                var rules = MatchRules.Draw(seed * 31, null);
                var kept = rules.FilterCards(registry.All);
                float share = kept.Count / (float)registry.All.Count;
                Assert.That(share, Is.InRange(0.35f, 0.65f), "seed " + seed + ": " + kept.Count + "/" + registry.All.Count);
                const AugTag all7 = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK | AugTag.WATER | AugTag.STONE | AugTag.WIND | AugTag.SHADOW;
                foreach (var c in kept) Assert.IsFalse((c.tags & all7) != 0 && (c.tags & all7 & rules.FamilyMask) == 0, c.id);
            }
        }

        [Test]
        public void Morphs_OneOfferPerFreePlace_ExclusiveBetweenPlayers_AfterRounds1_3_5Only()
        {
            var s = Sim.Create(4, MorphCatalog.All);
            // round 1: opening draft is not in this setup (no kit), so the first round runs
            s.PlayRoundUntilDraft();
            Assert.AreEqual(1, s.Round.RoundNumber);
            var seen = new HashSet<MorphKind>();
            for (int i = 0; i < 4; i++)
            {
                var d = s.Round.GetDraft(i);
                var slots = new HashSet<MorphSlot>();
                foreach (var o in d.Offers)
                {
                    if (o.Morph == null) continue;
                    Assert.IsTrue(seen.Add(o.Morph.Kind), "a form is offered to one player only: " + o.Morph.Id);
                    Assert.IsTrue(slots.Add(o.Morph.Slot), "one offer per place");
                }
            }
            Assert.AreEqual(9, seen.Count, "9 forms for 4 players x 3 places: all are on offer");
            int who = 0;
            while (FirstMorph(s.Round.GetDraft(who)) < 0) who++;
            var first = s.Round.GetDraft(who);
            var taken = first.Offers[FirstMorph(first)].Morph;
            s.EveryoneTakes(FirstMorph);
            Assert.AreEqual(taken.Kind, s.World.GetPlayer(who).Kit.Morph(taken.Slot));
            // round 2: cards only
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.PlayRoundUntilDraft();
            Assert.AreEqual(2, s.Round.RoundNumber);
            for (int i = 0; i < 4; i++) Assert.AreEqual(0, MorphCount(s.Round.GetDraft(i)));
            s.EveryoneTakes(d => 0);
            // round 3: a taken form or a taken place never comes back
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.PlayRoundUntilDraft();
            Assert.AreEqual(3, s.Round.RoundNumber);
            var owned = new HashSet<MorphKind>();
            for (int i = 0; i < 4; i++) for (int m = 0; m < 3; m++) owned.Add(s.World.GetPlayer(i).Kit.Morph((MorphSlot)m));
            var offered = new HashSet<MorphKind>();
            for (int i = 0; i < 4; i++)
            {
                var kit = s.World.GetPlayer(i).Kit;
                foreach (var o in s.Round.GetDraft(i).Offers)
                {
                    if (o.Morph == null) continue;
                    Assert.IsFalse(owned.Contains(o.Morph.Kind), "owned by somebody: " + o.Morph.Id);
                    Assert.IsTrue(kit.IsMorphSlotFree(o.Morph.Slot), "place already taken");
                    Assert.IsTrue(offered.Add(o.Morph.Kind));
                }
            }
        }

        [Test]
        public void Morphs_TooFewCoded_TheOfferIsFilledWithCards_NeverBlocks()
        {
            var one = new List<MorphDefinition> { MorphCatalog.Get(MorphKind.Giant) };
            var s = Sim.Create(4, one);
            s.PlayRoundUntilDraft();
            int morphs = 0;
            for (int i = 0; i < 4; i++)
            {
                var d = s.Round.GetDraft(i);
                Assert.AreEqual(3, d.Offers.Count);
                morphs += MorphCount(d);
                for (int o = 0; o < d.Offers.Count; o++) Assert.IsTrue(d.Offers[o].Morph != null || d.Offers[o].Card != null);
            }
            Assert.AreEqual(1, morphs, "one form, one offer");
            var none = Sim.Create(2, null);
            none.PlayRoundUntilDraft();
            Assert.AreEqual(0, MorphCount(none.Round.GetDraft(0)));
            Assert.AreEqual(3, none.Round.GetDraft(0).Offers.Count);
        }

        [Test]
        public void Morph_OnlyTheKitOfTheChoosingPlayerChanges_AndKeepsOtherPlaces()
        {
            var s = Sim.Create(2, MorphCatalog.All);
            s.PlayRoundUntilDraft();
            var d = s.Round.GetDraft(0);
            var taken = d.Offers[FirstMorph(d)].Morph;
            Assert.IsTrue(s.Round.ChooseDraftCard(0, FirstMorph(d)));
            var kit = s.World.GetPlayer(0).Kit;
            Assert.IsTrue(kit.HasMorph(taken.Kind));
            for (int m = 0; m < 3; m++) if (m != (int)taken.Slot) Assert.AreEqual(MorphKind.None, kit.Morph((MorphSlot)m));
            Assert.IsFalse(s.World.GetPlayer(1).Kit.HasMorph(taken.Kind));
        }

        [Test]
        public void Law_CanBeChanged_AndTheWorldReadsIt()
        {
            var s = Sim.Create(2, null);
            s.Round.SetLaw(LawKind.Flipper);
            Assert.AreEqual(LawKind.Flipper, s.World.Rules.Law);
            Assert.AreEqual(LawKind.Flipper, s.Round.Rules.Law);
        }
    }
}
