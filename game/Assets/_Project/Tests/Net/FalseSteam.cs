using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Net.Session;
using CanapRena.Net.Steam;
using CanapRena.Net.Transport;
using UnityEngine;

namespace CanapRena.Tests.Net
{
    /// <summary>A Steam in memory for several accounts: lobbies, friends, packets, with its slowness (answers at the next Pump) and its refusals.</summary>
    public sealed class FalseSteam
    {
        sealed class Room { public ulong Id; public bool FriendsOnly, Joinable = true; public int Places; public readonly List<Account> In = new List<Account>(); public readonly Dictionary<string, string> Data = new Dictionary<string, string>(); }

        readonly Dictionary<ulong, Account> _accounts = new Dictionary<ulong, Account>();
        readonly Dictionary<ulong, Room> _rooms = new Dictionary<ulong, Room>();
        ulong _nextRoom = 9000;
        public int RoomCount => _rooms.Count;

        public Account LogIn(uint number, string name) { var a = new Account(this, new PeerId(0x0110000100000000UL + number), name); _accounts.Add(a.Me.Value, a); return a; }
        public static void Friends(Account a, Account b) { a.Known.Add(b); b.Known.Add(a); }

        public sealed class Account : ISteamWorld
        {
            readonly FalseSteam _steam;
            readonly Queue<Action> _answers = new Queue<Action>();
            readonly Queue<KeyValuePair<PeerId, byte[]>> _in = new Queue<KeyValuePair<PeerId, byte[]>>();
            readonly Dictionary<PeerId, Queue<byte[]>> _waiting = new Dictionary<PeerId, Queue<byte[]>>(); // not accepted yet
            readonly HashSet<PeerId> _open = new HashSet<PeerId>();
            public readonly List<Account> Known = new List<Account>();
            public readonly HashSet<ulong> Invitations = new HashSet<ulong>();
            public bool Offline, LobbiesDown;

            public Account(FalseSteam steam, PeerId me, string name) { _steam = steam; Me = me; MyName = name; }
            public PeerId Me { get; }
            public string MyName { get; }
            public event Action<ulong> LobbyAsked;
            public event Action<PeerId> Knocked;
            public event Action<PeerId> LinkFailed;

            public void Pump() { for (int n = _answers.Count; n > 0; n--) _answers.Dequeue()(); }

            Room Find(ulong id) => _steam._rooms.TryGetValue(id, out var r) ? r : null;

            public void CreateLobby(bool friendsOnly, int places, Action<ulong> done) => _answers.Enqueue(() =>
            {
                if (LobbiesDown) { done(0); return; }
                var r = new Room { Id = ++_steam._nextRoom, FriendsOnly = friendsOnly, Places = places };
                r.In.Add(this);
                _steam._rooms.Add(r.Id, r);
                done(r.Id);
            });

            public void EnterLobby(ulong lobby, Action<CloseReason> done) => _answers.Enqueue(() =>
            {
                var r = Find(lobby);
                bool allowed = r != null && r.Joinable && (Invitations.Contains(lobby) || r.FriendsOnly && r.In.Any(Known.Contains));
                if (!allowed) { done(CloseReason.NoAnswer); return; }
                if (r.In.Count >= r.Places) { done(CloseReason.Full); return; }
                r.In.Add(this);
                done(CloseReason.None);
            });

            public void LeaveLobby(ulong lobby) { var r = Find(lobby); if (r != null && r.In.Remove(this) && r.In.Count == 0) _steam._rooms.Remove(lobby); }
            public bool Owns(ulong lobby) => Find(lobby)?.In.FirstOrDefault() == this;
            public string Read(ulong lobby, string key) => Find(lobby) != null && Find(lobby).Data.TryGetValue(key, out var v) ? v : "";
            public void Write(ulong lobby, string key, string value) { if (!Owns(lobby)) throw new InvalidOperationException("only the owner writes"); Find(lobby).Data[key] = value; }
            public void SetFriendsOnly(ulong lobby, bool friendsOnly) => Find(lobby).FriendsOnly = friendsOnly;
            public void SetJoinable(ulong lobby, bool joinable) => Find(lobby).Joinable = joinable;
            public void Invite(ulong lobby, PeerId friend) { var a = _steam._accounts[friend.Value]; a.Invitations.Add(lobby); a._answers.Enqueue(() => a.LobbyAsked?.Invoke(lobby)); }
            public bool ShowInvite(ulong lobby) => false;
            public List<SteamFriend> OnlineFriends() => Known.Where(a => !a.Offline).Select(a => new SteamFriend { Id = a.Me, Name = a.MyName }).ToList();
            public List<FriendLobby> FriendLobbies() => Known.SelectMany(a => _steam._rooms.Values.Where(r => r.In.Contains(a)).Select(r => new FriendLobby { Lobby = r.Id, Friend = a.Me, Name = a.MyName })).ToList();
            public Texture2D Avatar(PeerId id) => null;

            /// <summary>A lobby of somebody else's game under the same number.</summary>
            public ulong StrangeLobby() { var r = new Room { Id = ++_steam._nextRoom, FriendsOnly = true, Places = 4 }; r.In.Add(this); r.Data["map"] = "space"; _steam._rooms.Add(r.Id, r); return r.Id; }

            public bool SendPacket(PeerId to, byte[] data, int length, bool reliable)
            {
                if (Offline) return true; // the cable: nothing says so
                if (!_steam._accounts.TryGetValue(to.Value, out var other)) { _answers.Enqueue(() => LinkFailed?.Invoke(to)); return true; }
                Accept(to);
                if (other.Offline) return true;
                var copy = new byte[length];
                Array.Copy(data, copy, length);
                if (other._open.Contains(Me)) { other._in.Enqueue(new KeyValuePair<PeerId, byte[]>(Me, copy)); return true; }
                if (!other._waiting.TryGetValue(Me, out var queue))
                {
                    other._waiting[Me] = queue = new Queue<byte[]>();
                    var me = Me;
                    other._answers.Enqueue(() => other.Knocked?.Invoke(me)); // said once
                }
                if (reliable) queue.Enqueue(copy);
                return true;
            }

            public bool TryReadPacket(out PeerId from, out byte[] data)
            {
                bool any = _in.Count > 0;
                var p = any ? _in.Dequeue() : default;
                from = p.Key; data = p.Value;
                return any;
            }

            public void Accept(PeerId peer)
            {
                _open.Add(peer);
                if (!_waiting.TryGetValue(peer, out var queue)) return;
                _waiting.Remove(peer);
                foreach (var d in queue) _in.Enqueue(new KeyValuePair<PeerId, byte[]>(peer, d));
            }

            public void Hang(PeerId peer)
            {
                _open.Remove(peer);
                if (_steam._accounts.TryGetValue(peer.Value, out var other) && other._open.Remove(Me)) { var me = Me; other._answers.Enqueue(() => other.LinkFailed?.Invoke(me)); }
            }

            public bool HasUnsent(PeerId peer) => false;
            public void Dispose() { foreach (var r in _steam._rooms.Values.ToList()) LeaveLobby(r.Id); }
        }
    }
}
