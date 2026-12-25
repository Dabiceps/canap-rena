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
        /// <summary>Index in PlayerPalette.</summary>
        public int Color;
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
    /// implementation is <see cref="DoorService"/>, over <see cref="OnlineDoor"/>; <see cref="FakeOnlineService"/> is for the tests only.
    /// The screens poll the state each frame: no event to subscribe to.
    /// </summary>
    public interface IOnlineService
    {
        /// <summary>False when Steam is not running: the screens say "Ouvre Steam pour jouer en ligne." and start nothing. Reading it starts Steam: only from the online pages.</summary>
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
        /// <summary>The name of the map that will be played ("" outside a lobby).</summary>
        string Map { get; }
        /// <summary>The match is paused for everybody; by whom; whether it was asked here; whether this computer may resume.</summary>
        bool Paused { get; }
        string PausedBy { get; }
        bool PausedHere { get; }
        bool CanResume { get; }
        /// <summary>Seats 0-3; a seat is present when somebody sits on it.</summary>
        OnlineSeatView Seat(int slot);
        /// <summary>The open games of the friends (empty when there is none or Steam is closed).</summary>
        IReadOnlyList<OnlineGameInfo> FriendGames();
        void Create(bool friendsOnly);
        void JoinByCode(string code);
        void Join(ulong game);
        void SetFriendsOnly(bool friendsOnly);
        void SetReady(bool ready);
        /// <summary>The device in the hands of the player of this computer (LobbyRoster.KeyboardDevice or a gamepad id): the match will listen to it.</summary>
        void UseDevice(int device);
        /// <summary>+1 or -1: the next colour nobody holds.</summary>
        void CycleColor(int direction);
        /// <summary>Host only.</summary>
        void CycleMap(int direction);
        /// <summary>True when the player has just accepted an invitation in Steam: the way in has begun, show the lobby.</summary>
        bool AcceptInvite();
        /// <summary>Opens the Steam friend list to invite somebody; when Steam cannot draw it, the code is copied and Notice says so.</summary>
        void Invite();
        /// <summary>The host launches (only when everybody is ready).</summary>
        void Start();
        void Leave();
        /// <summary>Called every frame by the screens that are open.</summary>
        void Tick(float deltaTime);
    }

    /// <summary>Where the screens find the service: the real one, unless a test puts another here.</summary>
    public static class OnlineServices
    {
        static IOnlineService _current;
        public static IOnlineService Current { get => _current ?? (_current = new DoorService()); set => _current = value; }
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => _current = null;
    }
}
