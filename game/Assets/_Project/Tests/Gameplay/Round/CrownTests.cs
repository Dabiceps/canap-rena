using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Crown vote, malus expiry, prime, rarities by round, prismatic round, reroll, 4 cards (J2 pass 1, block A).</summary>
    public class CrownTests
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
            public RoundEvent Last(RoundEventKind kind)
            {
                for (int i = Events.Count - 1; i >= 0; i--) if (Events[i].Kind == kind) return Events[i];
                Assert.Fail("no event " + kind);
                return default;
            }
        }

        sealed class TerrainProbe : IGroundProbe
        {
            readonly ITerrain _terrain;
            public TerrainProbe(ITerrain terrain) { _terrain = terrain; }
            public bool HasGround(Vector3 p) => _terrain.TryGetGroundHeight(p.x, p.z, out _);
        }

        static RarityDefinition Rarity(string id, float weight, bool malus = false, int cap = 3, bool fusion = false)
        {
            var r = ScriptableObject.CreateInstance<RarityDefinition>();
            r.id = id;
            r.offerWeight = weight;
            r.isMalus = malus;
            r.maxLevelCap = cap;
            r.requiresFusionParents = fusion;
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

        static readonly RarityDefinition Silver = Rarity("RAR_SILVER", 60f);
        static readonly RarityDefinition Gold = Rarity("RAR_GOLD", 30f);
        static readonly RarityDefinition Prismatic = Rarity("RAR_PRISMATIC", 10f, cap: 1);
        static readonly RarityDefinition MalusRarity = Rarity("RAR_MALUS", 0f, malus: true, cap: 1);
        static readonly RarityDefinition FusionRarity = Rarity("RAR_FUSION", 10f, cap: 1, fusion: true);

        static List<AugmentationDefinition> Pool(int silver, int gold, int prismatic, int malus)
        {
            var list = new List<AugmentationDefinition>();
            for (int i = 0; i < silver; i++) list.Add(Aug("AUG_S" + i, Silver));
            for (int i = 0; i < gold; i++) list.Add(Aug("AUG_G" + i, Gold));
            for (int i = 0; i < prismatic; i++) list.Add(Aug("AUG_P" + i, Prismatic, 1));
            for (int i = 0; i < malus; i++) list.Add(Aug("MAL_" + i, MalusRarity, 1));
            return list;
        }

        static readonly Vector3[] Spawns =
        {
            new Vector3(2f, 0f, 3f), new Vector3(10f, 0f, 3f), new Vector3(2f, 0f, 10f), new Vector3(10f, 0f, 10f),
        };

        sealed class Sim
        {
            public GameplayWorld World;
            public RoundController Round;
            public RoundTuning Tuning;
            public RoundLog Log = new RoundLog();
            public List<AugmentationDefinition> Candidates;
            int _players;

            public static Sim Create(int players, bool draft = false, int seed = 4242, List<AugmentationDefinition> candidates = null,
                int roundsToWin = 20)
            {
                var s = new Sim { _players = players };
                const int size = 14;
                var kinds = new TerrainCellKind[size * size];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
                var terrain = new GridTerrain(size, size, kinds, new int[size * size]);
                s.World = GameplayTestFactory.World(new TerrainProbe(terrain), new RecordingGameplaySink());
                s.Tuning = ScriptableObject.CreateInstance<RoundTuning>();
                s.Tuning.countdownDuration = 0.1f;
                s.Tuning.roundEndPause = 0.1f;
                s.Tuning.roundsToWin = roundsToWin;
                s.Tuning.draftEnabled = draft;
                s.Tuning.draftTimeout = 1f;
                s.Tuning.voteDuration = 1f;
                s.Tuning.voteResultHold = 0.2f;
                var pt = GameplayTestFactory.Tuning();
                for (int i = 0; i < players; i++) s.World.AddPlayer(pt, Vector3.zero);
                s.World.Terrain = terrain;
                s.Round = new RoundController(s.World, s.Tuning, s.Log);
                s.Candidates = candidates ?? Pool(4, 3, 2, 4);
                s.Round.ConfigureDraft(s.Candidates, seed);
                return s;
            }

            public void Start()
            {
                var ids = new List<int>();
                for (int i = 0; i < _players; i++) ids.Add(i);
                Round.StartMatch(Spawns, ids);
            }

            public void Tick(int n = 1)
            {
                for (int i = 0; i < n; i++) { World.Step(Dt); Round.Step(Dt); }
            }

            public void TickUntil(System.Func<bool> done, int max = 20000)
            {
                int n = 0;
                while (!done() && n < max) { Tick(); n++; }
                Assert.Less(n, max, "condition never reached (phase " + Round.Phase + ", round " + Round.RoundNumber + ")");
            }

            public void Kill(int id, int attacker = -1) =>
                World.ApplyHit(null, World.GetPlayer(id), GameplayTestFactory.Hit(attacker, 9999f, 0f, Vector3.forward));

            public void TickUntilFight() => TickUntil(() => Round.Phase == RoundPhase.Active);

            /// <summary>Plays one round won by <paramref name="winner"/> (everybody else killed by them), stops at its RoundEnd.</summary>
            public void PlayRound(int winner)
            {
                TickUntilFight();
                for (int i = 0; i < _players; i++) if (i != winner) Kill(i, winner);
                TickUntil(() => Round.Phase == RoundPhase.RoundEnd || Round.Phase == RoundPhase.MatchEnd);
            }

            public void PlayRoundDrawn()
            {
                TickUntilFight();
                for (int i = 0; i < _players; i++) Kill(i);
                TickUntil(() => Round.Phase == RoundPhase.RoundEnd);
            }

            /// <summary>Three rounds won by <paramref name="winner"/>, until the vote opens (the crown comes at round 3).</summary>
            public void GetToFirstVote(int winner = 0)
            {
                for (int r = 0; r < 3; r++) PlayRound(winner);
                TickUntil(() => Round.Phase == RoundPhase.Vote);
            }

            public void Give(int playerId, AugmentationDefinition def) => World.GetPlayer(playerId).Loadout.Acquire(def);

            public int IndexOfCard(bool malus)
            {
                for (int i = 0; i < Round.VoteCards.Count; i++) if (Round.VoteCards[i].IsMalus == malus) return i;
                return -1;
            }

            public AugmentationDefinition Def(string id)
            {
                for (int i = 0; i < Candidates.Count; i++) if (Candidates[i].id == id) return Candidates[i];
                return null;
            }
        }

        // ---- Crown threshold ----

        [Test]
        public void Crown_NotBeforeRound3_EvenWithTheStreak()
        {
            var s = Sim.Create(4);
            s.Start();
            s.PlayRound(0);
            s.PlayRound(0); // 2 wins = the threshold with 4 players, but round 2 < 3
            Assert.AreEqual(-1, s.Round.CrownHolder);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.CrownAwarded));
            s.TickUntilFight();
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.VoteOpened));
        }

        [Test]
        public void Crown_ThreePlayers_TwoWinsInARowAtRound3()
        {
            var s = Sim.Create(3);
            s.Start();
            s.PlayRound(1);
            s.PlayRound(0);
            Assert.AreEqual(-1, s.Round.CrownHolder);
            s.PlayRound(0);
            Assert.AreEqual(0, s.Round.CrownHolder);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.CrownAwarded));
            Assert.AreEqual(0, s.Log.Last(RoundEventKind.CrownAwarded).PlayerId);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Vote);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.VoteOpened));
        }

        [Test]
        public void Crown_FourPlayers_ThresholdIsTwoToo()
        {
            var s = Sim.Create(4);
            s.Start();
            s.PlayRound(2);
            s.PlayRound(1);
            s.PlayRound(1);
            Assert.AreEqual(1, s.Round.CrownHolder);
        }

        [Test]
        public void Crown_Duel_NeedsThreeWinsInARow()
        {
            var s = Sim.Create(2);
            s.Start();
            s.PlayRound(1);
            s.PlayRound(0);
            s.PlayRound(0); // round 3, streak 2 < 3
            Assert.AreEqual(-1, s.Round.CrownHolder);
            s.PlayRound(0); // round 4, streak 3
            Assert.AreEqual(0, s.Round.CrownHolder);
        }

        [Test]
        public void Crown_LostWhenTheHolderDoesNotWin_AndWhenTheRoundIsDrawn()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.PlayRound(1);
            Assert.AreEqual(-1, s.Round.CrownHolder);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.CrownLost));

            var d = Sim.Create(3);
            d.Start();
            d.GetToFirstVote();
            d.TickUntil(() => d.Round.Phase == RoundPhase.Countdown);
            d.PlayRoundDrawn();
            Assert.AreEqual(-1, d.Round.CrownHolder, "a draw is not a win");
            Assert.AreEqual(0, d.Round.GetStreak(0));
        }

        [Test]
        public void Crown_HolderWinsAgain_NewVoteAfterEachWin()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.PlayRound(0);
            Assert.AreEqual(0, s.Round.CrownHolder);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Vote);
            Assert.AreEqual(2, s.Log.Count(RoundEventKind.VoteOpened));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.CrownAwarded), "still the same crown");
        }

        [Test]
        public void Vote_NeverAfterTheMatchEnds()
        {
            var s = Sim.Create(2, roundsToWin: 3);
            s.Start();
            s.PlayRound(1);
            s.PlayRound(1);
            s.PlayRound(0);
            s.PlayRound(0);
            s.PlayRound(0); // 3rd win in a row (the crown threshold in a duel) but also the match target: no vote
            Assert.AreEqual(RoundPhase.MatchEnd, s.Round.Phase);
            s.Tick(300);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.VoteOpened));
        }

        // ---- Vote cards ----

        [Test]
        public void Vote_FourCards_TwoAugmentationsOfTheHolderAndTwoMalus()
        {
            var s = Sim.Create(3);
            s.Start();
            s.Give(0, s.Def("AUG_S0"));
            s.Give(0, s.Def("AUG_S1"));
            s.GetToFirstVote();
            Assert.AreEqual(4, s.Round.VoteCards.Count);
            int malus = 0;
            for (int i = 0; i < 4; i++)
            {
                var card = s.Round.VoteCards[i];
                if (card.IsMalus) { malus++; StringAssert.StartsWith("MAL_", card.AugmentationId); }
                else Assert.IsTrue(card.AugmentationId == "AUG_S0" || card.AugmentationId == "AUG_S1");
            }
            Assert.AreEqual(2, malus);
            Assert.Greater(s.Round.VoteTimeLeft, 0.5f);
        }

        [Test]
        public void Vote_OffersGoldAndPrismaticBeforeSilver()
        {
            var s = Sim.Create(3);
            s.Start();
            s.Give(0, s.Def("AUG_S0"));
            s.Give(0, s.Def("AUG_S1"));
            s.Give(0, s.Def("AUG_G0"));
            s.Give(0, s.Def("AUG_P0"));
            s.GetToFirstVote();
            var ids = new HashSet<string>();
            for (int i = 0; i < 4; i++) if (!s.Round.VoteCards[i].IsMalus) ids.Add(s.Round.VoteCards[i].AugmentationId);
            CollectionAssert.AreEquivalent(new[] { "AUG_G0", "AUG_P0" }, ids);
        }

        [Test]
        public void Vote_NoRemovableAugmentation_FourMalus()
        {
            var s = Sim.Create(3, candidates: Pool(0, 0, 0, 5));
            s.Start();
            s.GetToFirstVote();
            Assert.AreEqual(4, s.Round.VoteCards.Count);
            for (int i = 0; i < 4; i++) Assert.IsTrue(s.Round.VoteCards[i].IsMalus);
        }

        [Test]
        public void Vote_MalusAlreadyCarriedIsNotOfferedAgain()
        {
            var s = Sim.Create(3, candidates: Pool(0, 0, 0, 5));
            s.Start();
            s.Give(0, s.Def("MAL_0"));
            s.GetToFirstVote();
            for (int i = 0; i < s.Round.VoteCards.Count; i++) Assert.AreNotEqual("MAL_0", s.Round.VoteCards[i].AugmentationId);
        }

        // ---- Vote result ----

        [Test]
        public void Vote_Majority_AppliesTheMalusToTheHolder_WithItsDuration()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            int card = s.IndexOfCard(malus: true);
            string id = s.Round.VoteCards[card].AugmentationId;
            s.Round.CastVote(1, card);
            s.Round.CastVote(2, card);
            s.TickUntil(() => s.Log.Count(RoundEventKind.VoteResolved) == 1);
            var e = s.Log.Last(RoundEventKind.VoteResolved);
            Assert.AreEqual(card, e.CardIndex);
            Assert.AreEqual(0, e.Amount, "no tie");
            Assert.AreEqual(id, e.AugmentationId);
            var instance = s.World.GetPlayer(0).Loadout.Find(s.Def(id));
            Assert.IsNotNull(instance);
            Assert.AreEqual(s.Tuning.maxMalusRounds, instance.RoundsLeft);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
        }

        [Test]
        public void Vote_Majority_RemovesTheAugmentation()
        {
            var s = Sim.Create(3);
            s.Start();
            s.Give(0, s.Def("AUG_S0"));
            s.Give(0, s.Def("AUG_S1"));
            s.GetToFirstVote();
            int card = s.IndexOfCard(malus: false);
            var def = s.Def(s.Round.VoteCards[card].AugmentationId);
            Assert.IsTrue(s.World.GetPlayer(0).Loadout.Owns(def));
            s.Round.CastVote(1, card);
            s.Round.CastVote(2, card);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.IsFalse(s.World.GetPlayer(0).Loadout.Owns(def));
        }

        [Test]
        public void Vote_ChangingTheVoteCounts_LastOneWins_HolderAndBadIndexIgnored()
        {
            var s = Sim.Create(3);
            s.Start();
            s.Round.CastVote(1, 0); // no vote open
            Assert.AreEqual(-1, s.Round.GetVoteOf(1));
            s.GetToFirstVote();
            s.Round.CastVote(0, 1); // the holder never votes
            Assert.AreEqual(-1, s.Round.GetVoteOf(0));
            s.Round.CastVote(1, 0);
            s.Round.CastVote(1, 3);
            Assert.AreEqual(3, s.Round.GetVoteOf(1));
            s.Round.CastVote(1, 4); // bad index
            Assert.AreEqual(3, s.Round.GetVoteOf(1));
            s.Round.CastVote(2, 3);
            s.TickUntil(() => s.Log.Count(RoundEventKind.VoteResolved) == 1);
            Assert.AreEqual(3, s.Log.Last(RoundEventKind.VoteResolved).CardIndex);
            s.Round.CastVote(2, 0);
            Assert.AreEqual(3, s.Round.GetVoteOf(2), "closed after the result");
        }

        [Test]
        public void Vote_AlwaysFullDuration_EvenWhenEverybodyVoted()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            s.Round.CastVote(1, 0);
            s.Round.CastVote(2, 0);
            s.Tick(25); // 0.5 s
            Assert.AreEqual(RoundPhase.Vote, s.Round.Phase);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.VoteResolved));
            s.TickUntil(() => s.Log.Count(RoundEventKind.VoteResolved) == 1);
        }

        [Test]
        public void Vote_Tie_IsDrawnBySeed_AndNoVoteDrawsAmongAllCards()
        {
            int[] chosen = new int[2];
            for (int run = 0; run < 2; run++)
            {
                var s = Sim.Create(3, seed: 77);
                s.Start();
                s.GetToFirstVote();
                s.Round.CastVote(1, 1);
                s.Round.CastVote(2, 2);
                s.TickUntil(() => s.Log.Count(RoundEventKind.VoteResolved) == 1);
                var e = s.Log.Last(RoundEventKind.VoteResolved);
                Assert.AreEqual(1, e.Amount);
                Assert.IsTrue(e.CardIndex == 1 || e.CardIndex == 2);
                chosen[run] = e.CardIndex;
            }
            Assert.AreEqual(chosen[0], chosen[1], "same seed, same draw");

            var n = Sim.Create(3);
            n.Start();
            n.GetToFirstVote();
            n.TickUntil(() => n.Log.Count(RoundEventKind.VoteResolved) == 1);
            Assert.AreEqual(1, n.Log.Last(RoundEventKind.VoteResolved).Amount, "nobody voted: draw");
        }

        [Test]
        public void Vote_Duel_TheOnlyVoterDecidesAlone()
        {
            var s = Sim.Create(2);
            s.Start();
            s.PlayRound(1);
            s.PlayRound(0);
            s.PlayRound(0);
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Vote);
            s.Round.CastVote(1, 2);
            s.TickUntil(() => s.Log.Count(RoundEventKind.VoteResolved) == 1);
            var e = s.Log.Last(RoundEventKind.VoteResolved);
            Assert.AreEqual(2, e.CardIndex);
            Assert.AreEqual(0, e.Amount);
        }

        [Test]
        public void Vote_FusionRemoved_GivesBackOneParent()
        {
            var a = Aug("AUG_A", Silver);
            var b = Aug("AUG_B", Silver);
            var fusion = Aug("AUG_AB", FusionRarity, 1);
            fusion.fusionParents.Add(a);
            fusion.fusionParents.Add(b);
            var candidates = Pool(0, 0, 0, 4);
            candidates.Add(fusion);
            var s = Sim.Create(3, candidates: candidates);
            s.Start();
            s.Give(0, fusion);
            s.GetToFirstVote();
            int card = s.IndexOfCard(malus: false);
            Assert.AreEqual("AUG_AB", s.Round.VoteCards[card].AugmentationId);
            s.Round.CastVote(1, card);
            s.Round.CastVote(2, card);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            var loadout = s.World.GetPlayer(0).Loadout;
            Assert.IsFalse(loadout.Owns(fusion));
            Assert.AreNotEqual(loadout.Owns(a), loadout.Owns(b), "exactly one parent");
        }

        // ---- Malus expiry ----

        [Test]
        public void Loadout_TemporaryAugmentation_EndsAfterItsRounds_OrAtOnceOnALostRound()
        {
            var malus = Aug("MAL_X", MalusRarity, 1);
            var loadout = new AugmentationLoadout(0, new StatSheet());
            var expired = new List<AugmentationDefinition>();
            loadout.AcquireTemporary(malus, 2);
            loadout.EndRound(true, expired);
            Assert.IsTrue(loadout.Owns(malus));
            Assert.AreEqual(1, loadout.Find(malus).RoundsLeft);
            loadout.EndRound(true, expired);
            Assert.IsFalse(loadout.Owns(malus), "2 rounds at most");
            CollectionAssert.AreEqual(new[] { malus }, expired);

            loadout.AcquireTemporary(malus, 2);
            expired.Clear();
            loadout.EndRound(false, expired);
            Assert.IsFalse(loadout.Owns(malus), "lost round: gone at once");
            Assert.AreEqual(1, expired.Count);

            var permanent = Aug("AUG_KEEP", Silver);
            loadout.Acquire(permanent);
            loadout.EndRound(false, expired);
            Assert.IsTrue(loadout.Owns(permanent), "only temporary instances expire");
        }

        [Test]
        public void Malus_StaysAfterAWonRound_EndsWhenTheHolderLoses()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            int card = s.IndexOfCard(malus: true);
            var malus = s.Def(s.Round.VoteCards[card].AugmentationId);
            s.Round.CastVote(1, card);
            s.Round.CastVote(2, card);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            var loadout = s.World.GetPlayer(0).Loadout;
            s.PlayRound(0); // the holder wins again: one round used, the malus stays
            Assert.IsTrue(loadout.Owns(malus));
            Assert.AreEqual(1, loadout.Find(malus).RoundsLeft);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.MalusExpired));
            s.TickUntil(() => s.Round.Phase == RoundPhase.Vote);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.PlayRound(2); // loses: the malus goes at once
            Assert.IsFalse(loadout.Owns(malus));
            bool expired = false;
            for (int i = 0; i < s.Log.Events.Count; i++)
            {
                var e = s.Log.Events[i];
                expired |= e.Kind == RoundEventKind.MalusExpired && e.AugmentationId == malus.id && e.PlayerId == 0;
            }
            Assert.IsTrue(expired, "MalusExpired announced for the bearer");
            Assert.AreEqual(0, loadout.Instances.Count, "every temporary malus is gone");
        }

        // ---- Prime ----

        [Test]
        public void Prime_GoesToTheKillerOfTheHolder_RerollAndOneMoreCard()
        {
            var s = Sim.Create(3, draft: true);
            Weights(s.Tuning, 1f, 0f, 0f); // the bonus draw can only give the 4th card
            s.Start();
            s.GetToFirstVote();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(0, s.Round.CrownHolder);
            s.TickUntilFight();
            s.Kill(0, 1);
            s.Tick();
            s.Kill(1, 2);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.PrimeAwarded));
            var e = s.Log.Last(RoundEventKind.PrimeAwarded);
            Assert.AreEqual(1, e.PlayerId, "the killer");
            Assert.AreEqual(0, e.OtherId, "the holder");
            Assert.AreEqual(s.Tuning.rerollsPerMatch + 1, s.Round.RerollsLeft(1));
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(2));
            Assert.AreEqual(4, s.Round.GetDraft(1).Cards.Count, "3 + prime");
            Assert.AreEqual(3, s.Round.GetDraft(2).Cards.Count);
        }

        [Test]
        public void Prime_NotWithoutAKiller_NorForTheHolderOwnWin()
        {
            var s = Sim.Create(3);
            s.Start();
            s.GetToFirstVote();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            s.TickUntilFight();
            s.Kill(0); // fall without attacker
            s.Kill(1, 2);
            s.TickUntil(() => s.Round.Phase == RoundPhase.RoundEnd);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.PrimeAwarded));

            var w = Sim.Create(3);
            w.Start();
            w.GetToFirstVote();
            w.TickUntil(() => w.Round.Phase == RoundPhase.Countdown);
            w.PlayRound(0);
            Assert.AreEqual(0, w.Log.Count(RoundEventKind.PrimeAwarded));
        }

        // ---- Rarities ----

        static float Share(int round, string rarityId, int seeds = 4000)
        {
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            var pool = Pool(6, 6, 6, 0);
            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            var loadout = new AugmentationLoadout(0, new StatSheet());
            int hits = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                service.DrawByRarity(pool, loadout, (ulong)seed * 7919UL + 13UL, tuning.draftExcludedRarityIds, null, cards, 1,
                    tuning.BandFor(round), tuning.rarityTiers);
                if (cards[0].rarity.id == rarityId) hits++;
            }
            return hits / (float)seeds;
        }

        [Test]
        public void Rarity_WeightsFollowTheBandOfTheRound()
        {
            Assert.AreEqual(0.67f, Share(1, "RAR_SILVER"), 0.04f);
            Assert.AreEqual(0.03f, Share(1, "RAR_PRISMATIC"), 0.02f);
            Assert.AreEqual(0.44f, Share(2, "RAR_GOLD"), 0.04f);
            Assert.AreEqual(0.10f, Share(3, "RAR_PRISMATIC"), 0.04f);
            Assert.AreEqual(0.15f, Share(4, "RAR_PRISMATIC"), 0.04f);
            Assert.AreEqual(0.27f, Share(12, "RAR_SILVER"), 0.04f);
        }

        [Test]
        public void Rarity_EmptyRarityFallsBackToTheLowerOne()
        {
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            var loadout = new AugmentationLoadout(0, new StatSheet());
            var silverOnly = Pool(5, 0, 0, 0);
            for (int seed = 0; seed < 100; seed++)
            {
                service.DrawByRarity(silverOnly, loadout, (ulong)seed, tuning.draftExcludedRarityIds, null, cards, 3, tuning.BandFor(8), tuning.rarityTiers);
                Assert.AreEqual(3, cards.Count);
                for (int i = 0; i < 3; i++) Assert.AreEqual("RAR_SILVER", cards[i].rarity.id);
            }
            var goldNoPrismatic = Pool(5, 5, 0, 0);
            for (int seed = 0; seed < 100; seed++)
            {
                service.DrawByRarity(goldNoPrismatic, loadout, (ulong)seed, tuning.draftExcludedRarityIds, null, cards, 3, tuning.BandFor(8), tuning.rarityTiers);
                Assert.AreEqual(3, cards.Count);
                CollectionAssert.AllItemsAreUnique(cards);
            }
        }

        [Test]
        public void Rarity_PrismaticRound_EveryPlayerGetsAPrismaticCard()
        {
            var s = Sim.Create(2, draft: true);
            s.Tuning.prismaticRound = 2;
            s.Tuning.rarityBands = new[] { new RarityBand(1, new RarityWeight("RAR_SILVER", 1f)) };
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.PrismaticRound));
            s.PlayRound(1);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.PrismaticRound));
            for (int id = 0; id < 2; id++)
            {
                bool found = false;
                var cards = s.Round.GetDraft(id).Cards;
                for (int i = 0; i < cards.Count; i++) found |= cards[i].rarity.id == "RAR_PRISMATIC";
                Assert.IsTrue(found, "player " + id);
            }
        }

        [Test]
        public void Rarity_PrismaticRound_CarriesOverTheReroll()
        {
            var s = Sim.Create(2, draft: true, candidates: BigPool());
            s.Tuning.prismaticRound = 1;
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.IsTrue(s.Round.TryReroll(0));
            Assert.AreEqual("RAR_PRISMATIC", s.Round.GetDraft(0).Cards[0].rarity.id);
        }

        // ---- Reroll, 4 cards ----

        [Test]
        public void Reroll_OneByDefault_NewCardsWithNoDuplicateOfTheOldOffer()
        {
            var s = Sim.Create(2, draft: true);
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            Assert.AreEqual(1, s.Round.RerollsLeft(0));
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            var before = new List<AugmentationDefinition>(s.Round.GetDraft(0).Cards);
            Assert.IsTrue(s.Round.TryReroll(0));
            var after = s.Round.GetDraft(0).Cards;
            Assert.AreEqual(before.Count, after.Count);
            for (int i = 0; i < after.Count; i++) CollectionAssert.DoesNotContain(before, after[i]);
            CollectionAssert.AllItemsAreUnique(after);
            Assert.AreEqual(0, s.Round.RerollsLeft(0));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.Rerolled), "counted once");
            Assert.IsFalse(s.Round.TryReroll(0), "none left");
        }

        [Test]
        public void Reroll_Failed_SpendsNothing_KeepsTheOffer_AndNoEvent()
        {
            // Pool of exactly the 3 offered cards: nothing else to draw, the reroll fails.
            var s = Sim.Create(2, draft: true, candidates: Pool(3, 0, 0, 0));
            NoBonus(s.Tuning);
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            var before = new List<AugmentationDefinition>(s.Round.GetDraft(0).Cards);
            int left = s.Round.RerollsLeft(0);
            Assert.IsFalse(s.Round.TryReroll(0));
            Assert.IsFalse(s.Round.TryReroll(0), "still nothing to draw, still nothing spent");
            Assert.AreEqual(left, s.Round.RerollsLeft(0));
            CollectionAssert.AreEqual(before, s.Round.GetDraft(0).Cards);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.Rerolled));
        }

        [Test]
        public void Reroll_RefusedOutsideTheDraft_AndOnceChosen()
        {
            var s = Sim.Create(2, draft: true);
            s.Round.SetDraftManual(0, true);
            s.Start();
            Assert.IsFalse(s.Round.TryReroll(0), "not in the draft");
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 0));
            Assert.IsFalse(s.Round.TryReroll(0), "already chosen");
            Assert.AreEqual(1, s.Round.RerollsLeft(0), "nothing spent");
        }

        [Test]
        public void Draft_FirstEliminatedSeesFourCards()
        {
            var s = Sim.Create(2, draft: true);
            Weights(s.Tuning, 1f, 0f, 0f); // the bonus draw can only give the 4th card
            s.Start();
            s.PlayRound(0); // player 1 out first
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(3, s.Round.GetDraft(0).Cards.Count);
            Assert.AreEqual(4, s.Round.GetDraft(1).Cards.Count);
        }

        [Test]
        public void Draft_FirstEliminatedOfThree_IsTheOneWhoDiedFirst()
        {
            var s = Sim.Create(3, draft: true);
            Weights(s.Tuning, 1f, 0f, 0f); // the bonus draw can only give the 4th card
            s.Start();
            s.TickUntilFight();
            s.Kill(2, 0);
            s.Tick();
            s.Kill(1, 0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(4, s.Round.GetDraft(2).Cards.Count);
            Assert.AreEqual(3, s.Round.GetDraft(1).Cards.Count);
            Assert.AreEqual(3, s.Round.GetDraft(0).Cards.Count);
        }

        [Test]
        public void Draft_FirstEliminatedIsTheFirstToDieInTime_NotTheLowestId()
        {
            var s = Sim.Create(3, draft: true);
            Weights(s.Tuning, 1f, 0f, 0f); // the bonus draw can only give the 4th card
            s.Start();
            s.TickUntilFight();
            s.Kill(2, 0); // same frame: player 2 dies before player 1
            s.Kill(1, 0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(4, s.Round.GetDraft(2).Cards.Count, "first dead in time");
            Assert.AreEqual(3, s.Round.GetDraft(1).Cards.Count, "lower id but died second");
        }

        [Test]
        public void Draft_FirstEliminatedPlusPrime_TwoBonusDraws_AtMostOneFourthCard()
        {
            var s = Sim.Create(3, draft: true);
            Weights(s.Tuning, 1f, 0f, 0f); // the bonus draw can only give the 4th card
            s.Start();
            s.GetToFirstVote();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(0, s.Round.CrownHolder);
            s.TickUntilFight();
            s.Kill(1, 2);  // player 1 is out first
            s.Tick();
            s.Kill(0, 1);  // the holder falls to player 1's last hit: prime for 1, who is also the first out
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.PrimeAwarded));
            Assert.AreEqual(1, s.Log.Last(RoundEventKind.PrimeAwarded).PlayerId);
            Assert.AreEqual(4, s.Round.GetDraft(1).Cards.Count, "two bonus draws, but only one 4th card");
            int cards = 0, others = 0;
            for (int i = 0; i < s.Log.Events.Count; i++)
            {
                var e = s.Log.Events[i];
                if (e.Kind != RoundEventKind.DraftBonus || e.PlayerId != 1 || e.Round != s.Round.RoundNumber) continue; // this draft only (earlier rounds also gave bonuses)
                if (e.Amount == (int)DraftBonusKind.ExtraCard) cards++; else others++;
            }
            Assert.AreEqual(1, cards);
            Assert.AreEqual(1, others, "the second draw retired the 4th card and fell on another bonus");
            Assert.AreEqual(3, s.Round.GetDraft(2).Cards.Count);
        }

        [Test]
        public void Rarity_NoBand_StillDrawsDistinctCardsFromThePool()
        {
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            var service = new DraftService();
            var cards = new List<AugmentationDefinition>();
            var loadout = new AugmentationLoadout(0, new StatSheet());
            var pool = Pool(4, 4, 0, 0);
            for (int seed = 0; seed < 100; seed++)
            {
                service.DrawByRarity(pool, loadout, (ulong)seed, tuning.draftExcludedRarityIds, null, cards, 3, null, tuning.rarityTiers);
                Assert.AreEqual(3, cards.Count);
                CollectionAssert.AllItemsAreUnique(cards);
            }
        }

        // ---- Shared rarities, 3 cards, random bonus (J2 pass 2, block A) ----

        static void Weights(RoundTuning t, float card, float reroll, float up) =>
            t.draftBonusWeights = new[]
            {
                new DraftBonusWeight(DraftBonusKind.ExtraCard, card),
                new DraftBonusWeight(DraftBonusKind.FreeReroll, reroll),
                new DraftBonusWeight(DraftBonusKind.RarityUp, up),
            };

        static void NoBonus(RoundTuning t)
        {
            t.firstEliminatedBonuses = 0;
            t.primeBonuses = 0;
        }

        static List<AugmentationDefinition> BigPool() => Pool(14, 14, 14, 2);

        static int TierOf(RoundTuning t, AugmentationDefinition def) => System.Array.IndexOf(t.rarityTiers, def.rarity.id);

        [Test]
        public void Draft_NormalOffer_IsThreeCards()
        {
            var s = Sim.Create(3, draft: true, candidates: BigPool());
            NoBonus(s.Tuning);
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            for (int id = 0; id < 3; id++) Assert.AreEqual(3, s.Round.GetDraft(id).Cards.Count, "player " + id);
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.DraftBonus));
        }

        [Test]
        public void Rarity_SharedByAllPlayers_AtEachSlot_OverSeedsAndRounds()
        {
            bool augmentationsDiffered = false;
            for (int seed = 1; seed <= 12; seed++)
            {
                var s = Sim.Create(3, draft: true, seed: seed * 977, candidates: BigPool());
                NoBonus(s.Tuning);
                s.Tuning.prismaticRound = 0;
                s.Start();
                for (int round = 0; round < 6; round++)
                {
                    s.PlayRound(round % 3); // winners rotate: never a crown
                    s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                    var c0 = s.Round.GetDraft(0).Cards;
                    var c1 = s.Round.GetDraft(1).Cards;
                    var c2 = s.Round.GetDraft(2).Cards;
                    Assert.AreEqual(3, c0.Count);
                    for (int i = 0; i < 3; i++)
                    {
                        Assert.AreEqual(c0[i].rarity.id, c1[i].rarity.id, $"seed {seed} round {round} slot {i}");
                        Assert.AreEqual(c0[i].rarity.id, c2[i].rarity.id, $"seed {seed} round {round} slot {i}");
                        augmentationsDiffered |= c0[i] != c1[i] || c0[i] != c2[i];
                    }
                    s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
                }
            }
            Assert.IsTrue(augmentationsDiffered, "only the augmentation differs between players");
        }

        [Test]
        public void Rarity_PrismaticRound_FirstSlotIsPrismaticForEveryone()
        {
            var s = Sim.Create(3, draft: true, candidates: BigPool());
            NoBonus(s.Tuning);
            s.Tuning.prismaticRound = 1;
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            for (int id = 0; id < 3; id++) Assert.AreEqual("RAR_PRISMATIC", s.Round.GetDraft(id).Cards[0].rarity.id, "player " + id);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.PrismaticRound));
        }

        [Test]
        public void Bonus_ExtraCard_FirstEliminatedGetsAFourthCard_OthersKeepThree()
        {
            var s = Sim.Create(3, draft: true, candidates: BigPool());
            Weights(s.Tuning, 1f, 0f, 0f);
            s.Tuning.prismaticRound = 0;
            s.Start();
            s.TickUntilFight();
            s.Kill(2, 0);
            s.Tick();
            s.Kill(1, 0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(4, s.Round.GetDraft(2).Cards.Count);
            Assert.AreEqual(3, s.Round.GetDraft(1).Cards.Count);
            Assert.AreEqual(3, s.Round.GetDraft(0).Cards.Count);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.DraftBonus));
            var e = s.Log.Last(RoundEventKind.DraftBonus);
            Assert.AreEqual(2, e.PlayerId);
            Assert.AreEqual((int)DraftBonusKind.ExtraCard, e.Amount);
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(2), "no reroll from this bonus");
        }

        [Test]
        public void Bonus_FreeReroll_IsSpentFirst_AndExpiresWhenTheNextRoundOpens()
        {
            var s = Sim.Create(2, draft: true, candidates: BigPool());
            Weights(s.Tuning, 0f, 1f, 0f);
            s.Round.SetDraftManual(0, true);
            s.Round.SetDraftManual(1, true);
            s.Start();
            s.PlayRound(0); // player 1 out first
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(3, s.Round.GetDraft(1).Cards.Count);
            Assert.AreEqual(s.Tuning.rerollsPerMatch + 1, s.Round.RerollsLeft(1));
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(0));
            Assert.AreEqual((int)DraftBonusKind.FreeReroll, s.Log.Last(RoundEventKind.DraftBonus).Amount);

            Assert.IsTrue(s.Round.TryReroll(1));
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(1), "the free one went first, the reserve is intact");
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 0));
            Assert.IsTrue(s.Round.ChooseDraftCard(1, 0));
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(1));

            // Unused free reroll: gone at the next round, never added to the reserve.
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(s.Tuning.rerollsPerMatch + 1, s.Round.RerollsLeft(1));
            Assert.IsTrue(s.Round.ChooseDraftCard(0, 0));
            Assert.IsTrue(s.Round.ChooseDraftCard(1, 0));
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(s.Tuning.rerollsPerMatch, s.Round.RerollsLeft(1), "expired");
        }

        [Test]
        public void Bonus_RarityUp_OneCardIsOneTierHigherThanTheSharedSlot()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var s = Sim.Create(2, draft: true, seed: seed * 31, candidates: BigPool());
                Weights(s.Tuning, 0f, 0f, 1f);
                s.Tuning.prismaticRound = 0;
                s.Tuning.rarityBands = new[] { new RarityBand(1, new RarityWeight("RAR_SILVER", 1f), new RarityWeight("RAR_GOLD", 1f)) };
                s.Start();
                s.PlayRound(0);
                s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                var e = s.Log.Last(RoundEventKind.DraftBonus);
                Assert.AreEqual(1, e.PlayerId);
                Assert.AreEqual((int)DraftBonusKind.RarityUp, e.Amount);
                var plain = s.Round.GetDraft(0).Cards;
                var boosted = s.Round.GetDraft(1).Cards;
                Assert.AreEqual(3, boosted.Count);
                for (int i = 0; i < 3; i++)
                {
                    int expected = TierOf(s.Tuning, plain[i]) + (i == e.CardIndex ? 1 : 0);
                    Assert.AreEqual(expected, TierOf(s.Tuning, boosted[i]), $"seed {seed} slot {i}");
                }
            }
        }

        [Test]
        public void Bonus_RarityUp_NeverRaisesAPrismaticCard()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                var s = Sim.Create(2, draft: true, seed: seed * 17, candidates: BigPool());
                Weights(s.Tuning, 0f, 0f, 1f); // only the rarity up has weight, but nothing can rise: another bonus is drawn
                s.Tuning.prismaticRound = 0;
                s.Tuning.rarityBands = new[] { new RarityBand(1, new RarityWeight("RAR_PRISMATIC", 1f)) };
                s.Start();
                s.PlayRound(0);
                s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                Assert.AreEqual(1, s.Log.Count(RoundEventKind.DraftBonus));
                Assert.AreNotEqual((int)DraftBonusKind.RarityUp, s.Log.Last(RoundEventKind.DraftBonus).Amount, "seed " + seed);
                var cards = s.Round.GetDraft(1).Cards;
                for (int i = 0; i < cards.Count; i++) Assert.AreEqual("RAR_PRISMATIC", cards[i].rarity.id);
            }
        }

        [Test]
        public void Bonus_ZeroWeights_StillGivesABonusThatCanApply()
        {
            var s = Sim.Create(2, draft: true, candidates: BigPool());
            Weights(s.Tuning, 0f, 0f, 0f);
            s.Start();
            s.PlayRound(0);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.DraftBonus));
        }

        [Test]
        public void Bonus_SameSeed_SameBonusAndSameCards()
        {
            var runs = new List<string>[2];
            for (int run = 0; run < 2; run++)
            {
                var s = Sim.Create(3, draft: true, seed: 2024, candidates: BigPool());
                s.Start();
                runs[run] = new List<string>();
                for (int round = 0; round < 3; round++)
                {
                    s.PlayRound(round % 3);
                    s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                    for (int id = 0; id < 3; id++)
                    {
                        var cards = s.Round.GetDraft(id).Cards;
                        for (int i = 0; i < cards.Count; i++) runs[run].Add(cards[i].id);
                    }
                    s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
                }
                for (int i = 0; i < s.Log.Events.Count; i++)
                    if (s.Log.Events[i].Kind == RoundEventKind.DraftBonus)
                        runs[run].Add($"{s.Log.Events[i].PlayerId}:{s.Log.Events[i].Amount}:{s.Log.Events[i].CardIndex}");
            }
            CollectionAssert.AreEqual(runs[0], runs[1]);
        }

        [Test]
        public void Reroll_KeepsTheRarityOfEachSlot()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var s = Sim.Create(2, draft: true, seed: seed * 53, candidates: BigPool());
                NoBonus(s.Tuning);
                s.Round.SetDraftManual(0, true);
                s.Round.SetDraftManual(1, true);
                s.Start();
                s.PlayRound(0);
                s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                var before = new List<AugmentationDefinition>(s.Round.GetDraft(0).Cards);
                Assert.IsTrue(s.Round.TryReroll(0));
                var after = s.Round.GetDraft(0).Cards;
                Assert.AreEqual(3, after.Count);
                for (int i = 0; i < 3; i++)
                {
                    Assert.AreEqual(before[i].rarity.id, after[i].rarity.id, $"seed {seed} slot {i}");
                    CollectionAssert.DoesNotContain(before, after[i]);
                }
            }
        }

        // ---- Determinism ----

        [Test]
        public void SameSeed_SameCrownVoteAndDraft()
        {
            var ids = new List<string>[2];
            for (int run = 0; run < 2; run++)
            {
                var s = Sim.Create(3, draft: true, seed: 31337);
                s.Start();
                s.GetToFirstVote();
                ids[run] = new List<string>();
                for (int i = 0; i < s.Round.VoteCards.Count; i++) ids[run].Add(s.Round.VoteCards[i].AugmentationId);
                s.TickUntil(() => s.Round.Phase == RoundPhase.Draft);
                var cards = s.Round.GetDraft(1).Cards;
                for (int i = 0; i < cards.Count; i++) ids[run].Add(cards[i].id);
            }
            CollectionAssert.AreEqual(ids[0], ids[1]);
        }
    }
}
