using System.Collections.Generic;
using System.Text;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>The true service of the online screens: it only translates <see cref="OnlineDoor"/> into what they poll. No door = as if Steam were closed.</summary>
    public sealed class DoorService : IOnlineService
    {
        const float NoticeTime = 6f;

        OnlineDoor _door;
        int _device = LobbyRoster.KeyboardDevice;
        ulong _invited;
        string _notice = "", _gone = "";
        float _noticeUntil;
        List<MatchSetup.Map> _maps;

        // The door is opened and closed by the network; this follows it.
        OnlineDoor Door
        {
            get
            {
                var now = OnlineDoor.Current;
                if (ReferenceEquals(now, _door)) return _door;
                if (_door != null) { _door.News -= Heard; _door.Invited -= Asked; }
                _door = now;
                if (_door != null) { _door.News += Heard; _door.Invited += Asked; }
                return _door;
            }
        }

        // ---- to read ----

        public bool SteamOpen => Door != null && Door.Open();

        public OnlinePhase Phase
        {
            get
            {
                if (Door == null) return OnlinePhase.Idle;
                switch (Door.State)
                {
                    case OnlineState.Entering: return OnlinePhase.Connecting;
                    case OnlineState.Lobby: return OnlinePhase.Lobby;
                    case OnlineState.Loading: return OnlinePhase.Loading;
                    case OnlineState.Playing: return OnlinePhase.Playing;
                    default: return Door.Error == OnlineError.ConnectionLost ? OnlinePhase.Lost : OnlinePhase.Idle;
                }
            }
        }

        public OnlineProblem Problem
        {
            get
            {
                switch (Door != null ? Door.Error : OnlineError.None)
                {
                    case OnlineError.None: return OnlineProblem.None;
                    case OnlineError.OtherVersion: return OnlineProblem.DifferentVersion;
                    case OnlineError.Full: return OnlineProblem.Full;
                    case OnlineError.MatchRunning: return OnlineProblem.AlreadyStarted;
                    case OnlineError.WrongCode: return OnlineProblem.WrongCode;
                    case OnlineError.NoAnswer: case OnlineError.NotOurs: return OnlineProblem.NoAnswer;
                    case OnlineError.ConnectionLost: return OnlineProblem.Lost;
                    default: return OnlineProblem.SteamClosed;
                }
            }
        }

        public string Code => Door?.Code;
        public bool FriendsOnly => Door != null && Door.FriendsOnly;
        public bool IsHost => Door != null && Door.IsHost;
        public bool AllReady => Door != null && Door.CanLaunch;
        public string Map => Phase == OnlinePhase.Lobby ? NameOf(Door.Options.MapId) : "";
        public bool Paused => Door != null && Door.Paused;
        public string PausedBy => Door != null ? Door.PausedBy : "";
        public bool PausedHere => Door != null && Door.PausedHere;
        public bool CanResume => Door != null && Door.CanResume;
        public string Notice => Door != null && Time.realtimeSinceStartup < _noticeUntil ? _notice : "";

        public string WaitingFor
        {
            get
            {
                if (Phase != OnlinePhase.Loading) return "";
                var names = new StringBuilder();
                foreach (var s in Door.Seats) if (s.Waited) names.Append(names.Length > 0 ? ", " : "").Append(s.Name);
                return names.ToString();
            }
        }

        public OnlineSeatView Seat(int slot)
        {
            if (Door == null || slot < 0 || slot >= Door.Seats.Count) return default;
            var s = Door.Seats[slot];
            return new OnlineSeatView { Present = true, Name = s.Name, Ready = s.Ready, Host = s.IsHost, Local = s.LocalIndex >= 0, Color = s.Color };
        }

        public IReadOnlyList<OnlineGameInfo> FriendGames()
        {
            var games = new List<OnlineGameInfo>();
            if (Door == null) return games;
            foreach (var r in Door.FriendRooms())
                games.Add(new OnlineGameInfo { Id = r.Id, Friend = r.Friend, FreeSeats = r.FreeSeats, Map = NameOf(r.MapId), SameVersion = r.SameVersion });
            return games;
        }

        // ---- to ask ----

        public void Create(bool friendsOnly) { Forget(); Door?.Create(friendsOnly, _device); }
        public void JoinByCode(string code) { Forget(); Door?.JoinByCode(code, _device); }
        public void Join(ulong game) { Forget(); Door?.Join(game, _device); }
        public void Leave() { Forget(); Door?.Leave(); }
        public void SetFriendsOnly(bool friendsOnly) => Door?.SetFriendsOnly(friendsOnly);
        public void SetReady(bool ready) => Door?.SetReady(ready);
        public void Start() => Door?.Launch();
        public void CycleColor(int direction) => Door?.CycleColor(0, direction);
        public void Tick(float deltaTime) { } // the network lives by itself

        public void UseDevice(int device)
        {
            if (device == _device) return;
            _device = device;
            if (Phase != OnlinePhase.Lobby) return;
            int here = 0;
            foreach (var s in Door.Seats) if (s.LocalIndex >= 0) here++;
            if (here <= 1) Door.SetDevices(device); // several players on this couch: they were chosen elsewhere
        }

        public void CycleMap(int direction)
        {
            if (Phase != OnlinePhase.Lobby || !Door.IsHost || Maps.Count == 0) return;
            var o = Door.Options;
            int at = Maps.FindIndex(m => m.Id == o.MapId);
            o.MapId = Maps[((at + (direction < 0 ? -1 : 1)) % Maps.Count + Maps.Count) % Maps.Count].Id;
            Door.SetOptions(o);
        }

        public void Invite()
        {
            if (Door == null || Door.ShowInvite() || Door.Code == null) return;
            GUIUtility.systemCopyBuffer = Door.Code;
            Say(UiStrings.OnlineCodeCopied);
        }

        public bool AcceptInvite()
        {
            if (Door == null || _invited == 0) return false;
            Join(_invited);
            return true;
        }

        // ---- what the network says ----

        // During an online match the invitation is let go: nobody is pulled out of a game that others are playing.
        void Asked(ulong room) { if (Phase != OnlinePhase.Loading && Phase != OnlinePhase.Playing) _invited = room; }

        void Heard(OnlineNews news, string name)
        {
            switch (news)
            {
                case OnlineNews.Joined: Say(string.Format(UiStrings.OnlineJoinedFormat, name)); break;
                case OnlineNews.PlayerLeft: Say(string.Format(UiStrings.OnlineLeftFormat, name)); _gone = name; break;
                case OnlineNews.NewHost:
                    Say(_gone != "" && Notice != "" ? string.Format(UiStrings.OnlineLeftNewHostFormat, _gone, name) : string.Format(UiStrings.OnlineNewHostFormat, name));
                    break;
            }
        }

        void Say(string text) { _notice = text; _gone = ""; _noticeUntil = Time.realtimeSinceStartup + NoticeTime; }
        void Forget() { _notice = _gone = ""; _invited = 0; }

        List<MatchSetup.Map> Maps => _maps ?? (_maps = MatchSetup.LoadMaps());

        string NameOf(string mapId)
        {
            int at = Maps.FindIndex(m => m.Id == mapId);
            return at >= 0 ? Maps[at].Name : mapId ?? "";
        }
    }
}
