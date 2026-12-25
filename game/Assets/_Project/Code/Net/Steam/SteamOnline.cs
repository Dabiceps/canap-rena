using System;
using System.Collections.Generic;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Steam
{
    /// <summary>A friend's game that can be seen in the list.</summary>
    public struct OpenGame { public ulong Lobby; public string Friend, MapId; public int FreeSeats; public bool SameVersion; }

    /// <summary>
    /// The way in and out of an online session with Steam: create, invite, join (invitation, friends list, code), leave. The Steam lobby is
    /// only a sign on the door; NetSession decides who is in. Knows no screen.
    /// </summary>
    public sealed class SteamOnline : IDisposable
    {
        /// <summary>Written on our lobbies: the test number 480 is shared by the whole world.</summary>
        const string Mark = "respell", MarkValue = "1", Version = "version", Host = "host", Secret = "secret", Open = "friends", Seats = "seats", Map = "map";
        const double EnterTimeout = 15, CreateAgain = 5;

        readonly ISteamWorld _steam;
        readonly SteamRelay _relay;
        readonly string _version;
        readonly Dictionary<string, string> _written = new Dictionary<string, string>();
        ulong _lobby, _entering;
        double _now, _enteringSince, _createAt;
        bool _creating;
        int _secret, _players;
        PeerId _wanted;

        public NetSession Session { get; private set; }
        /// <summary>False = private: by invitation or code only.</summary>
        public bool FriendsOnly { get; private set; }
        public bool Entering => _entering != 0;
        public ulong Lobby => _lobby;
        /// <summary>Null until somebody can join with it.</summary>
        public string Code => Session != null && Session.LocalPeer >= 0 ? JoinCode.Write(Session.Roster.Computers[Session.Roster.Host].Id, _secret) : null;

        /// <summary>A session exists: give it to OnlineGame, which makes it live.</summary>
        public event Action<NetSession> Began;
        /// <summary>It is over, or it could not begin. Left = the player asked for it.</summary>
        public event Action<CloseReason> Ended;
        /// <summary>The player accepted an invitation. The screen decides (it may have to leave a match first), then calls JoinLobby.</summary>
        public event Action<ulong> Invited;

        public SteamOnline(ISteamWorld steam, string version)
        {
            _steam = steam;
            _version = version;
            _relay = new SteamRelay(steam) { Allowed = IsWelcome };
            steam.LobbyAsked += l => Invited?.Invoke(l);
        }

        bool IsWelcome(PeerId p) => Session != null && (Session.IsHost || p == _wanted || Session.Roster.IndexOf(p) >= 0);

        public void Create(bool friendsOnly, int localPlayers = 1)
        {
            Leave();
            FriendsOnly = friendsOnly;
            _secret = Guid.NewGuid().ToByteArray()[0];
            Begin(NetSession.Create(_relay, _version, _steam.MyName, localPlayers, _secret.ToString()));
        }

        public void JoinByCode(string code, int localPlayers = 1)
        {
            Leave();
            if (!JoinCode.TryRead(code, out var host, out int secret) || host == _steam.Me) { Ended?.Invoke(CloseReason.WrongCode); return; }
            FriendsOnly = false; // not known from here: the careful answer, should this computer become the host
            _secret = secret;
            Join(host, localPlayers);
        }

        public void JoinLobby(ulong lobby, int localPlayers = 1)
        {
            if (lobby == 0 || lobby == _lobby && Session != null) return;
            Leave();
            _entering = lobby;
            _enteringSince = _now;
            _players = localPlayers;
            _steam.EnterLobby(lobby, result => Entered(lobby, result));
        }

        void Entered(ulong lobby, CloseReason result)
        {
            if (_entering != lobby) { if (result == CloseReason.None && lobby != _lobby) _steam.LeaveLobby(lobby); return; } // changed their mind meanwhile
            _entering = 0;
            if (result == CloseReason.None)
            {
                if (_steam.Read(lobby, Mark) != MarkValue) result = CloseReason.NotOurs;
                else if (_steam.Read(lobby, Version) != _version) result = CloseReason.OtherVersion;
                else if (!ulong.TryParse(_steam.Read(lobby, Host), out ulong host) || host == 0 || host == _steam.Me.Value || !int.TryParse(_steam.Read(lobby, Secret), out int secret)) result = CloseReason.NoAnswer;
                else
                {
                    _lobby = lobby;
                    _secret = secret;
                    FriendsOnly = _steam.Read(lobby, Open) == "1";
                    Join(new PeerId(host), _players);
                    return;
                }
                _steam.LeaveLobby(lobby);
            }
            Ended?.Invoke(result);
        }

        void Join(PeerId host, int localPlayers)
        {
            _wanted = host;
            Begin(NetSession.Join(_relay, host, _version, _steam.MyName, localPlayers, _secret.ToString()));
        }

        void Begin(NetSession session)
        {
            if (session.Phase == SessionPhase.Closed) { DropLobby(); Ended?.Invoke(session.Reason); return; }
            Session = session;
            session.Closed += reason => { if (Session != session) return; Forget(); Ended?.Invoke(reason); };
            Began?.Invoke(session);
        }

        /// <summary>Leaves whatever is going on; the others are told.</summary>
        public void Leave()
        {
            _entering = 0;
            Session?.Leave();
        }

        void Forget()
        {
            Session = null;
            _wanted = default;
            DropLobby();
        }

        void DropLobby()
        {
            if (_lobby != 0) _steam.LeaveLobby(_lobby);
            _lobby = 0;
            _written.Clear();
        }

        /// <summary>Every frame, before the session's own Update; it also goes on when there is no session.</summary>
        public void Update(double now)
        {
            _now = now;
            _steam.Pump();
            if (_entering != 0 && now - _enteringSince > EnterTimeout) { _entering = 0; Ended?.Invoke(CloseReason.NoAnswer); }
            if (Session == null) { _relay.Update(now); while (_relay.TryReceive(out _)) { } return; }
            KeepLobby();
        }

        // The sign on the door follows the session, even when its host has changed.
        void KeepLobby()
        {
            var s = Session;
            if (s.LocalPeer < 0) return;
            if (_lobby == 0)
            {
                if (!s.IsHost || _creating || _now < _createAt) return;
                _creating = true;
                _createAt = _now + CreateAgain;
                _steam.CreateLobby(FriendsOnly, SessionRoster.MaxPlayers, lobby =>
                {
                    _creating = false;
                    if (lobby == 0) return;
                    if (Session != s) { _steam.LeaveLobby(lobby); _createAt = 0; return; }
                    _lobby = lobby;
                    _written.Clear();
                });
                return;
            }
            if (!_steam.Owns(_lobby)) { _written.Clear(); return; }
            Say(Version, _version);
            Say(Host, s.Roster.Computers[s.Roster.Host].Id.ToString());
            Say(Secret, _secret.ToString());
            if (Say(Open, FriendsOnly ? "1" : "0")) _steam.SetFriendsOnly(_lobby, FriendsOnly);
            Say(Seats, s.Roster.FreeSeats.ToString());
            Say(Map, s.Roster.Options.MapId);
            Say(Mark, MarkValue);
            string open = s.Phase == SessionPhase.Lobby && s.Roster.FreeSeats > 0 ? "1" : "0";
            if (_written.TryGetValue("", out var was) && was == open) return;
            _written[""] = open;
            _steam.SetJoinable(_lobby, open == "1");
        }

        bool Say(string key, string value)
        {
            if (_written.TryGetValue(key, out var was) && was == value) return false;
            _written[key] = value;
            _steam.Write(_lobby, key, value);
            return true;
        }

        /// <summary>The host changes its mind; the lobby follows at the next Update.</summary>
        public void SetFriendsOnly(bool friendsOnly) => FriendsOnly = friendsOnly;

        public bool ShowInvite() => _lobby != 0 && _steam.ShowInvite(_lobby);
        public void Invite(PeerId friend) { if (_lobby != 0) _steam.Invite(_lobby, friend); }

        /// <summary>Games of friends, only ours. Ask every few seconds: Steam answers a little later.</summary>
        public List<OpenGame> FriendGames()
        {
            var games = new List<OpenGame>();
            foreach (var l in _steam.FriendLobbies())
                if (_steam.Read(l.Lobby, Mark) == MarkValue && _steam.Read(l.Lobby, Open) == "1" && !games.Exists(g => g.Lobby == l.Lobby))
                    games.Add(new OpenGame { Lobby = l.Lobby, Friend = SessionRoster.Clean(l.Name), MapId = _steam.Read(l.Lobby, Map), FreeSeats = int.TryParse(_steam.Read(l.Lobby, Seats), out int free) ? free : 0, SameVersion = _steam.Read(l.Lobby, Version) == _version });
            return games;
        }

        /// <summary>The game is closing: a short wait at most, so that the others know at once.</summary>
        public void Dispose()
        {
            Leave();
            _relay.Dispose();
            for (int i = 0; i < 50 && !_relay.Quiet; i++) { _steam.Pump(); _relay.Update(_now += 0.01); System.Threading.Thread.Sleep(10); }
            _steam.Dispose();
        }
    }
}
