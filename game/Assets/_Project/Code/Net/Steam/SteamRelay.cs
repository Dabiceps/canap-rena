using System;
using System.Collections.Generic;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Steam
{
    /// <summary>
    /// ITransport over the relays of Steam. There is one per game, since Steam has one line per account: Dispose hangs up with everybody
    /// and leaves it ready for the next session. Update must go on after that, for the last words to leave.
    /// </summary>
    public sealed class SteamRelay : ITransport
    {
        const double MinLinger = 0.2, MaxLinger = 2;

        readonly ISteamWorld _steam;
        readonly Queue<TransportEvent> _in = new Queue<TransportEvent>();
        readonly HashSet<PeerId> _links = new HashSet<PeerId>();
        readonly HashSet<PeerId> _knocking = new HashSet<PeerId>();
        readonly Dictionary<PeerId, double> _closing = new Dictionary<PeerId, double>();
        readonly List<PeerId> _done = new List<PeerId>();
        double _now;

        /// <summary>Who may talk to us now. Nobody by default.</summary>
        public Func<PeerId, bool> Allowed = _ => false;

        public SteamRelay(ISteamWorld steam)
        {
            _steam = steam;
            steam.Knocked += p => _knocking.Add(p);
            steam.LinkFailed += p => { _closing.Remove(p); if (_links.Remove(p)) Lost(p); };
        }

        public PeerId Local => _steam.Me;
        public bool Quiet => _closing.Count == 0;

        void Lost(PeerId p) => _in.Enqueue(new TransportEvent { Kind = TransportEventKind.Left, From = p });

        public void Update(double now)
        {
            _now = now;
            _done.Clear();
            foreach (var p in _knocking) if (Allowed(p)) _done.Add(p); // the others may become welcome later: the list of players is on its way
            foreach (var p in _done) { _knocking.Remove(p); _links.Add(p); _steam.Accept(p); }

            while (_steam.TryReadPacket(out var from, out var data))
                if (Allowed(from)) // even while hanging up with them: they may already be back at the door
                { if (!_closing.ContainsKey(from)) _links.Add(from); _in.Enqueue(new TransportEvent { Kind = TransportEventKind.Message, From = from, Data = data }); }

            _done.Clear();
            foreach (var c in _closing) if (now - c.Value > MaxLinger || now - c.Value > MinLinger && !_steam.HasUnsent(c.Key)) _done.Add(c.Key);
            foreach (var p in _done) { _closing.Remove(p); _steam.Hang(p); }
        }

        public void Send(PeerId to, byte[] data, int length, Delivery delivery)
        {
            _closing.Remove(to);
            _links.Add(to);
            if (_steam.SendPacket(to, data, length, delivery == Delivery.Reliable)) return;
            _links.Remove(to);
            Lost(to);
        }

        public bool TryReceive(out TransportEvent e)
        {
            e = _in.Count > 0 ? _in.Dequeue() : default;
            return e.Kind != TransportEventKind.None;
        }

        // Steam would throw away what has not left yet: the line stays open a moment.
        public void Close(PeerId peer) { if (_links.Remove(peer)) _closing[peer] = _now; }

        public void Dispose()
        {
            foreach (var p in new List<PeerId>(_links)) Close(p);
            _knocking.Clear();
            _in.Clear();
        }
    }
}
