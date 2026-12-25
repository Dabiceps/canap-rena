using System;
using System.Collections.Generic;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;
using UnityEngine;

namespace CanapRena.Net.Steam
{
    public struct SteamFriend { public PeerId Id; public string Name; }

    public struct FriendLobby { public ulong Lobby; public PeerId Friend; public string Name; }

    /// <summary>
    /// All that the game asks of Steam, and nothing more. SteamWorld is the true one; the tests have a false one, so that everything
    /// above this line is tried without Steam and without an account.
    /// </summary>
    public interface ISteamWorld : IDisposable
    {
        PeerId Me { get; }
        string MyName { get; }
        /// <summary>Every frame: the answers of Steam arrive during this call.</summary>
        void Pump();

        // ---- lobbies: only to find each other, NetSession holds the truth ----
        /// <summary>0 when it failed.</summary>
        void CreateLobby(bool friendsOnly, int places, Action<ulong> done);
        void EnterLobby(ulong lobby, Action<CloseReason> done);
        void LeaveLobby(ulong lobby);
        bool Owns(ulong lobby);
        string Read(ulong lobby, string key);
        void Write(ulong lobby, string key, string value);
        void SetFriendsOnly(ulong lobby, bool friendsOnly);
        void SetJoinable(ulong lobby, bool joinable);
        void Invite(ulong lobby, PeerId friend);
        /// <summary>Opens the invitation window of Steam; false when Steam cannot draw over the game.</summary>
        bool ShowInvite(ulong lobby);
        /// <summary>The player accepted an invitation, or pressed "Join game" in the friends list.</summary>
        event Action<ulong> LobbyAsked;

        // ---- friends ----
        List<SteamFriend> OnlineFriends();
        /// <summary>Lobbies of friends under our application number, ours or not: Read tells, once its data has arrived.</summary>
        List<FriendLobby> FriendLobbies();
        /// <summary>Null while Steam fetches it: ask again later.</summary>
        Texture2D Avatar(PeerId id);

        // ---- packets, through the relays of Steam ----
        /// <summary>False when the link is broken; the next packet opens a new one.</summary>
        bool SendPacket(PeerId to, byte[] data, int length, bool reliable);
        bool TryReadPacket(out PeerId from, out byte[] data);
        void Accept(PeerId peer);
        void Hang(PeerId peer);
        /// <summary>Something reliable has not been received by the other side yet.</summary>
        bool HasUnsent(PeerId peer);
        event Action<PeerId> Knocked;
        event Action<PeerId> LinkFailed;
    }
}
