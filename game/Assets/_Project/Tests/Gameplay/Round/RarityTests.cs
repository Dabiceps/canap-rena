using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>PASSE_BUILDS_TOUS, "Raretés": one rarity per round for everybody, and the seven cards that play with rarities, on the real cards.</summary>
    public sealed class RarityTests
    {
        const float Dt = 0.02f;
        const string Silver = "RAR_SILVER", Gold = "RAR_GOLD", Prismatic = "RAR_PRISMATIC", Forced = "RAR_TEST";

        static AugmentationRegistry _registry;
        static AugmentationRegistry Registry => _registry ??= AugmentationRegistry.Discover();
        static AugmentationDefinition Aug(string id) { Assert.IsTrue(Registry.TryGet(id, out var d), id); return d; }

        sealed class Probe : IGroundProbe
        {
            readonly ITerrain _t;
            public Probe(ITerrain t) { _t = t; }
            public bool HasGround(Vector3 p) => _t.TryGetGroundHeight(p.x, p.z, out _);
        }

        sealed class Log : IRoundEventSink
        {
            public readonly List<RoundEvent> Events = new List<RoundEvent>();
            public void OnRoundEvent(in RoundEvent e) => Events.Add(e);
        }

        sealed class Sim
        {
            public GameplayWorld World;
            public RoundController Round;
            public RoundTuning Tuning;
            public Log Log = new Log();
            public int Players;

            public Sim(int players, int seed, IReadOnlyList<AugmentationDefinition> cards, bool kit, int picks)
            {
                Players = players;
                const int size = 14;
                var kinds = new TerrainCellKind[size * size];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
                var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
                World = GameplayTestFactory.World(new Probe(terrain), new RecordingGameplaySink());
                Tuning = ScriptableObject.CreateInstance<RoundTuning>();
                Tuning.countdownDuration = 0.02f; Tuning.roundEndPause = 0.02f; Tuning.roundsToWin = 99; Tuning.crownMinRound = 99;
                var pt = GameplayTestFactory.Tuning();
                for (int i = 0; i < players; i++) World.AddPlayer(pt, Vector3.zero);
                World.Terrain = terrain;
                Round = new RoundController(World, Tuning, Log);
                Round.ConfigureDraft(cards, seed);
                if (kit) Round.ConfigureKit(KitCatalog.Weapons(), KitCatalog.DraftSpells());
                Round.ConfigurePicks(picks);
            }

            public void Start()
            {
                var spawns = new[] { new Vector3(2f, 0f, 3f), new Vector3(10f, 0f, 3f), new Vector3(2f, 0f, 10f), new Vector3(10f, 0f, 10f) };
                Round.StartMatch(spawns, Enumerable.Range(0, Players).ToList());
                for (int i = 0; i < Players; i++) Round.SetDraftManual(i, true); // after the opening choice, which answers itself
            }

            public void Tick() { World.Step(Dt); Round.Step(Dt); }

            /// <summary>Everybody but the winner dies (hit again while a card saves them), then the draft opens.</summary>
            public void PlayToDraft(int winner)
            {
                int round = Round.RoundNumber;
                for (int n = 0; Round.Phase != RoundPhase.Active; n++) { Assert.Less(n, 3000, "phase " + Round.Phase); Tick(); }
                for (int n = 0; Round.Phase != RoundPhase.Draft; n++)
                {
                    Assert.Less(n, 3000, "phase " + Round.Phase + " round " + round);
                    if (Round.Phase == RoundPhase.Active)
                        for (int i = 0; i < Players; i++)
                            if (i != winner && World.GetPlayer(i).State == PlayerLifeState.Alive)
                                World.ApplyHit(null, World.GetPlayer(i), GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));
                    Tick();
                }
            }
        }

        static List<(AugmentationDefinition card, Carrier at)> Held(PlayerSimulation p)
        {
            var list = new List<(AugmentationDefinition, Carrier)>();
            for (int c = 0; c < Carriers.Count; c++)
            {
                var l = p.Kit.Loadout((Carrier)c);
                if (l != null) foreach (var i in l.Instances) list.Add((i.Definition, (Carrier)c));
            }
            return list;
        }

        static void CheckKit(PlayerSimulation p, string where)
        {
            var held = Held(p);
            CollectionAssert.AllItemsAreUnique(held, where + ": twice the same card on a carrier");
            foreach (var (card, _) in held) Assert.AreEqual(MetaCardKind.None, card.meta, where + ": a meta card was kept");
        }

        // ---- One rarity per round ----

        // Answers every pick of every player with a seeded chooser, checking the offers on the way. Returns the trace of the match.
        static List<string> PlayMatch(int seed, int rounds, ref int metas)
        {
            var s = new Sim(4, seed, Registry.All, kit: true, picks: 2);
            s.Start();
            Assert.IsNull(s.Round.RoundRarityId, "the weapon choice has no rarity");
            var rng = new System.Random(seed);
            var trace = new List<string>();
            bool forbidden = false;
            for (int r = 1; r <= rounds; r++)
            {
                s.PlayToDraft(r % 4);
                string rarity = s.Round.RoundRarityId;
                Assert.AreEqual(1, s.Log.Events.Count(e => e.Kind == RoundEventKind.RarityRolled && e.Round == r), "one roll per round");
                Assert.AreEqual(rarity, s.Log.Events.Last(e => e.Kind == RoundEventKind.RarityRolled).AugmentationId);
                forbidden |= rarity == Prismatic;
                if (r >= 4) Assert.IsTrue(forbidden, $"seed {seed}: no Interdite after {r} rounds");
                trace.Add(rarity);
                for (int id = 0; id < 4; id++)
                {
                    var d = s.Round.GetDraft(id);
                    var p = s.World.GetPlayer(id);
                    for (int guard = 0; !d.Finished; guard++)
                    {
                        Assert.Less(guard, 10);
                        Assert.AreEqual(rarity, s.Round.RoundRarityId);
                        string where = $"seed {seed} round {r} player {id} pick {d.Pick}";
                        int pick = d.Pick;
                        int possible = Registry.All.Count(c => c.rarity.id == rarity && c.meta == MetaCardKind.None && p.Kit.IsOfferable(c, r)
                            && OfferWeighting.ComputeWeight(c, p.Loadout, null) > 0f && (!c.transformation || p.Kit.FirstFree(c) != Carrier.None)
                            && (pick > 0 || FitsASpell(p, c)));
                        if (possible >= 4) // the 4th card of a bonus included
                            foreach (var c in d.Cards) if (c != null) Assert.AreEqual(rarity, c.rarity.id, where + " " + c.id);
                        int index = rng.Next(d.Cards.Count);
                        for (int i = 0; i < d.Cards.Count; i++) if (d.Cards[i] != null && d.Cards[i].meta != MetaCardKind.None) index = i; // see many of them
                        var chosen = d.Cards[index];
                        var weapon = p.Kit.Weapon;
                        var spells = new[] { p.Kit.Spell(0), p.Kit.Spell(1), p.Kit.Spell(2) };
                        int changes = d.Changes.Count;
                        Assert.IsTrue(s.Round.ChooseDraftCard(id, index), where);
                        if (chosen != null && chosen.meta != MetaCardKind.None)
                        {
                            metas++;
                            Assert.Greater(d.Changes.Count, changes, where + ": " + chosen.id + " did nothing");
                            Assert.AreSame(weapon, p.Kit.Weapon);
                            for (int i = 0; i < 3; i++) Assert.AreSame(spells[i], p.Kit.Spell(i));
                            for (int i = changes; i < d.Changes.Count; i++) trace.Add($"{d.Changes[i].Gained} {d.Changes[i].Card.id} {d.Changes[i].Carrier}");
                        }
                        else trace.Add(d.Offers.Count > index ? d.Offers[index].Id ?? "-" : "-");
                        if (d.Step == DraftStep.Carrier)
                        {
                            var places = Enumerable.Range(1, Carriers.Count - 1).Where(c => p.Kit.CanPlace(d.Chosen, (Carrier)c)).ToList();
                            Assert.IsTrue(s.Round.ChooseCarrier(id, (Carrier)places[rng.Next(places.Count)]), where);
                        }
                        else if (d.Step == DraftStep.SpellSlot) Assert.IsTrue(s.Round.ChooseCarrier(id, Carrier.Spell1));
                        CheckKit(p, where);
                    }
                }
            }
            return trace;
        }

        static bool FitsASpell(PlayerSimulation p, AugmentationDefinition c)
            => c.transformation && Enumerable.Range(0, Carriers.SpellSlots).Any(i => p.Kit.HasSpell(i) && p.Kit.CanPlace(c, Carriers.Spell(i)));

        [Test]
        public void TwoHundredMatches_OneRarityForEverybody_AndAnInterditeByTheFourthRound([NUnit.Framework.Range(0, 3)] int part)
        {
            int metas = 0;
            for (int m = 0; m < 50; m++) PlayMatch(1000 + part * 50 + m, 5, ref metas);
            Assert.Greater(metas, 50, "the meta cards come out");
        }

        [Test]
        public void SameSeed_SameMatch()
        {
            int metas = 0;
            for (int seed = 1; seed <= 10; seed++)
                CollectionAssert.AreEqual(PlayMatch(seed * 7717, 6, ref metas), PlayMatch(seed * 7717, 6, ref metas), "seed " + seed);
            Assert.Greater(metas, 0);
        }

        [Test]
        public void TheTuningAsset_HoldsTheChancesOfTheDocument()
        {
#if UNITY_EDITOR
            var t = UnityEditor.AssetDatabase.LoadAssetAtPath<RoundTuning>("Assets/_Project/Data/Gameplay/ROUND_TUNING_DEFAULT.asset");
            var expected = new Dictionary<int, float[]> { { 1, new[] { 65f, 30f, 5f } }, { 2, new[] { 45f, 43f, 12f } }, { 3, new[] { 30f, 48f, 22f } }, { 4, new[] { 20f, 48f, 32f } }, { 9, new[] { 20f, 48f, 32f } } };
            foreach (var e in expected) CollectionAssert.AreEqual(e.Value, t.BandFor(e.Key).weights.Select(w => w.weight).ToArray(), "round " + e.Key);
            Assert.AreEqual(4, t.prismaticRound);
            Assert.AreEqual(0f, t.BonusWeight(DraftBonusKind.RarityUp), "the bonus would break the rule");
#endif
        }

        [Test]
        public void TheFourteenCards_HaveTheRankOfTheDocument()
        {
            var ranks = new Dictionary<string, string>
            {
                { "BOUNCE", Silver }, { "BIG", Silver }, { "SEEK", Silver }, { "SOW", Silver },
                { "MULTI", Gold }, { "BOOMERANG", Gold }, { "EXPLODE", Gold }, { "AVALANCHE", Gold }, { "LEASH", Gold }, { "RAIN", Gold },
                { "SPLIT", Prismatic }, { "SATELLITES", Prismatic }, { "FUSION", Prismatic },
            };
            foreach (var r in ranks) Assert.AreEqual(r.Value, Aug("AUG_PROJ_" + r.Key).rarity.id, r.Key);
            Assert.AreEqual(Prismatic, Aug("AUG_PRISM_ECHO").rarity.id);
        }

        [Test]
        public void MissingCards_AreCompletedWithTheRankBelow()
        {
            var cards = new List<AugmentationDefinition> { Aug("AUG_PRISM_ECHO"), Aug("AUG_PROJ_MULTI"), Aug("AUG_PROJ_EXPLODE"), Aug("AUG_PROJ_BOUNCE"), Aug("AUG_PROJ_BIG") };
            for (int seed = 0; seed < 20; seed++)
            {
                var s = new Sim(2, seed, cards, kit: false, picks: 1);
                s.Tuning.firstEliminatedBonuses = 0;
                s.Tuning.rarityBands = new[] { new RarityBand(1, new RarityWeight(Prismatic, 1f)) };
                s.Start();
                s.PlayToDraft(0);
                for (int id = 0; id < 2; id++)
                    CollectionAssert.AreEqual(new[] { Prismatic, Gold, Gold }, s.Round.GetDraft(id).Cards.Select(c => c.rarity.id).ToArray());
            }
        }

        // ---- The seven cards ----

        // A round where the meta card is certain to be offered if it may be: a copy of it is alone in the rarity of the round.
        static Sim Offer(MetaCardKind kind, int seed, Action<PlayerSimulation, PlayerSimulation> prepare, out AugmentationDefinition meta, int winner = 1)
        {
            var rarity = ScriptableObject.CreateInstance<RarityDefinition>();
            rarity.id = Forced;
            var copy = meta = UnityEngine.Object.Instantiate(Registry.All.First(c => c.meta == kind));
            copy.rarity = rarity;
            var cards = Registry.All.Where(c => c.meta == MetaCardKind.None).Append(copy).ToList();
            var s = new Sim(2, seed, cards, kit: false, picks: 1);
            s.Tuning.firstEliminatedBonuses = 0;
            s.Tuning.prismaticRound = 0;
            s.Tuning.rarityBands = new[] { new RarityBand(1, new RarityWeight(Forced, 1f)) };
            s.Start();
            foreach (var p in new[] { s.World.GetPlayer(0), s.World.GetPlayer(1) })
            {
                p.Kit.SetWeapon(KitCatalog.Weapons()[0]);
                p.Kit.SetSpell(0, KitCatalog.Spells().First(x => x.form == SpellForm.Projectile));
            }
            prepare?.Invoke(s.World.GetPlayer(0), s.World.GetPlayer(1));
            s.PlayToDraft(winner);
            return s;
        }

        static IReadOnlyList<CardChange> Take(Sim s, AugmentationDefinition meta)
        {
            var d = s.Round.GetDraft(0);
            var p = s.World.GetPlayer(0);
            var before = Held(p);
            int index = d.Cards.ToList().IndexOf(meta);
            Assert.GreaterOrEqual(index, 0, meta.id + " is not offered");
            Assert.IsTrue(s.Round.ChooseDraftCard(0, index));
            Assert.IsTrue(d.Finished);
            CheckKit(p, meta.id);
            // What the list says is what happened.
            foreach (var c in d.Changes)
            {
                Assert.AreSame(meta, c.Source);
                if (c.Gained) before.Add((c.Card, c.Carrier)); else Assert.IsTrue(before.Remove((c.Card, c.Carrier)), "lost a card it did not have");
            }
            CollectionAssert.AreEquivalent(before, Held(p));
            var events = s.Log.Events.Where(e => e.Kind == RoundEventKind.CardChanged && e.PlayerId == 0).ToList();
            CollectionAssert.AreEqual(d.Changes.Select(c => (c.Card.id, (int)c.Carrier, c.Gained ? 1 : 0)), events.Select(e => (e.AugmentationId, e.CardIndex, e.Amount)));
            return d.Changes;
        }

        static bool IsOffered(Sim s, AugmentationDefinition meta) => s.Round.GetDraft(0).Cards.Contains(meta);
        static void Place(PlayerSimulation p, string id, Carrier at) => Assert.IsTrue(p.Kit.Place(Aug(id), at), id + " on " + at);

        static void FillUp(PlayerSimulation p, PlayerSimulation other)
        {
            foreach (var c in Registry.All)
            {
                if (c.meta != MetaCardKind.None || c.rarity.isMalus || c.fusionParents.Count > 0 || !string.IsNullOrEmpty(c.grantsWeaponId) || !string.IsNullOrEmpty(c.weaponId)) continue;
                foreach (var who in new[] { p, other })
                {
                    if (!c.transformation) { who.Loadout.Acquire(c); continue; }
                    for (int k = 1; k < Carriers.Count; k++) if (who.Kit.Loadout((Carrier)k)?.Find(c) == null) who.Kit.Place(c, (Carrier)k);
                }
            }
        }

        [Test]
        public void EmptyBuild_OnlyTheCardsThatGiveAreOffered()
        {
            foreach (MetaCardKind kind in Enum.GetValues(typeof(MetaCardKind)))
            {
                if (kind == MetaCardKind.None) continue;
                var s = Offer(kind, 5, null, out var meta);
                bool gives = kind == MetaCardKind.RoughDraft || kind == MetaCardKind.BlackMarket || kind == MetaCardKind.TwoQuills;
                Assert.AreEqual(gives, IsOffered(s, meta), kind.ToString());
                if (gives) Take(s, meta);
            }
        }

        [Test]
        public void FullBuild_ACardIsOfferedOnlyIfItActs_AndNeverDoublesACard()
        {
            foreach (MetaCardKind kind in Enum.GetValues(typeof(MetaCardKind)))
            {
                if (kind == MetaCardKind.None) continue;
                var s = Offer(kind, 11, FillUp, out var meta);
                if (kind == MetaCardKind.RoughDraft || kind == MetaCardKind.TwoQuills || kind == MetaCardKind.Plagiarism || kind == MetaCardKind.BlackMarket)
                    Assert.IsFalse(IsOffered(s, meta), kind + ": nothing left to receive");
                if (kind == MetaCardKind.BlankPage) Assert.IsTrue(IsOffered(s, meta));
                if (!IsOffered(s, meta)) continue;
                int count = Held(s.World.GetPlayer(0)).Count;
                Assert.Greater(Take(s, meta).Count, 0, kind.ToString());
                Assert.AreEqual(count + (kind == MetaCardKind.Erasure ? 1 : 0), Held(s.World.GetPlayer(0)).Count, kind.ToString());
            }
        }

        [Test]
        public void RoughDraft_GivesOneGravee([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.RoughDraft, seed, null, out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(1, changes.Count);
            Assert.IsTrue(changes[0].Gained);
            Assert.AreEqual(Gold, changes[0].Card.rarity.id);
        }

        [Test]
        public void Erasure_LosesOne_ReceivesTwoOfTheSameRank([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.Erasure, seed, (p, _) => { Place(p, "AUG_PROJ_BOUNCE", Carrier.Spell1); Place(p, "AUG_PROJ_MULTI", Carrier.Spell1); }, out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(3, changes.Count);
            Assert.IsFalse(changes[0].Gained);
            Assert.IsTrue(changes[1].Gained && changes[2].Gained);
            Assert.AreNotSame(changes[1].Card, changes[2].Card);
            foreach (var c in changes) Assert.AreEqual(changes[0].Card.rarity.id, c.Card.rarity.id);
            Assert.AreNotSame(changes[0].Card, changes[1].Card);
        }

        [Test]
        public void BlackMarket_GivesAnInterdite_TakesAGravee([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.BlackMarket, seed, (p, _) => { Place(p, "AUG_PROJ_BOUNCE", Carrier.Spell1); Place(p, "AUG_PROJ_MULTI", Carrier.Spell1); }, out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual("AUG_PROJ_MULTI", changes[0].Card.id);
            Assert.IsTrue(!changes[0].Gained && changes[1].Gained);
            Assert.AreEqual(Prismatic, changes[1].Card.rarity.id);
        }

        [Test]
        public void Plagiarism_CopiesTheLeader_WhoKeepsTheCard()
        {
            var s = Offer(MetaCardKind.Plagiarism, 3, (p, leader) => { Place(leader, "AUG_PRISM_ECHO", Carrier.Spell1); }, out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual("AUG_PRISM_ECHO", changes[0].Card.id);
            Assert.AreEqual(Carrier.Spell1, changes[0].Carrier);
            Assert.AreEqual(1, changes[0].FromPlayerId);
            Assert.IsNotNull(s.World.GetPlayer(1).Kit.Loadout(Carrier.Spell1).Find(Aug("AUG_PRISM_ECHO")));
        }

        [Test]
        public void Plagiarism_IsNotOfferedToTheLeader()
        {
            var s = Offer(MetaCardKind.Plagiarism, 3, (p, other) => Place(other, "AUG_PRISM_ECHO", Carrier.Spell1), out var meta, winner: 0);
            Assert.IsFalse(IsOffered(s, meta));
        }

        [Test]
        public void Rewrite_EveryGriffonneeBecomesAGravee_TheRestStays([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.Rewrite, seed, (p, _) =>
            {
                Place(p, "AUG_PROJ_BOUNCE", Carrier.Spell1); Place(p, "AUG_PROJ_BIG", Carrier.Spell1); Place(p, "AUG_MELEE_ARC", Carrier.Strike);
                Place(p, "AUG_DASH_GUARD", Carrier.Dash); Place(p, "AUG_DASH_MINE", Carrier.Dash); // the dash is full
                Place(p, "AUG_PRISM_ECHO", Carrier.Spell1); p.Loadout.Acquire(Aug("AUG_STAT_TURBO"));
            }, out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(12, changes.Count, "six cards out, six in");
            var held = Held(s.World.GetPlayer(0));
            Assert.AreEqual(7, held.Count);
            Assert.AreEqual(6, held.Count(h => h.card.rarity.id == Gold));
            Assert.AreEqual(1, held.Count(h => h.card.id == "AUG_PRISM_ECHO"));
        }

        [Test]
        public void BlankPage_SpellCardsGoUpOneRank_TheOthersStay([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.BlankPage, seed, (p, _) =>
            {
                Place(p, "AUG_PROJ_BOUNCE", Carrier.Spell1); Place(p, "AUG_PROJ_MULTI", Carrier.Spell1); Place(p, "AUG_PRISM_ECHO", Carrier.Spell1);
                Place(p, "AUG_MELEE_ARC", Carrier.Strike);
            }, out var meta);
            var changes = Take(s, meta);
            CollectionAssert.AreEqual(new[] { false, false, false, true, true, true }, changes.Select(c => c.Gained));
            CollectionAssert.AreEquivalent(new[] { Gold, Prismatic, Prismatic }, changes.Where(c => c.Gained).Select(c => c.Card.rarity.id));
            CollectionAssert.IsEmpty(changes.Where(c => c.Gained).Select(c => c.Card).Intersect(changes.Where(c => !c.Gained).Select(c => c.Card)), "an erased card does not come back");
            Assert.IsNotNull(s.World.GetPlayer(0).Kit.Loadout(Carrier.Strike).Find(Aug("AUG_MELEE_ARC")));
        }

        [Test]
        public void TwoQuills_GivesTwoInterdites_OnTwoSpells([NUnit.Framework.Range(1, 5)] int seed)
        {
            var s = Offer(MetaCardKind.TwoQuills, seed, (p, _) => p.Kit.SetSpell(1, KitCatalog.Spells().Last(x => x.form == SpellForm.Projectile)), out var meta);
            var changes = Take(s, meta);
            Assert.AreEqual(2, changes.Count);
            Assert.AreNotSame(changes[0].Card, changes[1].Card);
            Assert.AreNotEqual(changes[0].Carrier, changes[1].Carrier);
            foreach (var c in changes) Assert.IsTrue(c.Gained && c.Card.rarity.id == Prismatic && Carriers.IsSpell(c.Carrier));
        }

        [Test]
        public void TheDraftWaits_SoTheResultCanBeRead()
        {
            var s = Offer(MetaCardKind.RoughDraft, 1, null, out var meta);
            var other = s.Round.GetDraft(1);
            Assert.IsTrue(s.Round.ChooseDraftCard(1, other.Cards.ToList().FindIndex(c => c != meta && !c.transformation || c == meta)));
            if (other.Step == DraftStep.Carrier) Assert.IsTrue(s.Round.ChooseCarrier(1, s.World.GetPlayer(1).Kit.FirstFree(other.Chosen)));
            Take(s, meta);
            Assert.Greater(s.Round.MetaHoldLeft, 0f);
            for (int i = 0; i < 100; i++) s.Tick();
            Assert.AreEqual(RoundPhase.Draft, s.Round.Phase, "2 s later: still readable");
            for (int i = 0; i < 40; i++) s.Tick();
            Assert.AreNotEqual(RoundPhase.Draft, s.Round.Phase);
        }
    }
}
