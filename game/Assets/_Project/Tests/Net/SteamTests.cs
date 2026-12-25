using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Gameplay;
using CanapRena.Net.Session;
using CanapRena.Net.Steam;
using CanapRena.Net.Transport;
using NUnit.Framework;

namespace CanapRena.Tests.Net
{
    /// <summary>Everything above Steam itself, with a false Steam. The true one is never started by a test: it would use the account of whoever runs it.</summary>
    public sealed class SteamTests
    {
        sealed class Player
        {
            public FalseSteam.Account Steam;
            public SteamOnline Online;
            public TestComputer Computer;
            public CloseReason? Ended;
            public ulong Invited;
        }

        sealed class Rig : IDisposable
        {
            public readonly FalseSteam World = new FalseSteam();
            public readonly List<Player> Players = new List<Player>();
            public double Now = 1;

            public Player Add(string name, string version = "v1", bool friends = true)
            {
                var p = new Player { Steam = World.LogIn((uint)(777000 + Players.Count), name) };
                if (friends) foreach (var o in Players) FalseSteam.Friends(p.Steam, o.Steam);
                p.Online = new SteamOnline(p.Steam, version);
                p.Online.Began += s => { p.Ended = null; p.Computer = new TestComputer(s, null, 900 + 50 * Players.IndexOf(p)); };
                p.Online.Ended += r => p.Ended = r;
                p.Online.Invited += l => p.Invited = l;
                Players.Add(p);
                return p;
            }

            public bool Until(Func<bool> done, double seconds)
            {
                for (double end = Now + seconds; Now < end;)
                {
                    if (done()) return true;
                    Now += 0.01;
                    foreach (var p in Players) { p.Online.Update(Now); if (p.Online.Session != null) p.Computer.Frame(Now); }
                }
                return done();
            }

            public void Run(double seconds) => Until(() => false, seconds);
            public void Dispose() { foreach (var p in Players) p.Online.Leave(); }
        }

        static int Seats(Player p) => p.Online.Session?.Roster.Seats.Count ?? 0;

        [Test]
        public void TheCode_ComesBackTheSame_AndForgivesHandwriting()
        {
            var host = new PeerId(0x0110000100000000 + 4123456789);
            string code = JoinCode.Write(host, 200);
            Assert.AreEqual(9, code.Length);
            Assert.IsTrue(JoinCode.TryRead(" " + code.ToLowerInvariant().Replace("-", " ").Replace('0', 'o').Replace('1', 'l') + "\n", out var read, out int secret));
            Assert.AreEqual(host, read);
            Assert.AreEqual(200, secret);
            foreach (var bad in new[] { null, "", "ABCD", "ABCD-EFGHJ", "ABCD-EFG!", "0000-0007", "https://exemple" }) Assert.IsFalse(JoinCode.TryRead(bad, out _, out _), bad);
        }

        [Test]
        public void FriendsList_Invitation_AndCode()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo"); var c = rig.Add("Cy", friends: false); var d = rig.Add("Di", friends: false);
                a.Online.Create(true);
                rig.Run(0.5);
                Assert.AreEqual("Ana", b.Online.FriendGames().Single().Friend);
                b.Online.JoinLobby(b.Online.FriendGames()[0].Lobby);
                Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3), "by the friends list");
                Assert.AreEqual(0, c.Online.FriendGames().Count);
                c.Online.JoinLobby(a.Online.Lobby);
                rig.Run(1);
                Assert.AreEqual(CloseReason.NoAnswer, c.Ended, "not a friend, not invited");
                b.Online.Invite(c.Steam.Me);
                rig.Run(0.2);
                c.Online.JoinLobby(c.Invited);
                Assert.IsTrue(rig.Until(() => Seats(c) == 3, 3), "by invitation, even from a guest");
                Assert.AreEqual(a.Online.Code, c.Online.Code);
                d.Online.JoinByCode(b.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(a) == 4, 3), "by the code read from any of them");
                CollectionAssert.AreEqual(new[] { "Ana", "Bo", "Cy", "Di" }, d.Online.Session.Roster.Seats.Select(s => s.Name));
            }
        }

        [Test]
        public void WhoIsLeftOutside_KnowsWhy()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var old = rig.Add("Old", "v0"); var b = rig.Add("Bo");
                a.Online.Create(true);
                rig.Run(0.5);
                Assert.IsFalse(old.Online.FriendGames().Single(g => g.Friend == "Ana").SameVersion);
                old.Online.JoinLobby(a.Online.Lobby); rig.Run(1);
                Assert.AreEqual(CloseReason.OtherVersion, old.Ended);
                old.Online.JoinByCode(a.Online.Code); rig.Run(1);
                Assert.AreEqual(CloseReason.OtherVersion, old.Ended);

                JoinCode.TryRead(a.Online.Code, out var host, out int secret);
                b.Online.JoinByCode(JoinCode.Write(host, secret + 1)); rig.Run(1);
                Assert.AreEqual(CloseReason.WrongCode, b.Ended);
                b.Online.JoinByCode("nothing");
                Assert.AreEqual(CloseReason.WrongCode, b.Ended);
                b.Online.JoinByCode(JoinCode.Write(new PeerId(0x0110000100000000 + 5), 1)); rig.Run(5);
                Assert.AreEqual(CloseReason.NoAnswer, b.Ended);

                ulong strange = a.Steam.StrangeLobby();
                Assert.IsFalse(b.Online.FriendGames().Exists(g => g.Lobby == strange), "the games of others are not shown");
                b.Online.JoinLobby(strange); rig.Run(1);
                Assert.AreEqual(CloseReason.NotOurs, b.Ended);
                Assert.AreEqual(1, Seats(a));
            }
        }

        [Test]
        public void APrivateGame_IsNotShown_ButTheCodeOpensIt()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo");
                a.Online.Create(false);
                rig.Run(0.5);
                Assert.AreEqual(0, b.Online.FriendGames().Count);
                b.Online.JoinByCode(a.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3));
            }
        }

        [Test]
        public void TheHostLeaves_TheDoorStaysOpen()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo"); var c = rig.Add("Cy"); var d = rig.Add("Di");
                a.Online.Create(true);
                rig.Run(0.5);
                string before = a.Online.Code;
                b.Online.JoinByCode(before); rig.Run(0.5); // the next host is not in the Steam lobby
                c.Online.JoinLobby(a.Online.Lobby); rig.Run(0.5);
                a.Online.Leave();
                rig.Run(3);
                Assert.IsTrue(b.Online.Session.IsHost);
                Assert.AreEqual(2, Seats(c));
                Assert.AreNotEqual(before, c.Online.Code);
                Assert.AreEqual(b.Online.Code, c.Online.Code);
                d.Online.JoinLobby(c.Online.Lobby);
                Assert.IsTrue(rig.Until(() => Seats(b) == 3, 3), "the sign on the door names the new host");
                a.Online.JoinByCode(b.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(a) == 4, 3), "and the old one may come back");
                foreach (var p in rig.Players) p.Online.Leave();
                rig.Run(3);
                Assert.AreEqual(0, rig.World.RoomCount, "nothing is left behind");
            }
        }

        [Test]
        public void SteamLobbiesDown_TheCodeStillWorks()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo");
                a.Steam.LobbiesDown = true;
                a.Online.Create(true);
                rig.Run(1);
                b.Online.JoinByCode(a.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3));
                a.Steam.LobbiesDown = false;
                Assert.IsTrue(rig.Until(() => a.Online.Lobby != 0, 8), "tries again");
            }
        }

        [Test]
        public void LeaveAndComeBackAtOnce()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo");
                a.Online.Create(true);
                rig.Run(0.5);
                for (int i = 0; i < 8; i++)
                {
                    b.Online.JoinByCode(a.Online.Code);
                    Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3), "time " + i);
                    b.Online.Leave();
                    rig.Run(i * 0.05); // before, during and after the line is closed
                }
                rig.Run(3);
                Assert.AreEqual(1, Seats(a));
                // The game crashed: nobody said goodbye, and the player is back before the host has noticed.
                b.Online.JoinByCode(a.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3));
                b.Online = new SteamOnline(b.Steam, "v1");
                b.Online.Began += s => b.Computer = new TestComputer(s, null, 1);
                b.Online.JoinByCode(a.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(b) == 2, 3));
                rig.Run(1);
                Assert.AreEqual(2, Seats(a));
            }
        }

        [Test]
        public void AWholeMatch_OverTheRelay_AndACutLine()
        {
            using (var rig = new Rig())
            {
                var a = rig.Add("Ana"); var b = rig.Add("Bo"); var c = rig.Add("Cy");
                a.Online.Create(true);
                rig.Run(0.3);
                b.Online.JoinLobby(a.Online.Lobby); c.Online.JoinByCode(a.Online.Code);
                Assert.IsTrue(rig.Until(() => Seats(a) == 3, 3));
                a.Online.Session.SetOptions(new LobbyOptions { MapId = "RUE", TargetScore = 1 });
                for (int match = 0; match < 2; match++)
                {
                    b.Online.Session.SetReady(true); c.Online.Session.SetReady(true);
                    rig.Run(0.2);
                    Assert.IsTrue(a.Online.Session.Launch(11 + match));
                    rig.Run(1);
                    Assert.AreEqual(SessionPhase.Playing, c.Online.Session.Phase);
                    if (match == 1) break;
                    Assert.IsTrue(rig.Until(() => rig.Players.All(p => p.Computer.Match.Round.Phase == RoundPhase.MatchEnd), 600), "podium");
                    rig.Run(1);
                    Assert.AreEqual(0, a.Online.Session.Match.Differences + b.Online.Session.Match.Differences + c.Online.Session.Match.Differences);
                    a.Online.Session.ReturnToLobby();
                    rig.Run(0.5);
                    Assert.AreEqual(SessionPhase.Lobby, c.Online.Session.Phase);
                }
                c.Steam.Offline = true;
                rig.Run(12);
                Assert.AreEqual(CloseReason.ConnectionLost, c.Ended);
                Assert.IsNull(c.Online.Session);
                Assert.AreEqual(SessionPhase.Playing, b.Online.Session.Phase);
                Assert.AreEqual(1, a.Online.Session.Roster.Count(1));
                Assert.AreEqual(0, a.Online.Session.Roster.Count(2));
            }
        }

        [Test]
        public void TheLibrary_IsTheRightSize() => Assert.IsTrue(Steamworks.Packsize.Test()); // pure arithmetic: Steam is not touched
    }
}
