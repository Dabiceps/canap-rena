using System;
using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>Which screen to show. Off = never opened, Outside = no game joined.</summary>
    public enum OnlineState { Off, Outside, Entering, Lobby, Loading, Playing }

    /// <summary>Why it did not work or stopped. The texts are on the screen side.</summary>
    public enum OnlineError { None, SteamClosed, SteamSilent, Unsupported, OtherVersion, Full, MatchRunning, NoAnswer, WrongCode, NotOurs, ConnectionLost }

    public enum OnlineNews { Joined, PlayerLeft, NewHost, Paused, Resumed }

    /// <summary>One player of the online lobby. Its place in the list is its player id in the match.</summary>
    public sealed class OnlineSeat
    {
        public string Name = "";
        public int Color;
        public bool Ready, IsHost;
        /// <summary>Still loading the arena: "On attend Zoé".</summary>
        public bool Waited;
        /// <summary>0, 1... = plays on this computer, and which of its players; -1 = somewhere else.</summary>
        public int LocalIndex = -1;
        /// <summary>Null while it is on its way: read again later.</summary>
        public Texture2D Avatar;
    }

    public struct OnlineOptions { public string MapId; public int Bots; public bool Events; public int TargetScore; }

    public struct OnlineRoom { public ulong Id; public string Friend, MapId; public int FreeSeats; public bool SameVersion; }

    public struct OnlineFriend { public ulong Id; public string Name; }

    /// <summary>
    /// All that the screens ask of the online game, and all they read from it. The network extends it and sets Current when the game
    /// starts; null = this copy has no online game, hide the entry. A question never blocks: the answer is a change of State, or Failed.
    /// </summary>
    public abstract class OnlineDoor
    {
        public static OnlineDoor Current;

        // ---- to read ----
        public abstract OnlineState State { get; }
        /// <summary>The last failure, until the next question.</summary>
        public abstract OnlineError Error { get; }
        /// <summary>Never null, 0 to 4 players. A new list at each change.</summary>
        public abstract IReadOnlyList<OnlineSeat> Seats { get; }
        public abstract OnlineOptions Options { get; }
        public abstract bool IsHost { get; }
        public abstract bool FriendsOnly { get; }
        /// <summary>XXXX-XXXX, null while there is none.</summary>
        public abstract string Code { get; }
        /// <summary>Host, everybody ready, two players at least (bots count).</summary>
        public abstract bool CanLaunch { get; }
        public abstract bool Paused { get; }
        public abstract string PausedBy { get; }
        /// <summary>The pause was asked on this computer.</summary>
        public abstract bool PausedHere { get; }
        /// <summary>The one who paused, or the host.</summary>
        public abstract bool CanResume { get; }

        /// <summary>Anything above moved: draw again.</summary>
        public event Action Changed;
        public event Action<OnlineError> Failed;
        /// <summary>A line to show for a moment, with the name of the player.</summary>
        public event Action<OnlineNews, string> News;
        /// <summary>An invitation was accepted in Steam. Call Join(id, devices), after asking when a match is running.</summary>
        public event Action<ulong> Invited;

        protected void TellChanged() => Changed?.Invoke();
        protected void TellFailed(OnlineError e) => Failed?.Invoke(e);
        protected void TellNews(OnlineNews n, string name) => News?.Invoke(n, name);
        protected void TellInvited(ulong id) => Invited?.Invoke(id);

        // ---- to ask ---- (devices: those of the players of this computer, in order; LobbyRoster.KeyboardDevice or a gamepad's deviceId)
        /// <summary>When the player enters "En ligne", never before: this is what starts Steam. False = see Error; call it again to try again.</summary>
        public abstract bool Open();
        public abstract void Create(bool friendsOnly, params int[] devices);
        public abstract void JoinByCode(string code, params int[] devices);
        /// <summary>A room of a friend, or an invitation.</summary>
        public abstract void Join(ulong room, params int[] devices);
        /// <summary>Quits whatever is going on: joining, lobby or match. The others are told.</summary>
        public abstract void Leave();

        /// <summary>To read every 3 seconds while the list is on screen.</summary>
        public abstract List<OnlineRoom> FriendRooms();
        public abstract List<OnlineFriend> OnlineFriends();
        public abstract void Invite(ulong friend);
        /// <summary>The invitation window of Steam. False when it cannot be drawn: show the code or OnlineFriends.</summary>
        public abstract bool ShowInvite();

        /// <summary>The whole computer is ready or not. The host always is.</summary>
        public abstract void SetReady(bool ready);
        /// <summary>direction +1 or -1: the next colour nobody holds.</summary>
        public abstract void CycleColor(int localIndex, int direction);
        /// <summary>Somebody sat down or stood up on this computer.</summary>
        public abstract void SetDevices(params int[] devices);
        /// <summary>Host only.</summary>
        public abstract void SetOptions(OnlineOptions options);
        /// <summary>Host only, in the lobby: seen by the friends, or by invitation and code only.</summary>
        public abstract void SetFriendsOnly(bool friendsOnly);
        /// <summary>Host only. False when CanLaunch is false.</summary>
        public abstract bool Launch();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Current = null;
    }
}
