using System.Collections.Generic;

namespace CanapRena.Match.Lobby
{
    public enum OnlinePhase { Idle, Connecting, Lobby, Loading, Playing, Lost }

    /// <summary>Why an online action did not work (one text each, see UiStrings.Online*).</summary>
    public enum OnlineProblem { None, SteamClosed, DifferentVersion, Full, AlreadyStarted, NoAnswer, WrongCode, Lost }

    public struct OnlineSeatView
    {
        public bool Present;
        public string Name;
        public bool Ready, Host, Local;
    }

    public struct OnlineGameInfo
    {
        public ulong Id;
        public string Friend;
        public int FreeSeats;
        public string Map;
        public bool SameVersion;
    }

    /// <summary>
    /// Everything the online screens ask of the network, and nothing else (they never touch a transport, a Steam call or the match). The real
    /// implementation wraps <c>SteamOnline</c>/<c>NetSession</c> (multi, <c>docs/tech/MULTI_ECRANS.md</c>); until it is wired,
    /// <see cref="OnlineServices.Current"/> is a <see cref="FakeOnlineService"/>. The screens poll the state each frame: no event to subscribe to.
    /// </summary>
    public interface IOnlineService
    {
        /// <summary>False when Steam is not running: the screens say "Ouvre Steam pour jouer en ligne." and start nothing.</summary>
        bool SteamOpen { get; }
        OnlinePhase Phase { get; }
        /// <summary>The reason of the last failure; reset by the next Create / Join / Leave.</summary>
        OnlineProblem Problem { get; }
        /// <summary>The short code read aloud to a friend (null before there is a lobby).</summary>
        string Code { get; }
        bool FriendsOnly { get; }
        bool IsHost { get; }
        bool AllReady { get; }
        /// <summary>The last event worth one line ("Zoé a quitté la partie.", "Zoé a quitté. Max est maintenant l'hôte."); empty when none.</summary>
        string Notice { get; }
        /// <summary>While loading: the names of the players who are not there yet; empty otherwise.</summary>
        string WaitingFor { get; }
        /// <summary>Seats 0-3; a seat is present when somebody sits on it.</summary>
        OnlineSeatView Seat(int slot);
        /// <summary>The open games of the friends (empty when there is none or Steam is closed).</summary>
        IReadOnlyList<OnlineGameInfo> FriendGames();
        void Create(bool friendsOnly);
        void JoinByCode(string code);
        void Join(ulong game);
        void SetFriendsOnly(bool friendsOnly);
        void SetReady(bool ready);
        /// <summary>Opens the Steam friend list to invite somebody.</summary>
        void Invite();
        /// <summary>The host launches (only when everybody is ready).</summary>
        void Start();
        void Leave();
        /// <summary>Called every frame by the screens that are open.</summary>
        void Tick(float deltaTime);
    }

    /// <summary>Where the screens find the service. The network code puts the real one here at start-up.</summary>
    public static class OnlineServices
    {
        static IOnlineService _current;
        public static IOnlineService Current { get => _current ?? (_current = new FakeOnlineService()); set => _current = value; }
        public static void Reset() => _current = null;
    }
}
