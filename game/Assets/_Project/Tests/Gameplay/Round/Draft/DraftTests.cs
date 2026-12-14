using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public class DraftTests
    {
        const float Dt = 0.02f;

        sealed class RoundLog : IRoundEventSink
        {
            public readonly List<RoundEvent> Events = new List<RoundEvent>();
            public void OnRoundEvent(in RoundEvent e) => Events.Add(e);
            public int Count(RoundEventKind kind)
            {
                int n = 0;
                for (int i = 0; i < Events.Count; i++) if (Events[i].Kind == kind) n++;
                return n;
            }
        }

        sealed class TerrainProbe : IGroundProbe
        {
            readonly ITerrain _terrain;
            public TerrainProbe(ITerrain terrain) { _terrain = terrain; }
            public bool HasGround(Vector3 p) => _terrain.TryGetGroundHeight(p.x, p.z, out _);
        }

        static RarityDefinition Rarity(string id, float weight, bool malus = false, int cap = 3)
        {
            var r = ScriptableObject.CreateInstance<RarityDefinition>();
            r.id = id;
            r.offerWeight = weight;
            r.isMalus = malus;
            r.maxLevelCap = cap;
            return r;
        }

        static AugmentationDefinition Aug(string id, RarityDefinition rarity, int maxLevel = 3)
        {
            var a = ScriptableObject.CreateInstance<AugmentationDefinition>();
            a.id = id;
            a.rarity = rarity;
            a.maxLevel = maxLevel;
            return a;
        }

        static List<AugmentationDefinition> Pool(RarityDefinition silver, RarityDefinition gold, int silverCount, int goldCount)
        {
            var list = new List<AugmentationDefinition>();
            for (int i = 0; i < silverCount; i++) list.Add(Aug("AUG_S" + i, silver));
            for (int i = 0; i < goldCount; i++) list.Add(Aug("AUG_G" + i, gold));
            return list;
        }

        static AugmentationLoadout EmptyLoadout() => new AugmentationLoadout(0, new StatSheet());

        static readonly string[] NoExclusion = new string[0];

        [Test]
        public void Draw_GivesThreeCardsWithoutDuplicate()
        {
            var pool = Pool(Rarity("RAR_SILVER", 60f), Rarity("RAR_GOLD", 30f), 4, 4);
            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            for (int seed = 0; seed < 200; seed++)
            {
                service.Draw(pool, EmptyLoadout(), (ulong)seed, NoExclusion, null, cards);
                Assert.AreEqual(3, cards.Count);
                Assert.AreNotSame(cards[0], cards[1]);
                Assert.AreNotSame(cards[0], cards[2]);
                Assert.AreNotSame(cards[1], cards[2]);
            }
        }

        [Test]
        public void Draw_FewerCandidatesThanCards_GivesWhatExists()
        {
            var pool = Pool(Rarity("RAR_SILVER", 60f), Rarity("RAR_GOLD", 30f), 2, 0);
            var cards = new List<AugmentationDefinition>();
            new DraftService().Draw(pool, EmptyLoadout(), 1UL, NoExclusion, null, cards);
            Assert.AreEqual(2, cards.Count);
        }

        [Test]
        public void Draw_SilverComesOutMoreOftenThanGold()
        {
            var pool = Pool(Rarity("RAR_SILVER", 60f), Rarity("RAR_GOLD", 30f), 5, 5);
            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            int silver = 0, gold = 0;
            for (int seed = 0; seed < 2000; seed++)
            {
                service.Draw(pool, EmptyLoadout(), (ulong)seed, NoExclusion, null, cards);
                for (int i = 0; i < cards.Count; i++)
                    if (cards[i].rarity.id == "RAR_SILVER") silver++; else gold++;
            }
            Assert.Greater(silver, gold);
            Assert.Greater(gold, 0);
        }

        [Test]
        public void Draw_SameSeedSameCards_DifferentSeedsVary()
        {
            var pool = Pool(Rarity("RAR_SILVER", 60f), Rarity("RAR_GOLD", 30f), 6, 6);
            var service = new DraftService();
            var a = new List<AugmentationDefinition>();
            var b = new List<AugmentationDefinition>();
            service.Draw(pool, EmptyLoadout(), 42UL, NoExclusion, null, a);
            service.Draw(pool, EmptyLoadout(), 42UL, NoExclusion, null, b);
            CollectionAssert.AreEqual(a, b);
            bool varied = false;
            for (ulong seed = 0; seed < 20 && !varied; seed++)
            {
                service.Draw(pool, EmptyLoadout(), seed, NoExclusion, null, b);
                varied = !a.Equals(b) && (a[0] != b[0] || a[1] != b[1] || a[2] != b[2]);
            }
            Assert.IsTrue(varied);
        }

        [Test]
        public void Draw_ExcludesMaxLevelPrismaticAndMalus()
        {
            var silver = Rarity("RAR_SILVER", 60f);
            var pool = Pool(silver, Rarity("RAR_GOLD", 30f), 3, 0);
            var maxed = pool[0];
            var prismatic = Aug("AUG_P", Rarity("RAR_PRISMATIC", 10f, cap: 1), 1);
            var malus = Aug("AUG_M", Rarity("RAR_MALUS", 50f, malus: true, cap: 1), 1);
            pool.Add(prismatic);
            pool.Add(malus);
            var loadout = EmptyLoadout();
            for (int i = 0; i < 3; i++) loadout.Acquire(maxed);
            Assert.IsTrue(loadout.Find(maxed).IsMaxLevel);

            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            var excluded = new[] { "RAR_PRISMATIC" };
            for (int seed = 0; seed < 100; seed++)
            {
                service.Draw(pool, loadout, (ulong)seed, excluded, null, cards);
                Assert.AreEqual(2, cards.Count); // 2 silver left, nothing else eligible
                CollectionAssert.DoesNotContain(cards, maxed);
                CollectionAssert.DoesNotContain(cards, prismatic);
                CollectionAssert.DoesNotContain(cards, malus);
            }
        }

        // ---- Round loop ----

        sealed class Sim
        {
            public GameplayWorld World;
            public RoundController Round;
            public RoundTuning Tuning;
            public RoundLog Log = new RoundLog();
            public List<AugmentationDefinition> Pool;

            public static Sim Create(int roundsToWin = 3, bool draft = true, float timeout = 2f)
            {
                var s = new Sim();
                const int size = 14;
                var kinds = new TerrainCellKind[size * size];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
                var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
                s.World = GameplayTestFactory.World(new TerrainProbe(terrain), new RecordingGameplaySink());
                s.Tuning = ScriptableObject.CreateInstance<RoundTuning>();
                s.Tuning.countdownDuration = 1f;
                s.Tuning.roundEndPause = 1f;
                s.Tuning.roundsToWin = roundsToWin;
                s.Tuning.draftEnabled = draft;
                s.Tuning.draftTimeout = timeout;
                var pt = GameplayTestFactory.Tuning();
                for (int i = 0; i < 2; i++) s.World.AddPlayer(pt, Vector3.zero);
                s.World.Terrain = terrain;
                s.Round = new RoundController(s.World, s.Tuning, s.Log);
                s.Pool = Pool(Rarity("RAR_SILVER", 60f), Rarity("RAR_GOLD", 30f), 4, 2);
                s.Round.ConfigureDraft(s.Pool, 1234);
                return s;
            }

            public void Start() =>
                Round.StartMatch(new[] { new Vector3(2f, 0f, 3f), new Vector3(10f, 0f, 3f) }, new[] { 0, 1 });

            public void Tick(int n = 1)
            {
                for (int i = 0; i < n; i++) { World.Step(Dt); Round.Step(Dt); }
            }

            public void TickUntil(System.Func<bool> done, int max = 20000)
            {
                int n = 0;
                while (!done() && n < max) { Tick(); n++; }
                Assert.Less(n, max, "condition never reached (phase " + Round.Phase + ")");
            }

            public void Kill(int id) =>
                World.ApplyHit(null, World.GetPlayer(id), GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));

            public void FinishFirstRound()
            {
                TickUntil(() => Round.Phase == RoundPhase.Active);
                Kill(1);
                TickUntil(() => Round.Phase == RoundPhase.Draft);
            }
        }

        [Test]
        public void Loop_RoundThenDraftThenRound_LoadoutKeepsTheCard()
        {
            var s = Sim.Create();
            s.Start();
            s.FinishFirstRound();
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.DraftOpened));
            Assert.AreEqual(3, s.Round.GetDraft(0).Cards.Count);

            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(2, s.Round.RoundNumber);
            Assert.AreEqual(2, s.Log.Count(RoundEventKind.DraftCardChosen));
            var first0 = s.Round.GetDraft(0).Cards[0];
            Assert.IsTrue(s.World.GetPlayer(0).Loadout.Owns(first0), "default chooser = first card");
            Assert.AreEqual(1, s.World.GetPlayer(0).Loadout.Instances.Count);

            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            Assert.IsTrue(s.World.GetPlayer(0).Loadout.Owns(first0), "kept in the next round");
        }

        [Test]
        public void Loop_SameSeedGivesSameDraft()
        {
            var a = Sim.Create(); a.Start(); a.FinishFirstRound();
            var b = Sim.Create(); b.Start(); b.FinishFirstRound();
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.Round.GetDraft(0).Cards[i].id, b.Round.GetDraft(0).Cards[i].id);
        }

        [Test]
        public void Manual_WaitsForChoice_ThenAppliesIt()
        {
            var s = Sim.Create(timeout: 30f);
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            s.FinishFirstRound();
            s.Tick(100);
            Assert.AreEqual(RoundPhase.Draft, s.Round.Phase);
            Assert.IsFalse(s.Round.ChooseDraftCard(0, 3));
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 2));
            Assert.IsFalse(s.Round.ChooseDraftCard(0, 1), "already chosen");
            s.Tick(5);
            Assert.AreEqual(RoundPhase.Draft, s.Round.Phase, "player 1 still has to choose");
            Assert.IsTrue(s.Round.ChooseDraftCard(1, 0));
            s.Tick(2);
            Assert.AreEqual(RoundPhase.Countdown, s.Round.Phase);
            Assert.IsTrue(s.World.GetPlayer(0).Loadout.Owns(s.Round.GetDraft(0).Cards[2]));
        }

        [Test]
        public void Manual_Timeout_AppliesAutoChoice()
        {
            var s = Sim.Create(timeout: 2f);
            s.Round.SetDraftManual(0, true);
            s.Start();
            s.FinishFirstRound();
            s.Tick(50); // 1 s
            Assert.AreEqual(RoundPhase.Draft, s.Round.Phase);
            Assert.IsFalse(s.Round.GetDraft(0).HasChosen);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.IsTrue(s.Round.GetDraft(0).HasChosen);
            Assert.IsTrue(s.World.GetPlayer(0).Loadout.Owns(s.Round.GetDraft(0).Cards[0]));
        }

        [Test]
        public void PlayerRemovedDuringDraft_DoesNotBlock_AndMatchEndsWhenAlone()
        {
            var s = Sim.Create(timeout: 30f);
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            s.FinishFirstRound();
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 0));
            s.World.RemovePlayer(1);
            s.Tick(3);
            Assert.AreEqual(RoundPhase.MatchEnd, s.Round.Phase);
            Assert.AreEqual(0, s.Round.MatchWinnerId);
        }

        [Test]
        public void NoDraftAfterTheMatchEnds()
        {
            var s = Sim.Create(roundsToWin: 1);
            s.Start();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(1);
            s.TickUntil(() => s.Round.Phase == RoundPhase.MatchEnd);
            s.Tick(500);
            Assert.AreEqual(RoundPhase.MatchEnd, s.Round.Phase);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.DraftOpened));
        }

        [Test]
        public void DraftDisabled_GoesStraightToNextRound()
        {
            var s = Sim.Create(draft: false);
            s.Start();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(1);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown && s.Round.RoundNumber == 2);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.DraftOpened));
            Assert.AreEqual(0, s.World.GetPlayer(0).Loadout.Instances.Count);
        }

        [Test]
        public void TakingAnOwnedAugmentationAgain_LevelsItUp()
        {
            var s = Sim.Create();
            var only = Aug("AUG_ONLY", Rarity("RAR_SILVER", 60f), 3);
            s.Round.ConfigureDraft(new List<AugmentationDefinition> { only }, 7);
            s.Start();
            s.FinishFirstRound();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(1);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(2, s.World.GetPlayer(0).Loadout.Find(only).Level);
        }
    }
}
