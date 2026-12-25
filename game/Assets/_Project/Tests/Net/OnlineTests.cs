using System;
using System.Linq;
using System.Reflection;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Net.Play;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;
using NUnit.Framework;

namespace CanapRena.Tests.Net
{
    /// <summary>Whole online matches between several "computers" of one process, on a virtual clock and a bad network.</summary>
    public sealed class OnlineTests
    {
        static void Join(OnlineRig rig, int target = 2, int bots = 0, bool events = true, string map = "RUE")
        {
            var host = rig.Computers[0].Session;
            Assert.IsTrue(rig.Until(() => rig.Computers.All(c => c.Session.Phase == SessionPhase.Lobby && c.Session.Roster.ComputerCount == rig.Computers.Count), 15), "everybody in the lobby");
            host.SetOptions(new LobbyOptions { MapId = map, Bots = bots, Events = events, TargetScore = target });
            foreach (var c in rig.Computers) c.Session.SetReady(true);
            Assert.IsTrue(rig.Until(() => host.CanLaunch, 5), "everybody ready");
        }

        static void Launch(OnlineRig rig, int seed = 7)
        {
            Assert.IsTrue(rig.Computers[0].Session.Launch(seed));
            Assert.IsTrue(rig.Until(() => rig.Computers.All(c => c.Session.Phase == SessionPhase.Playing), 10), "everybody plays");
        }

        static bool Over(TestComputer c) => c.Told.Any(t => t.StartsWith("MatchWon"));

        static void SameMatch(OnlineRig rig, params TestComputer[] who)
        {
            rig.Until(() => who.All(c => c.Told.Count == who[0].Told.Count), 3); // a line is told when it is certain: not at the same moment for everybody
            foreach (var c in who)
            {
                Assert.AreEqual(0, c.Session.Match.Differences, "difference at step " + c.Session.Match.DifferenceAt);
                foreach (var print in who[0].Prints) if (c.Prints.TryGetValue(print.Key, out ulong other)) Assert.AreEqual(print.Value, other, "step " + print.Key);
                CollectionAssert.AreEqual(who[0].Told, c.Told, "every screen heard the same story, once");
            }
        }

        // Each press really counts: next to nothing decided in the place of a player, no picture that stops.
        static void Heeded(TestComputer c)
        {
            var m = c.Session.Match;
            // A guest starts one trip late and needs a moment to catch up with the host. Measured (25/12, seven matches, 50 to 150 ms one way): from step 13
            // to step 64 at most, 46 inputs per guest at most, the same with a match of 4500 or 7500 steps; nothing after, and no fight has begun yet.
            const int Settled = 100;
            Assert.LessOrEqual(c.FilledAt.Count(t => t > Settled), m.Run.Tick / 1000, "inputs decided by the host once the match is under way");
            Assert.LessOrEqual(c.FilledAt.Count(t => t <= Settled), 50 * (c.Session.Roster.Seats.Count - 1), "inputs decided by the host at the start");
            if (c.FilledAt.Count > 0) Assert.Greater(c.FightFrom, Settled, "nobody fights while the guests catch up");
            Assert.Less(m.Stalls, m.Run.Tick / 50, "steps spent waiting");
        }

        static void Say(OnlineRig rig)
        {
            foreach (var c in rig.Computers)
            {
                var m = c.Session.Match;
                if (m == null) continue;
                if (c.Session.IsHost) TestContext.WriteLine($"décidés d'office par pas (le combat commence au pas {c.FightFrom}) : " + string.Join(" ", c.FilledAt.GroupBy(t => t).Select(g => g.Key + "x" + g.Count())));
                var r = m.Run;
                TestContext.WriteLine($"{(c.Session.IsHost ? "hôte  " : "invité")} : {r.Tick} pas, {r.Rollbacks} retours, {r.ReplayedSteps / Math.Max(1f, r.Rollbacks):0.0} pas en moyenne, {r.DeepestRollback} au plus, "
                    + $"délai {m.InputDelay}, attentes {m.Stalls}, décidés d'office {m.FilledInputs}, états envoyés {m.StatesSent}, {c.Line.SentBytes / Math.Max(1.0, r.Tick * 0.02) / 1024:0.0} Ko/s");
            }
        }

        [TestCase(2, 50, 0.02, "RUE")]
        [TestCase(4, 100, 0.03, "ILOT")]
        [TestCase(2, 150, 0.05, "DRAGON")]
        [TestCase(4, 150, 0.05, "RUE")]
        public void AWholeMatch_FromLobbyToPodium_AndBack(int computers, int delayMs, double loss, string map)
        {
            using (var rig = new OnlineRig(Weather.Of(delayMs, loss)))
            {
                for (int i = 0; i < computers; i++) rig.Add();
                Join(rig, 2, 0, true, map);
                Launch(rig);
                Assert.IsTrue(rig.Until(() => rig.Computers.All(Over), 900), "podium for everybody");
                Say(rig);
                SameMatch(rig, rig.Computers.ToArray());
                TestContext.WriteLine("choix : " + string.Join(", ", rig.Computers.SelectMany(c => c.Chosen).Distinct()) + " ; votes résolus : " + rig.Computers[0].Told.Count(t => t.StartsWith("VoteResolved")));
                Assert.IsTrue(rig.Computers[0].Told.Any(t => t.StartsWith("DraftCardChosen")));
                foreach (var c in rig.Computers) { Assert.AreEqual(0, c.Session.Match.StatesSent); Heeded(c); }

                rig.Computers[0].Session.ReturnToLobby();
                Assert.IsTrue(rig.Until(() => rig.Computers.All(c => c.Session.Phase == SessionPhase.Lobby), 5), "back in the lobby together");
                foreach (var c in rig.Computers) c.Session.SetReady(true);
                Assert.IsTrue(rig.Until(() => rig.Computers[0].Session.CanLaunch, 5));
                Launch(rig, 8); // and again
                rig.Run(5);
                SameMatch(rig, rig.Computers.ToArray());
            }
        }

        /// <summary>Everybody with three spells of five chained cards from the first second, then two more cards per round.</summary>
        [TestCase(2, 50, 0.02, "RUE")]
        [TestCase(4, 100, 0.03, "RUE")]
        [TestCase(4, 150, 0.05, "ILOT")]
        public void LoadedBuilds_AWholeMatch(int computers, int delayMs, double loss, string map)
        {
            using (var rig = new OnlineRig(Weather.Of(delayMs, loss)) { Build = 5 })
            {
                for (int i = 0; i < computers; i++) rig.Add();
                Join(rig, 3, 0, true, map);
                Launch(rig, 21);
                Assert.IsTrue(rig.Until(() => rig.Computers.All(Over), 1500), "podium for everybody");
                Say(rig);
                var world = rig.Computers[0].Match.World;
                TestContext.WriteLine($"projectiles en vol au plus : {rig.Computers[0].MostObjects} ; cartes sur les 3 sorts : "
                    + string.Join(", ", world.Players.Select(p => p.Kit.PlacesUsed(Carrier.Spell1) + p.Kit.PlacesUsed(Carrier.Spell2) + p.Kit.PlacesUsed(Carrier.Spell3))));
                SameMatch(rig, rig.Computers.ToArray());
                foreach (var c in rig.Computers) { Assert.AreEqual(0, c.Session.Match.StatesSent); Heeded(c); }
                foreach (var p in world.Players) Assert.GreaterOrEqual(p.Kit.PlacesUsed(Carrier.Spell2) + p.Kit.PlacesUsed(Carrier.Spell3), 6, "the builds really are loaded");
                // two picks after each round: at least one player took two cards in the same round
                Assert.IsTrue(rig.Computers[0].Told.Where(t => t.StartsWith("DraftCardChosen") && !t.StartsWith("DraftCardChosen 1 ")).GroupBy(t => string.Join(" ", t.Split(' ').Take(3))).Any(g => g.Count() >= 2), "two cards per round");
            }
        }

        [Test]
        public void ACouchAndTwoOthers_WithTheVote()
        {
            using (var rig = new OnlineRig(Weather.Of(50, 0.03)))
            {
                rig.Add(2); rig.Add(); rig.Add();
                foreach (var c in rig.Computers) c.EarlyCrown = true;
                Join(rig, 3);
                Assert.AreEqual(4, rig.Computers[2].Session.Roster.Seats.Count);
                Assert.AreEqual(4, rig.Computers[2].Session.Roster.Seats.Select(s => s.Color).Distinct().Count(), "four colours");
                Launch(rig);
                Assert.IsTrue(rig.Until(() => rig.Computers.All(Over), 1500));
                Say(rig);
                SameMatch(rig, rig.Computers.ToArray());
                Assert.IsTrue(rig.Computers[1].Told.Any(t => t.StartsWith("VoteResolved")), "a vote took place");
                Assert.IsTrue(rig.Computers[1].Told.Any(t => t.StartsWith("VoteCast")), "with votes");
            }
        }

        [Test]
        public void Pause_StopsEverybody_AndTheMatchGoesOn()
        {
            using (var rig = new OnlineRig(Weather.Of(100, 0.03)))
            {
                rig.Add(); rig.Add(); rig.Add();
                Join(rig, 2, 1);
                Launch(rig);
                rig.Run(6);
                rig.Computers[1].Session.SetPause(true);
                Assert.IsTrue(rig.Until(() => rig.Computers.All(c => c.Session.Paused), 2));
                rig.Run(1);
                int[] ticks = rig.Computers.Select(c => c.Session.Match.Run.Tick).ToArray();
                rig.Run(20); // longer than any time limit
                CollectionAssert.AreEqual(ticks, rig.Computers.Select(c => c.Session.Match.Run.Tick).ToArray());
                rig.Computers[2].Session.SetPause(false);
                rig.Run(1);
                Assert.IsTrue(rig.Computers[0].Session.Paused, "a third player does not end somebody's pause");
                rig.Computers[1].Session.SetPause(false);
                rig.Run(10);
                Assert.Greater(rig.Computers[0].Session.Match.Run.Tick, ticks[0] + 400);
                SameMatch(rig, rig.Computers.ToArray());
            }
        }

        [TestCase(false), TestCase(true)]
        public void AGuestLeaves_TheOthersPlayOn(bool cable)
        {
            using (var rig = new OnlineRig(Weather.Of(50, 0.02)))
            {
                rig.Add(); rig.Add(); rig.Add();
                Join(rig);
                Launch(rig);
                rig.Run(8);
                var gone = rig.Computers[1];
                if (cable) gone.Line.Cut = true; else gone.Session.Leave();
                var host = rig.Computers[0]; var other = rig.Computers[2];
                Assert.IsTrue(rig.Until(() => host.Notices.Contains("PlayerLeft P2") && other.Notices.Contains("PlayerLeft P2"), 12), "both are told");
                Assert.IsTrue(rig.Until(() => host.Match.World.GetPlayer(1).IsRemoved && other.Match.World.GetPlayer(1).IsRemoved, 2));
                int tick = host.Session.Match.Run.Tick;
                rig.Run(10);
                Assert.Greater(host.Session.Match.Run.Tick, tick + 450, "nobody waits for them");
                if (cable) Assert.AreEqual(SessionPhase.Closed, gone.Session.Phase, "the lost one knows it");
                SameMatch(rig, host, other);
            }
        }

        [TestCase(false), TestCase(true)]
        public void TheHostLeaves_SomebodyTakesOver(bool cable)
        {
            using (var rig = new OnlineRig(Weather.Of(100, 0.03)))
            {
                rig.Add(); rig.Add(); rig.Add();
                Join(rig);
                Launch(rig);
                rig.Run(8);
                var gone = rig.Computers[0];
                if (cable) gone.Line.Cut = true; else gone.Session.Leave();
                var next = rig.Computers[1]; var other = rig.Computers[2];
                Assert.IsTrue(rig.Until(() => next.Session.IsHost && other.Session.Roster.Host == 1 && other.Notices.Contains("NewHost P2"), 14), "P2 takes over");
                Assert.IsTrue(rig.Until(() => next.Match.World.GetPlayer(0).IsRemoved && other.Match.World.GetPlayer(0).IsRemoved, 3));
                Assert.IsTrue(rig.Until(() => Over(next) && Over(other), 900), "the match goes to its end");
                Say(rig);
                SameMatch(rig, next, other);
                next.Session.ReturnToLobby();
                Assert.IsTrue(rig.Until(() => other.Session.Phase == SessionPhase.Lobby, 5));
            }
        }

        [Test]
        public void AComputerThatDiffers_IsPutBackOnTheRoad()
        {
            using (var rig = new OnlineRig(Weather.Of(50, 0.02)))
            {
                rig.Add(); rig.Add();
                Join(rig);
                Launch(rig);
                Assert.IsTrue(rig.Until(() => rig.Computers.All(c => c.Match.Round.Phase == RoundPhase.Active), 120));
                rig.Computers[1].BreakAt = rig.Computers[1].Session.Match.Run.Tick + 5;
                Assert.IsTrue(rig.Until(() => rig.Computers[1].Session.Match.StatesTaken == 1, 10), "the host sent its state");
                int differences = rig.Computers[0].Session.Match.Differences;
                rig.Run(15);
                Assert.AreEqual(1, differences);
                Assert.AreEqual(differences, rig.Computers[0].Session.Match.Differences, "and they agree since then");
            }
        }

        [Test]
        public void TheDoor()
        {
            using (var rig = new OnlineRig(Weather.Of(50, 0)))
            {
                rig.Add(2);
                var old = rig.Add(1, "other build");
                rig.Run(2);
                Assert.AreEqual(CloseReason.OtherVersion, old.Closed);
                var pair = rig.Add(2);
                var late = rig.Add(1);
                rig.Run(2);
                Assert.AreEqual(SessionPhase.Lobby, pair.Session.Phase);
                Assert.AreEqual(CloseReason.Full, late.Closed);
                pair.Session.SetReady(true);
                rig.Run(1);
                Assert.IsTrue(rig.Computers[0].Session.Launch(3));
                rig.Run(1);
                var tooLate = rig.Add(1);
                rig.Run(1);
                Assert.AreEqual(CloseReason.MatchRunning, tooLate.Closed);
            }
            using (var rig = new OnlineRig(default))
            {
                rig.Add();
                var alone = NetSession.Join(rig.Network.Join(7), new PeerId(999), "same", "lost");
                for (double t = 1; t < 5; t += 0.1) alone.Update(t);
                Assert.AreEqual(CloseReason.NoAnswer, alone.Reason, "nobody there");
            }
        }

        [Test]
        public void Lobby_SeatsColorsAndNames()
        {
            using (var rig = new OnlineRig(Weather.Of(20, 0)))
            {
                rig.Add(); var guest = rig.Add(1, "same", "<b>Zo\né</b> au nom beaucoup trop long pour tenir");
                rig.Run(1);
                var host = rig.Computers[0].Session;
                Assert.IsFalse(host.CanLaunch, "the guest is not ready");
                string name = host.Roster.Seats[1].Name;
                StringAssert.DoesNotContain("<", name);
                Assert.LessOrEqual(name.Length, 24);
                guest.Session.SetLocalPlayers(3);
                rig.Run(0.5);
                Assert.AreEqual(4, host.Roster.Seats.Count);
                guest.Session.SetLocalPlayers(4);
                rig.Run(0.5);
                Assert.AreEqual(4, host.Roster.Seats.Count, "no more than four");
                guest.Session.SetLocalPlayers(1);
                guest.Session.SetColor(0, host.Roster.Seats[0].Color);
                rig.Run(0.5);
                Assert.AreEqual(2, host.Roster.Seats.Count);
                Assert.AreNotEqual(host.Roster.Seats[0].Color, host.Roster.Seats[1].Color, "a taken colour gives the next free one");
                rig.Computers[0].Session.Leave();
                rig.Run(1);
                Assert.IsTrue(guest.Session.IsHost, "the lobby survives its host");
                Assert.AreEqual(1, guest.Session.Roster.Seats.Count);
            }
        }

        [Test]
        public void ThePacketCarriesEveryButton()
        {
            foreach (var f in typeof(PlayerCommand).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                object command = default(PlayerCommand);
                f.SetValue(command, f.FieldType == typeof(bool) ? true : f.FieldType == typeof(int) ? 5 : (object)new UnityEngine.Vector2(1, -1));
                var sent = new MatchInput { Command = (PlayerCommand)command, Choice = new ChoiceCommand(ChoiceKind.Vote, 3), Left = true };
                var w = new WireWriter().Input(WireInput.From(sent));
                var bytes = new byte[w.Length];
                Array.Copy(w.Data, bytes, w.Length);
                var got = new WireReader(bytes).Input().ToMatch();
                Assert.AreEqual(f.GetValue(sent.Command), f.GetValue(got.Command), f.Name + " is new? Add it in WireInput.");
                Assert.IsTrue(got.Left);
                Assert.AreEqual(sent.Choice, got.Choice);
            }
        }
    }
}
