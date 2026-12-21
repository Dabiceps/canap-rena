using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed class TargetScoreTests
    {
        [TearDown]
        public void TearDown() => MatchSettings.Reset();

        static RoundController Start()
        {
            var world = GameplayTestFactory.World();
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            tuning.roundsToWin = 5;
            world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.right * 3f);
            var round = new RoundController(world, tuning);
            round.StartMatch(new[] { Vector3.zero, Vector3.right * 3f }, new[] { 0, 1 });
            return round;
        }

        [Test]
        public void Zero_KeepsTheTuning() => Assert.AreEqual(5, Start().RoundsToWin);

        [Test]
        public void TargetScore_EndsTheMatchAtThatScore()
        {
            MatchSettings.TargetScore = 1;
            var world = GameplayTestFactory.World();
            var tuning = ScriptableObject.CreateInstance<RoundTuning>();
            tuning.countdownDuration = 0f;
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var b = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.right * 3f);
            var round = new RoundController(world, tuning);
            round.StartMatch(new[] { Vector3.zero, Vector3.right * 3f }, new[] { 0, 1 });
            Assert.AreEqual(1, round.RoundsToWin);
            world.ApplyHit(a, b, GameplayTestFactory.Hit(a.Id, 1000f, 0f, Vector3.right));
            for (int t = 0; t < 1000 && round.Phase != RoundPhase.MatchEnd; t++)
            {
                world.Step(GameplayTestFactory.Dt);
                round.Step(GameplayTestFactory.Dt);
            }
            Assert.AreEqual(RoundPhase.MatchEnd, round.Phase);
            Assert.AreEqual(a.Id, round.MatchWinnerId);
        }
    }
}
