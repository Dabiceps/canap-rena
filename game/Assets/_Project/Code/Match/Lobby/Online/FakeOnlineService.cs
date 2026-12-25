using System.Collections.Generic;

namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// A stand-in for the network, so the screens can be built, tried and photographed without Steam. It plays one friendly scenario: a lobby with
    /// "Zoé" who sits down after a moment and gets ready, a friend list of three games, and the codes below. Only the tests put it in
    /// <see cref="OnlineServices.Current"/>: a player never meets it.
    /// </summary>
    public sealed class FakeOnlineService : IOnlineService
    {
        /// <summary>This code opens Zoé's lobby; "FFFF-FFFF" says full, "VVVV-VVVV" another version, "NNNN-NNNN" no answer, "TTTT-TTTT" already started.</summary>
        public const string GoodCode = "K7QM-2XPA";
        const string Signs = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        readonly OnlineSeatView[] _seats = new OnlineSeatView[4];
        readonly List<OnlineGameInfo> _games = new List<OnlineGameInfo>
        {
            new OnlineGameInfo { Id = 1, Friend = "Zoé", FreeSeats = 2, Map = "La rue", SameVersion = true },
            new OnlineGameInfo { Id = 2, Friend = "Max", FreeSeats = 1, Map = "Le toit", SameVersion = true },
            new OnlineGameInfo { Id = 3, Friend = "Inès", FreeSeats = 3, Map = "La rue", SameVersion = false },
        };
        float _clock, _since;
        bool _friendsOnly = true, _guest;

        public bool SteamOpen { get; set; } = true;
        public OnlinePhase Phase { get; private set; }
        public OnlineProblem Problem { get; private set; }
        public string Code { get; private set; }
        public bool FriendsOnly => _friendsOnly;
        public bool IsHost => !_guest;
        public string Notice { get; private set; } = "";
        public string WaitingFor { get; private set; } = "";
        public string LocalName { get; set; } = "Toi";
        /// <summary>Seconds before Zoé sits down; negative = never (tests that want an empty lobby).</summary>
        public float FriendArrives { get; set; } = 1.2f;

        public bool AllReady
        {
            get
            {
                int n = 0;
                for (int i = 0; i < 4; i++) { if (!_seats[i].Present) continue; n++; if (!_seats[i].Ready) return false; }
                return n >= 2;
            }
        }

        public OnlineSeatView Seat(int slot) => slot >= 0 && slot < 4 ? Coloured(slot) : default;
        OnlineSeatView Coloured(int slot) { var s = _seats[slot]; s.Color = slot; return s; }

        public string Map => "La rue";
        public bool Paused { get; set; }
        public string PausedBy { get; set; } = "";
        public bool PausedHere { get; set; }
        public bool CanResume { get; set; }
        public void UseDevice(int device) { }
        public void CycleColor(int direction) { }
        public void CycleMap(int direction) { }
        public bool AcceptInvite() => false;

        public IReadOnlyList<OnlineGameInfo> FriendGames() => SteamOpen ? _games : new List<OnlineGameInfo>();

        public void Create(bool friendsOnly)
        {
            if (!Begin()) return;
            _guest = false;
            _friendsOnly = friendsOnly;
            Code = GoodCode;
            _seats[0] = new OnlineSeatView { Present = true, Name = LocalName, Host = true, Ready = true, Local = true };
            Phase = OnlinePhase.Connecting;
        }

        public void JoinByCode(string code)
        {
            if (!Begin()) return;
            string c = (code ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();
            if (c.Length != 8 || !AllSigns(c)) { Problem = OnlineProblem.WrongCode; return; }
            if (c.StartsWith("FFFF")) { Problem = OnlineProblem.Full; return; }
            if (c.StartsWith("VVVV")) { Problem = OnlineProblem.DifferentVersion; return; }
            if (c.StartsWith("NNNN")) { Problem = OnlineProblem.NoAnswer; return; }
            if (c.StartsWith("TTTT")) { Problem = OnlineProblem.AlreadyStarted; return; }
            Enter("Zoé");
        }

        public void Join(ulong game)
        {
            if (!Begin()) return;
            foreach (var g in _games)
            {
                if (g.Id != game) continue;
                if (!g.SameVersion) { Problem = OnlineProblem.DifferentVersion; return; }
                Enter(g.Friend);
                return;
            }
            Problem = OnlineProblem.NoAnswer;
        }

        public void SetFriendsOnly(bool friendsOnly) { if (IsHost) _friendsOnly = friendsOnly; }

        public void SetReady(bool ready)
        {
            for (int i = 0; i < 4; i++) if (_seats[i].Present && _seats[i].Local) _seats[i].Ready = ready;
        }

        public void Invite() { }

        public void Start()
        {
            if (Phase != OnlinePhase.Lobby || !IsHost || !AllReady) return;
            Phase = OnlinePhase.Loading;
            _since = _clock;
            WaitingFor = FirstOther();
        }

        public void Leave()
        {
            Phase = OnlinePhase.Idle;
            Problem = OnlineProblem.None;
            Code = null;
            Notice = "";
            WaitingFor = "";
            for (int i = 0; i < 4; i++) _seats[i] = default;
        }

        /// <summary>Test and demo: the other player's connection drops.</summary>
        public void Drop()
        {
            Phase = OnlinePhase.Lost;
            Problem = OnlineProblem.Lost;
        }

        /// <summary>Test and demo: the other player leaves; when it was the host, the next one takes over.</summary>
        public void OtherLeaves()
        {
            for (int i = 0; i < 4; i++)
            {
                if (!_seats[i].Present || _seats[i].Local) continue;
                string name = _seats[i].Name;
                bool wasHost = _seats[i].Host;
                _seats[i] = default;
                if (wasHost)
                {
                    for (int k = 0; k < 4; k++) if (_seats[k].Present && _seats[k].Local) { _seats[k].Host = _seats[k].Ready = true; _guest = false; }
                    Notice = name + " a quitté. " + LocalName + " est maintenant l’hôte.";
                }
                else Notice = name + " a quitté la partie.";
                if (Phase == OnlinePhase.Loading) { Phase = OnlinePhase.Lobby; WaitingFor = ""; }
                return;
            }
        }

        public void Tick(float dt)
        {
            _clock += dt;
            if (Phase == OnlinePhase.Connecting && _clock - _since > 0.6f)
            {
                Phase = OnlinePhase.Lobby;
                _since = _clock;
            }
            else if (Phase == OnlinePhase.Lobby && FriendArrives >= 0f && !_guest && _clock - _since > FriendArrives && !OtherPresent())
            {
                _seats[1] = new OnlineSeatView { Present = true, Name = "Zoé" };
                _since = _clock;
            }
            else if (Phase == OnlinePhase.Lobby && OtherPresent() && !_guest && _clock - _since > 1.0f)
            {
                for (int i = 0; i < 4; i++) if (_seats[i].Present && !_seats[i].Local) _seats[i].Ready = true;
            }
            else if (Phase == OnlinePhase.Loading && _clock - _since > 2f)
            {
                Phase = OnlinePhase.Playing;
                WaitingFor = "";
            }
        }

        bool Begin()
        {
            Leave();
            if (!SteamOpen) { Problem = OnlineProblem.SteamClosed; return false; }
            _since = _clock;
            return true;
        }

        void Enter(string host)
        {
            _guest = true;
            Code = GoodCode;
            _seats[0] = new OnlineSeatView { Present = true, Name = host, Host = true, Ready = true };
            _seats[1] = new OnlineSeatView { Present = true, Name = LocalName, Local = true };
            Phase = OnlinePhase.Connecting;
        }

        bool OtherPresent() { for (int i = 0; i < 4; i++) if (_seats[i].Present && !_seats[i].Local) return true; return false; }

        string FirstOther() { for (int i = 0; i < 4; i++) if (_seats[i].Present && !_seats[i].Local) return _seats[i].Name; return ""; }

        static bool AllSigns(string c) { foreach (char ch in c) if (Signs.IndexOf(ch) < 0) return false; return true; }
    }
}
