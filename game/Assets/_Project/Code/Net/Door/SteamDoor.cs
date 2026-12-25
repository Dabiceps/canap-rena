using System;
using System.Collections.Generic;
using CanapRena.Match.Lobby;
using CanapRena.Net.Game;
using CanapRena.Net.Session;
using CanapRena.Net.Steam;
using CanapRena.Net.Transport;
using UnityEngine;

namespace CanapRena.Net.Door
{
    /// <summary>What the screens call (OnlineDoor), over Steam. Holds no rule of its own: it translates.</summary>
    public sealed class SteamDoor : OnlineDoor, IDisposable
    {
        public delegate ISteamWorld SteamStart(out OnlineError error);

        const double AvatarEvery = 1;
        static readonly OnlineSeat[] Nobody = new OnlineSeat[0];

        readonly SteamStart _start;
        readonly string _version;
        readonly Func<NetSession, int[], OnlineGame> _attach;
        readonly Action _showMenu;
        ISteamWorld _steam;
        SteamOnline _online;
        OnlineGame _game;
        int[] _devices = { LobbyRoster.KeyboardDevice };
        IReadOnlyList<OnlineSeat> _seats = Nobody;
        OnlineError _error;
        double _avatarsAt;
        bool _asked, _inMatch, _moved;

        /// <param name="attach">Makes the session live in the game (null in the tests: they make it live themselves).</param>
        /// <param name="showMenu">Loads the scene of the menus.</param>
        public SteamDoor(SteamStart start, string version, Func<NetSession, int[], OnlineGame> attach, Action showMenu)
        {
            _start = start; _version = version; _attach = attach; _showMenu = showMenu;
        }

        NetSession Session => _online?.Session;
        bool InLobby => Session != null && Session.Phase == SessionPhase.Lobby;

        // ---- to read ----

        public override OnlineState State
        {
            get
            {
                if (_online == null) return OnlineState.Off;
                if (_online.Entering) return OnlineState.Entering;
                if (Session == null) return OnlineState.Outside;
                switch (Session.Phase)
                {
                    case SessionPhase.Joining: return OnlineState.Entering;
                    case SessionPhase.Lobby: return OnlineState.Lobby;
                    case SessionPhase.Loading: return OnlineState.Loading;
                    case SessionPhase.Playing: return OnlineState.Playing;
                    default: return OnlineState.Outside;
                }
            }
        }

        public override OnlineError Error => _error;
        public override IReadOnlyList<OnlineSeat> Seats => _seats;
        public override bool IsHost => Session != null && Session.IsHost;
        public override bool FriendsOnly => _online != null && _online.FriendsOnly;
        public override string Code => _online?.Code;
        public override bool CanLaunch => Session != null && Session.CanLaunch;
        public override bool Paused => Session != null && Session.Paused;
        public override bool CanResume => Paused && (Session.IsHost || PausedHere);
        public override bool PausedHere => Paused && Session.PausedBy == Session.LocalPeer;

        public override string PausedBy
        {
            get
            {
                int by = Session != null ? Session.PausedBy : -1;
                var who = by >= 0 ? Session.Roster.Computers[by] : null;
                return who != null ? who.Name : "";
            }
        }

        public override OnlineOptions Options
        {
            get
            {
                var o = Session != null ? Session.Roster.Options : new LobbyOptions();
                return new OnlineOptions { MapId = o.MapId, Bots = o.Bots, Events = o.Events, TargetScore = o.TargetScore };
            }
        }

        void ReadSeats()
        {
            if (Session == null || Session.LocalPeer < 0) { _seats = Nobody; return; }
            var list = new List<OnlineSeat>();
            foreach (var s in Session.Roster.Seats)
            {
                var c = Session.Roster.Computers[s.Peer];
                if (c == null) continue;
                bool host = s.Peer == Session.Roster.Host;
                list.Add(new OnlineSeat
                {
                    Name = s.Name, Color = s.Color, IsHost = host, Ready = host || c.Ready, Waited = Session.Phase == SessionPhase.Loading && !c.Loaded,
                    LocalIndex = s.Peer == Session.LocalPeer ? s.Local : -1, Avatar = _steam.Avatar(c.Id),
                });
            }
            _seats = list;
        }

        // Several things may move in one frame: the screen draws once, at the end of Update.
        void Moved() => _moved = true;

        // ---- in and out ----

        public override bool Open()
        {
            _error = OnlineError.None;
            if (_online != null) return true;
            _steam = _start(out _error);
            if (_steam == null) { if (_error == OnlineError.None) _error = OnlineError.SteamSilent; return false; }
            _online = new SteamOnline(_steam, _version);
            _online.Began += Began;
            _online.Ended += Ended;
            _online.Invited += TellInvited;
            Moved();
            return true;
        }

        public override void Create(bool friendsOnly, params int[] devices) { if (Prepare(devices)) _online.Create(friendsOnly, _devices.Length); }
        public override void JoinByCode(string code, params int[] devices) { if (Prepare(devices)) _online.JoinByCode(code, _devices.Length); }
        public override void Join(ulong room, params int[] devices) { if (Prepare(devices)) _online.JoinLobby(room, _devices.Length); }

        bool Prepare(int[] devices)
        {
            if (!Open()) { TellFailed(_error); return false; }
            Leave();
            if (devices != null && devices.Length > 0) _devices = devices;
            Moved();
            return true;
        }

        public override void Leave()
        {
            _error = OnlineError.None;
            if (_online == null) return;
            _asked = true;
            _online.Leave();
            _asked = false;
            Moved();
        }

        void Began(NetSession session)
        {
            _inMatch = false;
            _game = _attach?.Invoke(session, _devices);
            session.Changed += Moved;
            session.Launching += () => { _inMatch = true; Moved(); };
            session.Started += Moved;
            session.BackInLobby += () => { _inMatch = false; Moved(); _showMenu?.Invoke(); };
            session.Noticed += Heard;
            Moved();
        }

        void Ended(CloseReason reason)
        {
            bool inMatch = _inMatch;
            _inMatch = false;
            if (_game != null) UnityEngine.Object.Destroy(_game.gameObject);
            _game = null;
            _error = Why(reason);
            Moved();
            // Left without having asked here: the pause menu closed the scene and already loads the next one.
            if (inMatch && (reason != CloseReason.Left || _asked)) _showMenu?.Invoke();
            if (_error != OnlineError.None) TellFailed(_error);
        }

        void Heard(SessionNotice n)
        {
            Moved();
            switch (n.Kind)
            {
                case NoticeKind.Joined: TellNews(OnlineNews.Joined, n.Name); break;
                case NoticeKind.PlayerLeft: TellNews(OnlineNews.PlayerLeft, n.Name); break;
                case NoticeKind.NewHost: TellNews(OnlineNews.NewHost, n.Name); break;
                case NoticeKind.Paused: TellNews(OnlineNews.Paused, n.Name); break;
                case NoticeKind.Resumed: TellNews(OnlineNews.Resumed, n.Name); break;
            }
        }

        static OnlineError Why(CloseReason reason)
        {
            switch (reason)
            {
                case CloseReason.OtherVersion: return OnlineError.OtherVersion;
                case CloseReason.Full: return OnlineError.Full;
                case CloseReason.MatchRunning: return OnlineError.MatchRunning;
                case CloseReason.NoAnswer: return OnlineError.NoAnswer;
                case CloseReason.WrongCode: return OnlineError.WrongCode;
                case CloseReason.NotOurs: return OnlineError.NotOurs;
                case CloseReason.ConnectionLost: return OnlineError.ConnectionLost;
                case CloseReason.Unsupported: return OnlineError.Unsupported;
                default: return OnlineError.None;
            }
        }

        // ---- friends ----

        public override List<OnlineRoom> FriendRooms()
        {
            var rooms = new List<OnlineRoom>();
            if (_online != null) foreach (var g in _online.FriendGames()) rooms.Add(new OnlineRoom { Id = g.Lobby, Friend = g.Friend, MapId = g.MapId, FreeSeats = g.FreeSeats, SameVersion = g.SameVersion });
            return rooms;
        }

        public override List<OnlineFriend> OnlineFriends()
        {
            var friends = new List<OnlineFriend>();
            if (_steam != null) foreach (var f in _steam.OnlineFriends()) friends.Add(new OnlineFriend { Id = f.Id.Value, Name = SessionRoster.Clean(f.Name) });
            return friends;
        }

        public override void Invite(ulong friend) => _online?.Invite(new PeerId(friend));
        public override bool ShowInvite() => _online != null && _online.ShowInvite();

        // ---- in the lobby ----

        public override void SetReady(bool ready) => Session?.SetReady(ready);

        public override void CycleColor(int localIndex, int direction)
        {
            if (!InLobby || direction == 0) return;
            var seats = Session.Roster.Seats;
            var mine = seats.Find(s => s.Peer == Session.LocalPeer && s.Local == localIndex);
            if (mine == null) return;
            int count = LobbyRoster.ColorCount, step = direction > 0 ? 1 : count - 1;
            for (int c = (mine.Color + step) % count; c != mine.Color; c = (c + step) % count)
                if (!seats.Exists(s => s.Color == c)) { Session.SetColor(localIndex, c); return; }
        }

        public override void SetDevices(params int[] devices)
        {
            if (!InLobby || devices == null || devices.Length == 0) return;
            _devices = devices;
            if (_game != null) _game.SetDevices(devices);
            else Session.SetLocalPlayers(devices.Length);
        }

        public override void SetOptions(OnlineOptions o) => Session?.SetOptions(new LobbyOptions { MapId = o.MapId, Bots = o.Bots, Events = o.Events, TargetScore = o.TargetScore });
        public override void SetFriendsOnly(bool friendsOnly) { if (InLobby && IsHost) { _online.SetFriendsOnly(friendsOnly); Moved(); } }
        public override bool Launch() => Session != null && Session.Launch(Guid.NewGuid().GetHashCode());

        // ---- the loop ----

        /// <summary>Every frame, before the session's own Update.</summary>
        public void Update(double now)
        {
            if (_online == null) return;
            bool entering = _online.Entering;
            _online.Update(now);
            if (entering != _online.Entering) Moved();
            if (now >= _avatarsAt)
            {
                _avatarsAt = now + AvatarEvery;
                foreach (var s in _seats) if (s.Avatar == null) { ReadSeats(); if (HasNewAvatar()) Moved(); break; }
            }
            if (!_moved) return;
            _moved = false;
            ReadSeats();
            _faces = Faces();
            TellChanged();
        }

        int _faces;
        int Faces() { int n = 0; foreach (var s in _seats) if (s.Avatar != null) n++; return n; }
        bool HasNewAvatar() => Faces() != _faces;

        public void Dispose() { _online?.Dispose(); _online = null; _steam = null; }
    }
}
