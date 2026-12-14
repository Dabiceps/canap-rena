using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public class RoundControllerTests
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

        /// <summary>Test-local bridge: ground exists where the terrain has a walkable surface.</summary>
        sealed class TerrainProbe : IGroundProbe
        {
            readonly ITerrain _terrain;
            public TerrainProbe(ITerrain terrain) { _terrain = terrain; }
            public bool HasGround(Vector3 p) => _terrain.TryGetGroundHeight(p.x, p.z, out _);
        }

        sealed class Sim
        {
            public GameplayWorld World;
            public GridTerrain Terrain;
            public RoundController Round;
            public RoundTuning Tuning;
            public RoundLog Log = new RoundLog();
            public RecordingGameplaySink GameLog = new RecordingGameplaySink();

            public static Sim Create(int players, int roundsToWin = 3, int size = 14, float countdown = 1f, float pause = 1f)
            {
                var s = new Sim();
                var kinds = new TerrainCellKind[size * size];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
                s.Terrain = new GridTerrain(size, size, kinds, new int[size * size]);
                s.World = GameplayTestFactory.World(new TerrainProbe(s.Terrain), s.GameLog);
                s.Tuning = ScriptableObject.CreateInstance<RoundTuning>();
                s.Tuning.countdownDuration = countdown;
                s.Tuning.roundEndPause = pause;
                s.Tuning.roundsToWin = roundsToWin;
                var tuning = GameplayTestFactory.Tuning();
                for (int i = 0; i < players; i++) s.World.AddPlayer(tuning, new Vector3(0f, 0f, 0f));
                s.World.Terrain = s.Terrain; // the round reads world.Terrain
                s.Round = new RoundController(s.World, s.Tuning, s.Log);
                return s;
            }

            public void StartMatch(IReadOnlyList<Vector3> spawns, IReadOnlyList<int> rings = null, IReadOnlyList<float> yaws = null)
            {
                var ids = new List<int>();
                for (int i = 0; i < World.Players.Count; i++) ids.Add(i);
                Round.StartMatch(spawns, ids, rings, yaws);
            }

            public void Tick(int n = 1)
            {
                for (int i = 0; i < n; i++)
                {
                    World.Step(Dt);
                    Round.Step(Dt);
                }
            }

            public int TickUntil(System.Func<bool> done, int max = 20000)
            {
                int n = 0;
                while (!done() && n < max) { Tick(); n++; }
                Assert.Less(n, max, "condition never reached (phase " + Round.Phase + ")");
                return n;
            }

            public void Kill(int id)
            {
                World.ApplyHit(null, World.GetPlayer(id), GameplayTestFactory.Hit(-1, 9999f, 0f, Vector3.forward));
            }
        }

        static readonly Vector3[] CenterSpawns = { new Vector3(6.5f, 0f, 6.5f), new Vector3(7.5f, 0f, 7.5f), new Vector3(6.5f, 0f, 7.5f) };

        [Test]
        public void Countdown_PlacesPlayersOnSpawns_ThenGoes()
        {
            var s = Sim.Create(2);
            s.StartMatch(new[] { new Vector3(2f, 0f, 3f), new Vector3(10f, 0f, 3f) });
            Assert.AreEqual(RoundPhase.Countdown, s.Round.Phase);
            Assert.IsFalse(s.Round.AcceptsInput);
            Assert.AreEqual(2f, s.World.GetPlayer(0).Position.x, 1e-4f);
            Assert.AreEqual(10f, s.World.GetPlayer(1).Position.x, 1e-4f);
            Assert.AreEqual(1, s.Round.RoundNumber);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RoundStarted));

            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            Assert.IsTrue(s.Round.AcceptsInput);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RoundGo));
        }

        [Test]
        public void OneDies_TheOtherWinsTheRound_AndScores()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(1);
            s.Tick();
            Assert.AreEqual(RoundPhase.RoundEnd, s.Round.Phase);
            Assert.AreEqual(0, s.Round.LastRoundWinnerId);
            Assert.AreEqual(1, s.Round.GetScore(0));
            Assert.AreEqual(0, s.Round.GetScore(1));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RoundWon));
            Assert.AreEqual(0, s.Log.Events[s.Log.Events.Count - 1].PlayerId);
        }

        [Test]
        public void BothDieAtTheSameStep_RoundIsDrawn_NoPoint()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(0);
            s.Kill(1);
            s.Tick();
            Assert.AreEqual(RoundPhase.RoundEnd, s.Round.Phase);
            Assert.AreEqual(-1, s.Round.LastRoundWinnerId);
            Assert.AreEqual(0, s.Round.GetScore(0));
            Assert.AreEqual(0, s.Round.GetScore(1));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RoundDrawn));
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.RoundWon));
        }

        [Test]
        public void NextRound_ResetsPlayersTerrainAndKeepsLoadout()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            var effect = GameplayTestFactory.Listen(s.World.GetPlayer(0), TriggerKind.OnHit);
            Assert.IsNotNull(effect);
            int augmentationsBefore = s.World.GetPlayer(0).Loadout.Instances.Count;
            s.Terrain.CollapseRing(0);
            int versionBefore = s.Terrain.Version;
            s.Kill(1);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(2, s.Round.RoundNumber);
            Assert.AreEqual(TerrainCellKind.Floor, s.Terrain.KindAt(0, 0), "terrain renewed");
            Assert.Greater(s.Terrain.Version, versionBefore);
            Assert.AreEqual(PlayerLifeState.Alive, s.World.GetPlayer(1).State);
            Assert.AreEqual(CenterSpawns[1].x, s.World.GetPlayer(1).Position.x, 1e-4f);
            Assert.AreEqual(augmentationsBefore, s.World.GetPlayer(0).Loadout.Instances.Count);
            Assert.AreEqual(1, s.Round.GetScore(0), "score kept across rounds");
        }

        [Test]
        public void SuddenDeath_StartsAtFiftySeconds()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.TickUntil(() => s.Round.Phase == RoundPhase.SuddenDeath);
            Assert.AreEqual(50f, s.Round.RoundTime, Dt * 1.5f);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.SuddenDeathStarted));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RingAnnounced), "first ring announced at the start");
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.RingCollapsed));
        }

        [Test]
        public void Rings_CollapseInGivenOrder_AnnouncedBeforeEachCollapse()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns, new[] { 0, 1, 2, 3, 4 });
            s.TickUntil(() => s.Round.RingsCollapsed == 5);
            var announced = new List<RoundEvent>();
            var collapsed = new List<RoundEvent>();
            foreach (var e in s.Log.Events)
            {
                if (e.Kind == RoundEventKind.RingAnnounced) announced.Add(e);
                if (e.Kind == RoundEventKind.RingCollapsed) collapsed.Add(e);
            }
            Assert.AreEqual(5, collapsed.Count);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(i, collapsed[i].Ring);
                Assert.AreEqual(i, announced[i].Ring);
                Assert.AreEqual(1.5f, collapsed[i].RoundTime - announced[i].RoundTime, Dt * 1.5f, "announce lead");
                Assert.Greater(collapsed[i].Cells, 0);
                if (i > 0) Assert.AreEqual(5f, collapsed[i].RoundTime - collapsed[i - 1].RoundTime, Dt * 1.5f, "ring interval");
            }
            Assert.AreEqual(TerrainCellKind.Void, s.Terrain.KindAt(0, 0));
            Assert.AreEqual(TerrainCellKind.Void, s.Terrain.KindAt(4, 4));
            Assert.AreEqual(TerrainCellKind.Floor, s.Terrain.KindAt(5, 5), "4x4 island stays");
            Assert.AreEqual(5, s.Round.RingCount);
        }

        [Test]
        public void Rings_FollowTheListOrder_NotNumericOrder()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns, new[] { 2, 0, 1 });
            s.TickUntil(() => s.Round.RingsCollapsed == 3);
            var order = new List<int>();
            foreach (var e in s.Log.Events) if (e.Kind == RoundEventKind.RingCollapsed) order.Add(e.Ring);
            CollectionAssert.AreEqual(new[] { 2, 0, 1 }, order);
        }

        [Test]
        public void DefaultRings_LeaveAFourByFourIsland()
        {
            var s = Sim.Create(2);
            s.StartMatch(CenterSpawns);
            Assert.AreEqual(5, s.Round.RingCount);
        }

        [Test]
        public void PlayerOnCollapsingRing_FallsAndLoses()
        {
            // Long end-of-round pause (20 s): the loser must finish falling before the next round resets everybody.
            var s = Sim.Create(2, pause: 20f);
            s.StartMatch(new[] { new Vector3(0.5f, 0f, 0.5f), new Vector3(7f, 0f, 7f) }, new[] { 0, 1, 2, 3, 4 });
            s.TickUntil(() => s.Round.Phase == RoundPhase.RoundEnd);
            Assert.AreEqual(1, s.Round.LastRoundWinnerId);
            Assert.GreaterOrEqual(s.Round.RoundTime, 51.4f, "not before the first ring collapsed");
            // The loser keeps falling until it is dead, with the Fall cause.
            s.Tick(300);
            Assert.AreEqual(PlayerLifeState.Dead, s.World.GetPlayer(0).State);
            Assert.AreEqual(1, s.GameLog.Count(GameplayEventKind.Fall));
            bool fallDeath = false;
            foreach (var e in s.GameLog.Events) if (e.Kind == GameplayEventKind.Death && e.Cause == DeathCause.Fall && e.PlayerId == 0) fallDeath = true;
            Assert.IsTrue(fallDeath);
        }

        [Test]
        public void HardCap_DefaultIsNinetySeconds()
        {
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            Assert.AreEqual(90f, tuning.hardCapSeconds);
            UnityEngine.Object.DestroyImmediate(tuning);
        }

        [Test]
        public void HardCap_TwoPlayersStillInGame_RoundIsDrawn_NobodyScores()
        {
            var s = Sim.Create(2);
            // No ring ever collapses: both stay on the island.
            s.StartMatch(CenterSpawns, new int[0]);
            s.TickUntil(() => s.Round.Phase == RoundPhase.RoundEnd);
            Assert.AreEqual(90f, s.Round.RoundTime, Dt * 1.5f);
            Assert.AreEqual(-1, s.Round.LastRoundWinnerId);
            Assert.AreEqual(0, s.Round.GetScore(0));
            Assert.AreEqual(0, s.Round.GetScore(1));
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.RoundDrawn));
            Assert.AreEqual(0, s.Log.Count(RoundEventKind.RoundWon));
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(2, s.Round.RoundNumber, "a draw goes on to the next round");
        }

        [Test]
        public void HardCap_SoloTest_DoesNotEndTheRound()
        {
            var s = Sim.Create(1);
            s.StartMatch(CenterSpawns, new int[0]);
            s.Tick(6000); // 120 s
            Assert.AreEqual(RoundPhase.SuddenDeath, s.Round.Phase);
        }

        [Test]
        public void NextRound_ClearsProjectilesInFlight()
        {
            var s = Sim.Create(2, pause: 0.1f);
            s.StartMatch(CenterSpawns, new int[0]);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.World.SetCommand(0, new PlayerCommand { Spell = true });
            s.Tick(3);
            Assert.AreEqual(1, s.World.Projectiles.Count, "a spell is flying");
            s.Kill(1);
            s.Tick();
            Assert.AreEqual(RoundPhase.RoundEnd, s.Round.Phase);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(0, s.World.Projectiles.Count, "the new round starts with no projectile");
        }

        [Test]
        public void SpawnYaw_FacesPlayers_ZeroIsPlusZ_ClockwiseFromAbove()
        {
            var s = Sim.Create(3, pause: 0.1f);
            s.StartMatch(CenterSpawns, new int[0], new[] { 90f, 180f, 0f });
            AssertFacing(s.World.GetPlayer(0), 1f, 0f);   // +X
            AssertFacing(s.World.GetPlayer(1), 0f, -1f);  // -Z
            AssertFacing(s.World.GetPlayer(2), 0f, 1f);   // +Z

            // Turned the other way during the round, then reset to the spawn yaw at the next round.
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.World.SetCommand(0, new PlayerCommand { Move = new Vector2(-1f, 0f) });
            s.Tick(3);
            AssertFacing(s.World.GetPlayer(0), -1f, 0f);
            s.Kill(1);
            s.Kill(2);
            s.Tick();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            AssertFacing(s.World.GetPlayer(0), 1f, 0f);
            AssertFacing(s.World.GetPlayer(1), 0f, -1f);
        }

        static void AssertFacing(PlayerSimulation p, float x, float z)
        {
            Assert.AreEqual(x, p.Facing.x, 1e-4f);
            Assert.AreEqual(z, p.Facing.z, 1e-4f);
            Assert.AreEqual(x, p.Aim.x, 1e-4f, "Aim follows");
            Assert.AreEqual(z, p.Aim.z, 1e-4f, "Aim follows");
        }

        [Test]
        public void FirstToThree_EndsTheMatch()
        {
            var s = Sim.Create(2, roundsToWin: 3);
            s.StartMatch(CenterSpawns);
            for (int round = 1; round <= 3; round++)
            {
                s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
                Assert.AreEqual(round, s.Round.RoundNumber);
                s.Kill(1);
                s.Tick();
                Assert.AreEqual(round, s.Round.GetScore(0));
                if (round < 3) s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            }
            Assert.AreEqual(RoundPhase.MatchEnd, s.Round.Phase);
            Assert.AreEqual(0, s.Round.MatchWinnerId);
            Assert.AreEqual(1, s.Log.Count(RoundEventKind.MatchWon));
            Assert.IsFalse(s.Round.AcceptsInput);
            int rounds = s.Round.RoundNumber;
            s.Tick(1000);
            Assert.AreEqual(RoundPhase.MatchEnd, s.Round.Phase, "stays over");
            Assert.AreEqual(rounds, s.Round.RoundNumber);
        }

        [Test]
        public void DrawsDoNotCountTowardsTheMatch()
        {
            var s = Sim.Create(2, roundsToWin: 1);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Kill(0);
            s.Kill(1);
            s.Tick();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.AreEqual(2, s.Round.RoundNumber);
            Assert.AreEqual(-1, s.Round.MatchWinnerId);
        }

        [Test]
        public void PlayerRemovedMidRound_ThreePlayers_RoundGoesOn()
        {
            var s = Sim.Create(3);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.World.RemovePlayer(2);
            s.Tick(5);
            Assert.AreEqual(RoundPhase.Active, s.Round.Phase, "two still fighting");
            s.Kill(0);
            s.Tick();
            Assert.AreEqual(RoundPhase.RoundEnd, s.Round.Phase);
            Assert.AreEqual(1, s.Round.LastRoundWinnerId);
        }

        [Test]
        public void PlayerRemovedMidRound_TwoPlayers_TheOtherWins_ThenMatchEnds()
        {
            var s = Sim.Create(2, roundsToWin: 5);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.World.RemovePlayer(1);
            s.Tick();
            Assert.AreEqual(RoundPhase.RoundEnd, s.Round.Phase);
            Assert.AreEqual(0, s.Round.LastRoundWinnerId);
            s.TickUntil(() => s.Round.Phase == RoundPhase.MatchEnd);
            Assert.AreEqual(0, s.Round.MatchWinnerId);
        }

        [Test]
        public void RemovedPlayer_IsNotRespawned()
        {
            var s = Sim.Create(3);
            s.StartMatch(CenterSpawns);
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.World.RemovePlayer(2);
            s.Kill(1);
            s.Tick();
            s.TickUntil(() => s.Round.Phase == RoundPhase.Countdown);
            Assert.IsTrue(s.World.GetPlayer(2).IsRemoved);
            Assert.AreEqual(PlayerLifeState.Dead, s.World.GetPlayer(2).State);
        }

        [Test]
        public void Deterministic_SameSequence_SameResult()
        {
            string a = PlayScript();
            string b = PlayScript();
            Assert.AreEqual(a, b);
            StringAssert.Contains("MatchWon", a);
        }

        static string PlayScript()
        {
            var s = Sim.Create(2, roundsToWin: 2);
            s.StartMatch(new[] { new Vector3(0.5f, 0f, 0.5f), new Vector3(7f, 0f, 7f) });
            // Round 1: killed by hand after 3 s; round 2: lets player 0 fall in the sudden death.
            s.TickUntil(() => s.Round.Phase == RoundPhase.Active);
            s.Tick(150);
            s.Kill(1);
            s.TickUntil(() => s.Round.RoundNumber == 2 && s.Round.Phase == RoundPhase.Active);
            s.TickUntil(() => s.Round.Phase == RoundPhase.MatchEnd);
            var sb = new System.Text.StringBuilder();
            foreach (var e in s.Log.Events)
                sb.Append(e.Kind).Append(':').Append(e.Round).Append(':').Append(e.PlayerId).Append(':').Append(e.Ring)
                  .Append(':').Append(e.Cells).Append(':').Append(e.RoundTime.ToString("F3")).Append('|');
            sb.Append(s.World.TickCount);
            return sb.ToString();
        }
    }
}
