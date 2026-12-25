using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Match.Lobby;
using CanapRena.Net.Door;
using CanapRena.Net.Session;
using CanapRena.Net.Steam;
using NUnit.Framework;

namespace CanapRena.Tests.Net
{
    /// <summary>What the "En ligne" screens call, with the false Steam: every state they show and every message.</summary>
    public sealed class DoorTests
    {
        sealed class Player
        {
            public FalseSteam.Account Steam;
            public SteamDoor Door;
            public TestComputer Computer;
            public NetSession Session;
            public int Menus, Draws;
            public ulong Invited;
            public readonly List<OnlineError> Failures = new List<OnlineError>();
            public readonly List<string> News = new List<string>();
        }

        readonly List<Player> _players = new List<Player>();
        FalseSteam _world;
        double _now;

        [SetUp] public void Clean() { _players.Clear(); _world = new FalseSteam(); _now = 1; }
        [TearDown] public void Close() { foreach (var p in _players) p.Door.Dispose(); }

        Player Add(string name, string version = "v1")
        {
            var p = new Player { Steam = _world.LogIn((uint)(777000 + _players.Count), name) };
            foreach (var o in _players) FalseSteam.Friends(p.Steam, o.Steam);
            p.Door = new SteamDoor((out OnlineError e) => { e = OnlineError.None; return p.Steam; }, version,
                (s, devices) => { p.Session = s; p.Computer = new TestComputer(s, null, 900 + 50 * _players.IndexOf(p)); return null; }, () => p.Menus++);
            p.Door.Failed += p.Failures.Add;
            p.Door.News += (n, who) => p.News.Add(n + " " + who);
            p.Door.Changed += () => p.Draws++;
            p.Door.Invited += id => p.Invited = id;
            _players.Add(p);
            return p;
        }

        bool Until(Func<bool> done, double seconds)
        {
            for (double end = _now + seconds; _now < end;)
            {
                if (done()) return true;
                _now += 0.01;
                foreach (var p in _players) { p.Door.Update(_now); if (p.Session != null && p.Session.Phase != SessionPhase.Closed) p.Computer.Frame(_now); }
            }
            return done();
        }

        void Run(double seconds) => Until(() => false, seconds);

        [Test]
        public void FromTheTitle_ToTheMatch_AndBack()
        {
            var max = Add("Max"); var zoe = Add("Zoé");
            Assert.AreEqual(OnlineState.Off, max.Door.State);
            Assert.AreEqual(0, max.Door.Seats.Count);
            max.Door.Create(true, LobbyRoster.KeyboardDevice);
            Assert.IsTrue(Until(() => max.Door.State == OnlineState.Lobby && max.Door.Code != null, 3));
            Assert.IsFalse(max.Door.CanLaunch, "alone");
            Assert.IsTrue(zoe.Door.Open());
            Assert.IsTrue(Until(() => zoe.Door.FriendRooms().Count == 1, 5));
            zoe.Door.Join(zoe.Door.FriendRooms()[0].Id, LobbyRoster.KeyboardDevice, 3);
            Assert.AreEqual(OnlineState.Entering, zoe.Door.State);
            Assert.IsTrue(Until(() => max.Door.Seats.Count == 3 && zoe.Door.Seats.Count == 3, 5), "two on the couch of Zoé");
            CollectionAssert.AreEqual(new[] { -1, 0, 1 }, zoe.Door.Seats.Select(s => s.LocalIndex));
            CollectionAssert.AreEqual(new[] { true, false, false }, zoe.Door.Seats.Select(s => s.IsHost));
            CollectionAssert.Contains(max.News, "Joined Zoé");

            int taken = max.Door.Seats[0].Color, was = zoe.Door.Seats[1].Color;
            zoe.Door.CycleColor(0, -1);
            Run(0.5);
            int back = zoe.Door.Seats[1].Color;
            Assert.AreNotEqual(was, back); Assert.AreNotEqual(taken, back);
            zoe.Door.CycleColor(0, 1);
            Run(0.5);
            Assert.AreEqual(was, max.Door.Seats[1].Color, "one step back, one step forward");
            zoe.Door.SetDevices(LobbyRoster.KeyboardDevice);
            Assert.IsTrue(Until(() => max.Door.Seats.Count == 2, 2));

            var o = max.Door.Options; o.MapId = "ILOT"; o.TargetScore = 1; max.Door.SetOptions(o);
            zoe.Door.SetReady(true);
            Assert.IsTrue(Until(() => max.Door.CanLaunch && zoe.Door.Options.MapId == "ILOT", 2));
            Assert.IsFalse(zoe.Door.Launch(), "the host only");
            zoe.Computer.AutoLoad = false; // a slow computer
            int draws = max.Draws;
            Assert.IsTrue(max.Door.Launch());
            Run(1);
            Assert.AreEqual(OnlineState.Loading, max.Door.State);
            foreach (var p in _players) CollectionAssert.AreEqual(new[] { false, true }, p.Door.Seats.Select(s => s.Waited), "everybody sees that Zoé is awaited");
            Assert.Greater(max.Draws, draws);
            zoe.Computer.Load();
            Assert.IsTrue(Until(() => _players.All(p => p.Door.State == OnlineState.Playing), 5));

            zoe.Session.SetPause(true);
            Assert.IsTrue(Until(() => max.Door.Paused && zoe.Door.Paused, 2));
            Assert.AreEqual("Zoé", max.Door.PausedBy);
            Assert.IsTrue(max.Door.CanResume && zoe.Door.CanResume);
            max.Session.SetPause(false);
            Run(1);
            Assert.IsFalse(zoe.Door.Paused);
            max.Session.ReturnToLobby();
            Assert.IsTrue(Until(() => _players.All(p => p.Door.State == OnlineState.Lobby), 3));
            CollectionAssert.AreEqual(new[] { 1, 1 }, _players.Select(p => p.Menus), "the menus once for each");
        }

        [Test]
        public void EveryFailure_HasItsName()
        {
            var max = Add("Max"); var zoe = Add("Zoé"); var old = Add("Léo", "v0");
            zoe.Door.JoinByCode("n'importe quoi");
            CollectionAssert.AreEqual(new[] { OnlineError.WrongCode }, zoe.Failures);
            Assert.AreEqual(OnlineState.Outside, zoe.Door.State);
            max.Door.Create(false);
            Assert.IsTrue(Until(() => max.Door.Code != null, 3));
            old.Door.JoinByCode(max.Door.Code);
            Assert.IsTrue(Until(() => old.Failures.Contains(OnlineError.OtherVersion), 5));
            zoe.Door.JoinByCode(max.Door.Code);
            Assert.AreEqual(OnlineError.None, zoe.Door.Error, "a new question forgets the last failure");
            Assert.IsTrue(Until(() => zoe.Door.State == OnlineState.Lobby, 5));
            zoe.Door.SetReady(true);
            Assert.IsTrue(Until(() => max.Door.CanLaunch, 2));
            max.Door.Launch();
            Assert.IsTrue(Until(() => zoe.Door.State == OnlineState.Playing, 5));
            max.Door.Leave(); // asked here: the menus come back; the other one plays on, alone, as host
            Assert.AreEqual(1, max.Menus);
            Assert.AreEqual(OnlineState.Outside, max.Door.State);
            Assert.AreEqual(OnlineError.None, max.Door.Error);
            Assert.IsTrue(Until(() => zoe.Door.IsHost, 8));
            CollectionAssert.Contains(zoe.News, "PlayerLeft Max");
            zoe.Session.Leave(); // the pause menu: it already loads the menus itself
            Assert.AreEqual(0, zoe.Menus);
        }

        [Test]
        public void TheScreens_SeeTheTrueGame()
        {
            var max = Add("Max"); var zoe = Add("Zoé");
            OnlineDoor.Current = null;
            var net = new DoorService();
            Assert.IsFalse(net.SteamOpen);
            net.Create(true); net.Leave(); net.Tick(0f); // no network at all: nothing breaks
            Assert.AreEqual(OnlinePhase.Idle, net.Phase);
            try
            {
                OnlineDoor.Current = max.Door;
                Assert.IsTrue(net.SteamOpen);
                net.JoinByCode("oups");
                Assert.AreEqual(OnlineProblem.WrongCode, net.Problem);
                net.Create(true);
                Assert.AreEqual(OnlineProblem.None, net.Problem);
                Assert.IsTrue(Until(() => net.Phase == OnlinePhase.Lobby && net.Code != null && net.Seat(0).Present, 3));
                Assert.IsTrue(net.Seat(0).Host && net.Seat(0).Local && net.Seat(0).Ready);
                Assert.IsFalse(net.Seat(1).Present);
                string first = net.Map;
                net.CycleMap(1); Run(0.5);
                Assert.AreNotEqual(first, net.Map);
                Assert.IsTrue(zoe.Door.Open());
                Assert.IsTrue(Until(() => zoe.Door.FriendRooms().Count == 1 && zoe.Door.FriendRooms()[0].FreeSeats == 3, 5));
                Assert.AreEqual(max.Door.Options.MapId, zoe.Door.FriendRooms()[0].MapId);
                net.SetFriendsOnly(false); Run(0.5);
                Assert.AreEqual(0, zoe.Door.FriendRooms().Count, "private: out of the list");
                net.SetFriendsOnly(true); Run(0.5);
                zoe.Door.Join(zoe.Door.FriendRooms()[0].Id);
                Assert.IsTrue(Until(() => net.Seat(1).Present, 5));
                Assert.AreEqual("Zoé est là.", net.Notice);
                Assert.AreNotEqual(net.Seat(0).Color, net.Seat(1).Color);
                Assert.IsFalse(net.AllReady);
                zoe.Door.SetReady(true);
                Assert.IsTrue(Until(() => net.AllReady, 2));
                net.Start();
                Assert.IsTrue(Until(() => net.Phase == OnlinePhase.Playing, 5));
                zoe.Session.SetPause(true);
                Assert.IsTrue(Until(() => net.Paused, 2));
                Assert.AreEqual("Zoé", net.PausedBy);
                Assert.IsTrue(net.CanResume && !net.PausedHere && zoe.Door.PausedHere);
                max.Session.SetPause(false);
                max.Session.ReturnToLobby();
                Assert.IsTrue(Until(() => net.Phase == OnlinePhase.Lobby, 3), "the lobby again after the match");
                zoe.Door.Leave();
                Assert.IsTrue(Until(() => !net.Seat(1).Present, 5));
                Assert.AreEqual("Zoé a quitté la partie.", net.Notice);
                net.Leave();
                zoe.Door.Create(false); Run(1);
                zoe.Door.Invite(max.Steam.Me.Value); Run(0.5);
                Assert.IsTrue(net.AcceptInvite());
                Assert.IsFalse(net.AcceptInvite(), "once");
                Assert.IsTrue(Until(() => net.Phase == OnlinePhase.Lobby && !net.IsHost && net.Seat(1).Local, 5));
                Assert.IsFalse(net.FriendsOnly);
            }
            finally { OnlineDoor.Current = null; }
        }

        [Test]
        public void SteamClosed_SaysSo_AndCanBeTriedAgain()
        {
            var steam = _world.LogIn(5, "Max");
            bool open = false;
            var door = new SteamDoor((out OnlineError e) => { e = open ? OnlineError.None : OnlineError.SteamClosed; return open ? steam : null; }, "v1", null, null);
            Assert.IsFalse(door.Open());
            Assert.AreEqual(OnlineError.SteamClosed, door.Error);
            open = true;
            Assert.IsTrue(door.Open());
            Assert.AreEqual(OnlineState.Outside, door.State);
            door.Dispose();
        }
    }
}
