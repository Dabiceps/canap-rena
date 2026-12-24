using System;
using System.Collections.Generic;
using CanapRena.Net.Play;
using CanapRena.Net.State;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Session
{
    public enum SessionPhase { Joining, Lobby, Loading, Playing, Closed }

    /// <summary>Why a session ended or could not begin. The texts for the player are on the screen side.</summary>
    public enum CloseReason : byte { None, Left, OtherVersion, Full, MatchRunning, NoAnswer, ConnectionLost, NotOurs, Unsupported, WrongCode }

    public enum NoticeKind { Joined, PlayerLeft, NewHost, Paused, Resumed, Resynced }

    public struct SessionNotice { public NoticeKind Kind; public int Peer; public string Name; }

    /// <summary>
    /// A group of computers from the lobby to the podium and back. The host holds the truth of the lobby; when it goes, the first of the
    /// others takes over, in the lobby as in a match. Knows neither Steam nor the screens: a transport under it, events above.
    /// </summary>
    public sealed class NetSession : IDisposable
    {
        /// <summary>To change with any change of the messages.</summary>
        public const int Protocol = 3;
        const string Key = "RESPELL";
        const double JoinTimeout = 12, SilentLobby = 12, SilentLoading = 45, SilentMatch = 5, ClaimTimeout = 2, AloneTimeout = 3, HandoverTimeout = 6;

        enum Message : byte { Hello = 33, Refuse = 34, Welcome = 35, Roster = 36, Ask = 37, Launch = 38, Go = 39, Pause = 40, Lobby = 41, Bye = 42, Ping = 43, NewHost = 44 }
        enum Ask : byte { Ready = 1, NotReady = 2, Color = 3, Seats = 4, Pause = 5, Resume = 6, Loaded = 7 }

        readonly ITransport _transport;
        readonly string _build, _name, _pass;
        readonly WireWriter _out = new WireWriter();
        readonly double[] _heard = new double[SessionRoster.MaxPlayers];
        PeerId _hostId;
        double _now, _since, _pingAt, _knockAt;
        int[] _owners;
        int _seatsWanted, _knocks;

        // change of host
        bool _handover;
        double _handoverAt;
        readonly Dictionary<int, byte[]> _claims = new Dictionary<int, byte[]>();

        public SessionPhase Phase { get; private set; } = SessionPhase.Joining;
        public CloseReason Reason { get; private set; }
        public SessionRoster Roster { get; private set; } = new SessionRoster();
        public int LocalPeer { get; private set; } = -1;
        public bool IsHost => LocalPeer >= 0 && LocalPeer == Roster.Host;
        public NetMatch Match { get; private set; }
        public MatchRecipe Recipe { get; private set; }
        /// <summary>During a match: the computer of each human player, in the order of the ids.</summary>
        public IReadOnlyList<Seat> Players { get; private set; }
        public bool Paused { get; private set; }
        public int PausedBy { get; private set; } = -1;
        public ITransport Transport => _transport;

        /// <summary>The lobby moved: read Roster again.</summary>
        public event Action Changed;
        /// <summary>Build the match of Recipe, then call MatchReady.</summary>
        public event Action Launching;
        /// <summary>Everybody is ready: the first step is now.</summary>
        public event Action Started;
        public event Action BackInLobby;
        public event Action<SessionNotice> Noticed;
        public event Action<CloseReason> Closed;

        NetSession(ITransport transport, string build, string name, string pass)
        {
            _transport = transport;
            _build = build;
            _name = SessionRoster.Clean(name);
            _pass = pass;
        }

        /// <summary>Opens a session: this computer is the host. Without the same pass nobody gets in; it stays valid when the host changes.</summary>
        public static NetSession Create(ITransport transport, string build, string name, int localPlayers = 1, string pass = "")
        {
            var s = new NetSession(transport, build, name, pass) { LocalPeer = 0, Phase = SessionPhase.Lobby, _hostId = transport.Local };
            s.Roster.Computers[0] = new Computer { Id = transport.Local, Name = s._name, Ready = true };
            s.Roster.SetSeats(0, localPlayers);
            if (StateSupport.Error != null) s.Close(CloseReason.Unsupported);
            return s;
        }

        public static NetSession Join(ITransport transport, PeerId host, string build, string name, int localPlayers = 1, string pass = "")
        {
            var s = new NetSession(transport, build, name, pass) { _hostId = host, _seatsWanted = localPlayers, _since = double.NaN };
            if (StateSupport.Error != null) s.Close(CloseReason.Unsupported);
            return s;
        }

        // ---- what the screens ask ----

        public void SetReady(bool ready) { if (Phase == SessionPhase.Lobby) Request(ready ? Ask.Ready : Ask.NotReady, 0, 0); }
        /// <summary>The next free colour from this one on, for one of the local players.</summary>
        public void SetColor(int localIndex, int color) { if (Phase == SessionPhase.Lobby) Request(Ask.Color, localIndex, color); }
        /// <summary>Players of this computer (couch).</summary>
        public void SetLocalPlayers(int count) { if (Phase == SessionPhase.Lobby) Request(Ask.Seats, count, 0); }
        public void SetPause(bool on) { if (Phase == SessionPhase.Playing) Request(on ? Ask.Pause : Ask.Resume, 0, 0); }

        /// <summary>Host only.</summary>
        public void SetOptions(LobbyOptions options)
        {
            if (!IsHost || Phase != SessionPhase.Lobby) return;
            Roster.Options = options;
            ShareRoster();
        }

        public bool CanLaunch => IsHost && Phase == SessionPhase.Lobby && Roster.EveryoneReady && Roster.Seats.Count + BotsThatFit >= 2;
        int BotsThatFit => Math.Min(Roster.Options.Bots, Roster.FreeSeats);

        /// <summary>Host only.</summary>
        public bool Launch(int seed)
        {
            if (!CanLaunch) return false;
            var o = Roster.Options;
            var recipe = new MatchRecipe { MapId = o.MapId, Seed = seed, Humans = Roster.Seats.Count, Bots = BotsThatFit, Events = o.Events, TargetScore = o.TargetScore };
            _out.Clear().Byte((int)Message.Launch).Text(recipe.MapId).Long((ulong)(uint)recipe.Seed).Byte(recipe.Humans).Byte(recipe.Bots).Bool(recipe.Events).Byte(recipe.TargetScore);
            Roster.Write(_out);
            ToAll(Delivery.Reliable);
            StartLoading(recipe);
            return true;
        }

        /// <summary>Host only: the match is over (or given up), everybody goes back to the lobby together.</summary>
        public void ReturnToLobby()
        {
            if (!IsHost || Phase != SessionPhase.Playing && Phase != SessionPhase.Loading) return;
            foreach (var c in Roster.Computers) if (c != null) c.Ready = false;
            Roster.Computers[LocalPeer].Ready = true;
            _out.Clear().Byte((int)Message.Lobby);
            Roster.Write(_out);
            ToAll(Delivery.Reliable);
            EnterLobby();
        }

        /// <summary>The scene is loaded and the match built from Recipe.</summary>
        public void MatchReady(MatchSimulation match, EventGate events = null)
        {
            if (Phase != SessionPhase.Loading) return;
            var run = new RollbackMatch(match, Recipe.Humans, events: events);
            Match = new NetMatch(run, _owners, SessionRoster.MaxPlayers, LocalPeer, Roster.Host, SendTo, _now);
            for (int i = 0; i < Roster.Computers.Length; i++) if (Roster.Computers[i] == null) Match.PeerLeft(i);
            Request(Ask.Loaded, 0, 0);
        }

        public void Leave()
        {
            if (Phase == SessionPhase.Closed) return;
            _out.Clear().Byte((int)Message.Bye);
            if (LocalPeer >= 0) ToAll(Delivery.Reliable);
            Close(CloseReason.Left);
        }

        public void Dispose() { Leave(); _transport.Dispose(); }

        // ---- the loop ----

        /// <summary>Every frame, whatever the phase: reads the network.</summary>
        public void Update(double now)
        {
            _now = now;
            if (Phase == SessionPhase.Closed) { _transport.Update(now); while (_transport.TryReceive(out _)) { } return; }
            if (double.IsNaN(_since)) // first look at the clock: knocks at the door
            {
                _since = now;
                _knockAt = now;
            }
            if (Phase == SessionPhase.Joining && _knockAt > 0 && now >= _knockAt)
            {
                _knockAt = 0;
                _knocks++;
                _transport.Send(_hostId, Hello().Data, _out.Length, Delivery.Reliable);
            }
            if (_since == 0) { _since = now; for (int i = 0; i < _heard.Length; i++) _heard[i] = now; }
            _transport.Update(now);
            while (Phase != SessionPhase.Closed && _transport.TryReceive(out var e))
            {
                if (e.Kind == TransportEventKind.Left) { LinkLost(e.From); continue; }
                try { Receive(e.From, e.Data); }
                catch (WireException) { }   // nonsense: ignored, the sender will be missed soon enough if it only says that
                catch (StateException) { LeaveBroken(); }
            }
            if (Phase == SessionPhase.Closed) return;
            if (Phase == SessionPhase.Joining) { if (now - _since > JoinTimeout) Close(CloseReason.NoAnswer); return; }
            WatchSilence();
            if (_handover) Handover();
            if (now >= _pingAt)
            {
                _pingAt = now + 1;
                _out.Clear().Byte((int)Message.Ping);
                ToAll(Delivery.Fast);
            }
        }

        /// <summary>One step of the match, every StepSeconds / Match.Speed, after the local presses were given to Match.</summary>
        public void FixedStep(double now)
        {
            if (Phase != SessionPhase.Playing) return;
            _now = now;
            Match.FixedStep(now);
        }

        WireWriter Hello() => _out.Clear().Byte((int)Message.Hello).Text(Key).Number(Protocol).Text(_build).Text(_pass).Text(_name).Byte(_seatsWanted);

        void SendTo(int peer, WireWriter message, Delivery delivery)
        {
            var c = Roster.Computers[peer];
            if (c != null && peer != LocalPeer) _transport.Send(c.Id, message.Data, message.Length, delivery);
        }

        // Host to everybody; the others to everybody too when it is about leaving or being alive.
        void ToAll(Delivery delivery) { for (int i = 0; i < Roster.Computers.Length; i++) SendTo(i, _out, delivery); }

        void ShareRoster()
        {
            _out.Clear().Byte((int)Message.Roster);
            Roster.Write(_out);
            ToAll(Delivery.Reliable);
            Changed?.Invoke();
        }

        void Request(Ask what, int a, int b)
        {
            if (IsHost) { Answer(LocalPeer, what, a, b); return; }
            SendTo(Roster.Host, _out.Clear().Byte((int)Message.Ask).Byte((int)what).Byte(a).Byte(b), Delivery.Reliable);
        }

        void Receive(PeerId from, byte[] data)
        {
            var r = new WireReader(data);
            int kind = r.Byte();
            int peer = Roster.IndexOf(from);
            if (peer >= 0) _heard[peer] = _now;
            if (kind < 32)
            {
                if (peer < 0 || Match == null) return;
                if ((MatchMessage)kind == MatchMessage.Claim) { _claims[peer] = data; return; }
                if (Phase == SessionPhase.Playing) Match.Receive(peer, (MatchMessage)kind, r, _now);
                return;
            }
            switch ((Message)kind)
            {
                case Message.Hello:
                    if (peer >= 0) LinkLost(from); // they closed the game and came back before we noticed
                    Knock(from, r);
                    return;
                case Message.Refuse: if (Phase == SessionPhase.Joining && from == _hostId) Close((CloseReason)r.Byte()); return;
                case Message.Welcome:
                    if (Phase != SessionPhase.Joining || from != _hostId) return;
                    int index = r.Byte();
                    var roster = SessionRoster.Read(r);
                    if (index >= SessionRoster.MaxPlayers || roster.Computers[index] == null) throw new WireException("no place for us");
                    LocalPeer = index;
                    Roster = roster;
                    for (int i = 0; i < _heard.Length; i++) _heard[i] = _now;
                    Phase = SessionPhase.Lobby;
                    Changed?.Invoke();
                    return;
                case Message.Bye: LinkLost(from); return;
                case Message.Ask: if (IsHost && peer >= 0) Answer(peer, (Ask)r.Byte(), r.Byte(), r.Byte()); return;
                case Message.NewHost:
                    // The one that takes over says so once it has heard the survivors: from now on it is the host.
                    if (!_handover || peer < 0) return;
                    TakeHost(peer, SessionRoster.Read(r));
                    return;
            }
            if (peer < 0 || peer != Roster.Host || Phase == SessionPhase.Joining) return; // the rest only comes from the host
            switch ((Message)kind)
            {
                case Message.Roster:
                    var before = Roster;
                    Roster = SessionRoster.Read(r);
                    for (int i = 0; i < Roster.Computers.Length; i++)
                    {
                        if (Roster.Computers[i] != null && before.Computers[i] == null) { _heard[i] = _now; Notice(NoticeKind.Joined, i, Roster.Computers[i].Name); }
                        if (Roster.Computers[i] == null && before.Computers[i] != null) Gone(i, before.Computers[i].Name);
                    }
                    Changed?.Invoke();
                    break;
                case Message.Launch:
                    if (Phase != SessionPhase.Lobby) return;
                    var recipe = new MatchRecipe { MapId = r.Text(64), Seed = (int)(uint)r.Long(), Humans = r.Byte(), Bots = r.Byte(), Events = r.Bool(), TargetScore = r.Byte() };
                    Roster = SessionRoster.Read(r);
                    if (recipe.Humans != Roster.Seats.Count || recipe.Players > SessionRoster.MaxPlayers) throw new WireException("impossible match");
                    StartLoading(recipe);
                    break;
                case Message.Go: Begin(); break;
                case Message.Pause: ApplyPause(r.Bool(), r.Byte()); break;
                case Message.Lobby:
                    Roster = SessionRoster.Read(r);
                    EnterLobby();
                    break;
            }
        }

        // ---- host: the door and the requests ----

        void Knock(PeerId from, WireReader r)
        {
            if (!IsHost) return;
            var refusal = CloseReason.None;
            string name = "";
            int seats = 1;
            if (r.Text(16) != Key) refusal = CloseReason.NotOurs;
            else if (r.Number() != Protocol || r.Text(128) != _build) refusal = CloseReason.OtherVersion;
            else
            {
                bool knows = r.Text(64) == _pass;
                name = SessionRoster.Clean(r.Text(256));
                seats = Math.Max(1, r.Byte());
                if (!knows) refusal = CloseReason.WrongCode;
                else if (Phase != SessionPhase.Lobby) refusal = CloseReason.MatchRunning;
                else if (Roster.FreeSeats < seats) refusal = CloseReason.Full;
            }
            if (refusal != CloseReason.None)
            {
                _out.Clear().Byte((int)Message.Refuse).Byte((int)refusal);
                _transport.Send(from, _out.Data, _out.Length, Delivery.Reliable);
                return;
            }
            int index = Array.IndexOf(Roster.Computers, null);
            Roster.Computers[index] = new Computer { Id = from, Name = name };
            Roster.SetSeats(index, seats);
            _heard[index] = _now;
            _out.Clear().Byte((int)Message.Welcome).Byte(index);
            Roster.Write(_out);
            SendTo(index, _out, Delivery.Reliable);
            Notice(NoticeKind.Joined, index, name);
            ShareRoster();
        }

        void Answer(int peer, Ask what, int a, int b)
        {
            var computer = Roster.Computers[peer];
            switch (what)
            {
                case Ask.Ready: case Ask.NotReady:
                    if (Phase != SessionPhase.Lobby) return;
                    computer.Ready = what == Ask.Ready;
                    ShareRoster();
                    break;
                case Ask.Color:
                    var seat = Roster.Seats.Find(s => s.Peer == peer && s.Local == a);
                    if (Phase != SessionPhase.Lobby || seat == null) return;
                    int old = seat.Color;
                    seat.Color = -1;
                    seat.Color = Roster.FreeColor(b);
                    if (seat.Color != old) ShareRoster();
                    break;
                case Ask.Seats: if (Phase == SessionPhase.Lobby && Roster.SetSeats(peer, a)) ShareRoster(); break;
                case Ask.Pause: case Ask.Resume:
                    // Anybody may pause; the one who did, or the host, resumes.
                    bool on = what == Ask.Pause;
                    if (Phase != SessionPhase.Playing || on == Paused || !on && peer != PausedBy && peer != LocalPeer) return;
                    SayPause(on, peer);
                    break;
                case Ask.Loaded:
                    if (Phase != SessionPhase.Loading) return;
                    computer.Loaded = true;
                    GoIfLoaded();
                    if (Phase == SessionPhase.Loading) ShareRoster(); // the others see who is awaited
                    break;
            }
        }

        void SayPause(bool on, int peer)
        {
            _out.Clear().Byte((int)Message.Pause).Bool(on).Byte(peer);
            ToAll(Delivery.Reliable);
            ApplyPause(on, peer);
        }

        void GoIfLoaded()
        {
            if (!IsHost || Phase != SessionPhase.Loading || Match == null) return;
            foreach (var c in Roster.Computers) if (c != null && !c.Loaded) return;
            _out.Clear().Byte((int)Message.Go);
            ToAll(Delivery.Reliable);
            Begin();
        }

        // ---- phases ----

        void StartLoading(MatchRecipe recipe)
        {
            Recipe = recipe;
            Match = null;
            Paused = false;
            Players = new List<Seat>(Roster.Seats);
            _owners = new int[recipe.Humans];
            for (int i = 0; i < _owners.Length; i++) _owners[i] = Roster.Seats[i].Peer;
            foreach (var c in Roster.Computers) if (c != null) c.Loaded = false;
            for (int i = 0; i < _heard.Length; i++) _heard[i] = _now;
            Phase = SessionPhase.Loading;
            Launching?.Invoke();
        }

        void Begin()
        {
            if (Phase != SessionPhase.Loading || Match == null) return;
            for (int i = 0; i < _heard.Length; i++) _heard[i] = _now;
            Phase = SessionPhase.Playing;
            Started?.Invoke();
        }

        void ApplyPause(bool on, int peer)
        {
            if (Phase != SessionPhase.Playing) return;
            Paused = on;
            PausedBy = on ? peer : -1;
            Match.Paused = on;
            Notice(on ? NoticeKind.Paused : NoticeKind.Resumed, peer, NameOf(peer));
        }

        void EnterLobby()
        {
            Match = null;
            Recipe = null;
            Paused = false;
            Phase = SessionPhase.Lobby;
            BackInLobby?.Invoke();
            Changed?.Invoke();
        }

        void Close(CloseReason reason)
        {
            if (Phase == SessionPhase.Closed) return;
            Phase = SessionPhase.Closed;
            Reason = reason;
            Match = null;
            foreach (var c in Roster.Computers) if (c != null && c.Id != _transport.Local) _transport.Close(c.Id);
            if (LocalPeer < 0) _transport.Close(_hostId);
            Closed?.Invoke(reason);
        }

        // A whole state arrived damaged: this match can no longer be trusted.
        void LeaveBroken()
        {
            _out.Clear().Byte((int)Message.Bye);
            ToAll(Delivery.Reliable);
            Close(CloseReason.ConnectionLost);
        }

        string NameOf(int peer) => peer >= 0 && peer < Roster.Computers.Length && Roster.Computers[peer] != null ? Roster.Computers[peer].Name : "";
        void Notice(NoticeKind kind, int peer, string name) => Noticed?.Invoke(new SessionNotice { Kind = kind, Peer = peer, Name = name });

        // ---- departures ----

        void WatchSilence()
        {
            double patience = Phase == SessionPhase.Lobby ? SilentLobby : Phase == SessionPhase.Loading ? SilentLoading : SilentMatch;
            for (int i = 0; i < Roster.Computers.Length; i++)
                if (i != LocalPeer && Roster.Computers[i] != null && (IsHost || i == Roster.Host) && _now - _heard[i] > patience) { LinkLost(Roster.Computers[i].Id); return; }
        }

        void LinkLost(PeerId id)
        {
            if (Phase == SessionPhase.Joining)
            {
                if (id != _hostId || _knockAt > 0) return;
                if (_knocks >= 3) Close(CloseReason.NoAnswer);
                else _knockAt = _now + 1; // the line of a session just left may still be closing
                return;
            }
            int peer = Roster.IndexOf(id);
            if (peer < 0 || peer == LocalPeer) return;
            if (IsHost)
            {
                string name = NameOf(peer);
                _transport.Close(id);
                Roster.Remove(peer);
                Gone(peer, name);
                ShareRoster();
                GoIfLoaded();
            }
            else if (peer == Roster.Host) HostLost(peer);
            // else: the host will say so, it is the one that decides
        }

        void Gone(int peer, string name)
        {
            Match?.PeerLeft(peer);
            _claims.Remove(peer);
            Notice(NoticeKind.PlayerLeft, peer, name);
            if (IsHost && Paused && PausedBy == peer) SayPause(false, peer); // nobody stays stuck in the pause of someone who left
        }

        void HostLost(int host)
        {
            if (_handover) // the second one to vanish: when nobody at all has spoken since the first, the line that is cut is ours
            {
                bool heard = false;
                for (int i = 0; i < Roster.Computers.Length; i++) heard |= Roster.Computers[i] != null && i != LocalPeer && _heard[i] > _handoverAt;
                if (!heard) { Close(CloseReason.ConnectionLost); return; }
            }
            string name = NameOf(host);
            _transport.Close(Roster.Computers[host].Id);
            Roster.Remove(host);
            Gone(host, name);
            _handover = true;
            _handoverAt = _now;
            int next = Array.FindIndex(Roster.Computers, c => c != null);
            Roster.Host = next;
            for (int i = 0; i < _heard.Length; i++) _heard[i] = _now; // a full delay again for each of the others
            if (next == LocalPeer) return;
            _out.Clear().Byte((int)MatchMessage.Claim);
            if (Match != null) { Match.WriteClaim(_out); SendTo(next, _out, Delivery.Reliable); }
        }

        void Handover()
        {
            if (!IsHost)
            {
                if (_now - _handoverAt > HandoverTimeout) Close(CloseReason.ConnectionLost); // the next one does not agree: we are the lost ones
                return;
            }
            if (Match != null && _now - _handoverAt < ClaimTimeout)
                for (int i = 0; i < Roster.Computers.Length; i++) if (Roster.Computers[i] != null && i != LocalPeer && !_claims.ContainsKey(i)) return;
            // Nobody else speaks either: the line that is cut is ours.
            bool others = false, heard = false;
            for (int i = 0; i < Roster.Computers.Length; i++)
                if (Roster.Computers[i] != null && i != LocalPeer) { others = true; heard |= _heard[i] > _handoverAt || _claims.ContainsKey(i); }
            if (others && !heard)
            {
                if (_now - _handoverAt > AloneTimeout) Close(CloseReason.ConnectionLost);
                return;
            }
            foreach (var claim in _claims)
                try { var r = new WireReader(claim.Value); r.Byte(); Match?.ReadClaim(claim.Key, r); } catch (WireException) { }
            _claims.Clear();
            _handover = false;
            _out.Clear().Byte((int)Message.NewHost);
            Roster.Write(_out);
            ToAll(Delivery.Reliable);
            Match?.SetHost(LocalPeer, _now);
            Notice(NoticeKind.NewHost, LocalPeer, NameOf(LocalPeer));
            Roster.Computers[LocalPeer].Ready = true;
            if (Phase == SessionPhase.Loading) ReturnToLobby(); // nobody knows who was ready: start again from the lobby
            else ShareRoster();
            if (Paused) SayPause(false, LocalPeer);
        }

        void TakeHost(int peer, SessionRoster roster)
        {
            _handover = false;
            Roster = roster;
            Roster.Host = peer;
            Match?.SetHost(peer, _now);
            Notice(NoticeKind.NewHost, peer, NameOf(peer));
            Changed?.Invoke();
        }
    }
}
