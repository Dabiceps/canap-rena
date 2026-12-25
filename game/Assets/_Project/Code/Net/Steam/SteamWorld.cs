using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;
using Steamworks;
using UnityEngine;

namespace CanapRena.Net.Steam
{
    public enum SteamTrouble { None, NotRunning, Refused, Broken }

    /// <summary>The true Steam. The only class that touches Steamworks.NET; nothing starts before Open is called.</summary>
    public sealed class SteamWorld : ISteamWorld
    {
        /// <summary>Valve's test application, until Respell has its own number.</summary>
        public const uint AppId = 480;
        const int Channel = 7;

        static bool s_open;

        readonly List<IDisposable> _ears = new List<IDisposable>();
        readonly HashSet<IDisposable> _calls = new HashSet<IDisposable>();
        readonly IntPtr[] _pointers = new IntPtr[32];
        readonly Queue<KeyValuePair<PeerId, byte[]>> _packets = new Queue<KeyValuePair<PeerId, byte[]>>();
        readonly Dictionary<PeerId, Texture2D> _avatars = new Dictionary<PeerId, Texture2D>();

        public PeerId Me { get; private set; }
        public string MyName => SteamFriends.GetPersonaName();
        public event Action<ulong> LobbyAsked;
        public event Action<PeerId> Knocked;
        public event Action<PeerId> LinkFailed;

        SteamWorld() { }

        /// <summary>Null when the online game is impossible; it never opens Steam by itself.</summary>
        public static SteamWorld Open(out SteamTrouble trouble, out string detail)
        {
            trouble = SteamTrouble.Broken;
            detail = "";
            if (s_open) { detail = "already open"; return null; }
            try
            {
                if (!Packsize.Test()) { detail = "Packsize"; return null; }
                if (!SteamAPI.IsSteamRunning()) { trouble = SteamTrouble.NotRunning; return null; }
                // In place of a steam_appid.txt next to the game.
                Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
                Environment.SetEnvironmentVariable("SteamGameId", AppId.ToString());
                var result = SteamAPI.InitEx(out detail);
                if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
                {
                    trouble = result == ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient ? SteamTrouble.NotRunning : SteamTrouble.Refused;
                    return null;
                }
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException) { detail = e.Message; return null; }
            s_open = true;
            var world = new SteamWorld();
            if (!RelaysOnly()) { world.Dispose(); detail = "relays"; return null; }
            world.Me = new PeerId(SteamUser.GetSteamID().m_SteamID);
            world.Listen();
            SteamNetworkingUtils.InitRelayNetworkAccess();
            trouble = SteamTrouble.None;
            return world;
        }

        // No direct line, ever: the players never see each other's address.
        static bool RelaysOnly()
        {
            var value = GCHandle.Alloc(Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_Disable, GCHandleType.Pinned);
            try
            {
                return SteamNetworkingUtils.SetConfigValue(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global,
                    IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, value.AddrOfPinnedObject());
            }
            finally { value.Free(); }
        }

        void Listen()
        {
            _ears.Add(Callback<GameLobbyJoinRequested_t>.Create(e => LobbyAsked?.Invoke(e.m_steamIDLobby.m_SteamID)));
            _ears.Add(Callback<SteamNetworkingMessagesSessionRequest_t>.Create(e => Knocked?.Invoke(new PeerId(e.m_identityRemote.GetSteamID64()))));
            _ears.Add(Callback<SteamNetworkingMessagesSessionFailed_t>.Create(e =>
            {
                var peer = new PeerId(e.m_info.m_identityRemote.GetSteamID64());
                Hang(peer); // or no new line could be opened to them
                LinkFailed?.Invoke(peer);
            }));
        }

        public void Pump() { if (s_open) SteamAPI.RunCallbacks(); }

        public void Dispose()
        {
            if (!s_open) return;
            foreach (var e in _ears) e.Dispose();
            foreach (var c in _calls) c.Dispose();
            foreach (var a in _avatars.Values) UnityEngine.Object.Destroy(a);
            _ears.Clear(); _calls.Clear(); _avatars.Clear();
            s_open = false;
            SteamAPI.Shutdown();
        }

        // ---- lobbies ----

        // The answer of a question asked to Steam; kept alive until it comes.
        void Ask<T>(SteamAPICall_t question, Action<T, bool> answer)
        {
            CallResult<T> call = null;
            call = CallResult<T>.Create((result, failed) => { _calls.Remove(call); answer(result, !failed); });
            _calls.Add(call);
            call.Set(question);
        }

        public void CreateLobby(bool friendsOnly, int places, Action<ulong> done) =>
            Ask<LobbyCreated_t>(SteamMatchmaking.CreateLobby(friendsOnly ? ELobbyType.k_ELobbyTypeFriendsOnly : ELobbyType.k_ELobbyTypePrivate, places),
                (r, ok) => done(ok && r.m_eResult == EResult.k_EResultOK ? r.m_ulSteamIDLobby : 0));

        public void EnterLobby(ulong lobby, Action<CloseReason> done) =>
            Ask<LobbyEnter_t>(SteamMatchmaking.JoinLobby(new CSteamID(lobby)), (r, ok) =>
            {
                var response = ok ? (EChatRoomEnterResponse)r.m_EChatRoomEnterResponse : EChatRoomEnterResponse.k_EChatRoomEnterResponseError;
                done(response == EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess ? CloseReason.None
                    : response == EChatRoomEnterResponse.k_EChatRoomEnterResponseFull ? CloseReason.Full : CloseReason.NoAnswer);
            });

        public void LeaveLobby(ulong lobby) => SteamMatchmaking.LeaveLobby(new CSteamID(lobby));
        public bool Owns(ulong lobby) => SteamMatchmaking.GetLobbyOwner(new CSteamID(lobby)).m_SteamID == Me.Value;
        public string Read(ulong lobby, string key) => SteamMatchmaking.GetLobbyData(new CSteamID(lobby), key) ?? "";
        public void Write(ulong lobby, string key, string value) => SteamMatchmaking.SetLobbyData(new CSteamID(lobby), key, value);
        public void SetFriendsOnly(ulong lobby, bool friendsOnly) => SteamMatchmaking.SetLobbyType(new CSteamID(lobby), friendsOnly ? ELobbyType.k_ELobbyTypeFriendsOnly : ELobbyType.k_ELobbyTypePrivate);
        public void SetJoinable(ulong lobby, bool joinable) => SteamMatchmaking.SetLobbyJoinable(new CSteamID(lobby), joinable);
        public void Invite(ulong lobby, PeerId friend) => SteamMatchmaking.InviteUserToLobby(new CSteamID(lobby), new CSteamID(friend.Value));

        public bool ShowInvite(ulong lobby)
        {
            if (!SteamUtils.IsOverlayEnabled()) return false;
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(lobby));
            return true;
        }

        // ---- friends ----

        static IEnumerable<CSteamID> Friends()
        {
            int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < n; i++) yield return SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
        }

        public List<SteamFriend> OnlineFriends()
        {
            var list = new List<SteamFriend>();
            foreach (var f in Friends())
                if (SteamFriends.GetFriendPersonaState(f) != EPersonaState.k_EPersonaStateOffline) list.Add(new SteamFriend { Id = new PeerId(f.m_SteamID), Name = SteamFriends.GetFriendPersonaName(f) });
            return list;
        }

        public List<FriendLobby> FriendLobbies()
        {
            var list = new List<FriendLobby>();
            foreach (var f in Friends())
            {
                if (!SteamFriends.GetFriendGamePlayed(f, out var game) || game.m_gameID.AppID().m_AppId != AppId || game.m_steamIDLobby.m_SteamID == 0) continue;
                SteamMatchmaking.RequestLobbyData(game.m_steamIDLobby);
                list.Add(new FriendLobby { Lobby = game.m_steamIDLobby.m_SteamID, Friend = new PeerId(f.m_SteamID), Name = SteamFriends.GetFriendPersonaName(f) });
            }
            return list;
        }

        public Texture2D Avatar(PeerId id)
        {
            if (_avatars.TryGetValue(id, out var known)) return known;
            var who = new CSteamID(id.Value);
            if (SteamFriends.RequestUserInformation(who, false)) return null;
            int image = SteamFriends.GetMediumFriendAvatar(who);
            if (image <= 0 || !SteamUtils.GetImageSize(image, out uint w, out uint h) || w == 0 || h == 0 || w > 512 || h > 512) return null;
            var top = new byte[w * h * 4];
            if (!SteamUtils.GetImageRGBA(image, top, top.Length)) return null;
            var up = new byte[top.Length]; // Steam begins at the top, Unity at the bottom
            int row = (int)w * 4;
            for (int y = 0; y < h; y++) Buffer.BlockCopy(top, y * row, up, ((int)h - 1 - y) * row, row);
            var texture = new Texture2D((int)w, (int)h, TextureFormat.RGBA32, false) { name = "SteamAvatar", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            texture.LoadRawTextureData(up);
            texture.Apply(false, true);
            return _avatars[id] = texture;
        }

        // ---- packets ----

        static SteamNetworkingIdentity Identity(PeerId p) { var i = new SteamNetworkingIdentity(); i.SetSteamID64(p.Value); return i; }

        public bool SendPacket(PeerId to, byte[] data, int length, bool reliable)
        {
            var who = Identity(to);
            var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            EResult result;
            try
            {
                result = SteamNetworkingMessages.SendMessageToUser(ref who, pin.AddrOfPinnedObject(), (uint)length,
                    reliable ? Constants.k_nSteamNetworkingSend_ReliableNoNagle : Constants.k_nSteamNetworkingSend_UnreliableNoNagle, Channel);
            }
            finally { pin.Free(); }
            if (result == EResult.k_EResultOK || !reliable && result != EResult.k_EResultNoConnection && result != EResult.k_EResultConnectFailed) return true; // a fast one may be lost
            Hang(to);
            return false;
        }

        public bool TryReadPacket(out PeerId from, out byte[] data)
        {
            if (_packets.Count == 0)
            {
                int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, _pointers, _pointers.Length);
                for (int i = 0; i < n; i++)
                {
                    try
                    {
                        var m = SteamNetworkingMessage_t.FromIntPtr(_pointers[i]);
                        if (m.m_cbSize <= 0) continue;
                        var copy = new byte[m.m_cbSize];
                        Marshal.Copy(m.m_pData, copy, 0, copy.Length);
                        _packets.Enqueue(new KeyValuePair<PeerId, byte[]>(new PeerId(m.m_identityPeer.GetSteamID64()), copy));
                    }
                    finally { SteamNetworkingMessage_t.Release(_pointers[i]); }
                }
            }
            bool any = _packets.Count > 0;
            var next = any ? _packets.Dequeue() : default;
            from = next.Key;
            data = next.Value;
            return any;
        }

        public void Accept(PeerId peer) { var who = Identity(peer); SteamNetworkingMessages.AcceptSessionWithUser(ref who); }
        public void Hang(PeerId peer) { var who = Identity(peer); SteamNetworkingMessages.CloseSessionWithUser(ref who); }

        public bool HasUnsent(PeerId peer)
        {
            var who = Identity(peer);
            var state = SteamNetworkingMessages.GetSessionConnectionInfo(ref who, out _, out var status);
            return state != ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_None && status.m_cbPendingReliable + status.m_cbSentUnackedReliable > 0;
        }
    }
}
