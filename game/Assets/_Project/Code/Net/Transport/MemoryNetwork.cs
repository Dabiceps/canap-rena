using System;
using System.Collections.Generic;

namespace CanapRena.Net.Transport
{
    /// <summary>Several transports in one process, for tests that run faster than the clock.</summary>
    public sealed class MemoryNetwork
    {
        readonly Dictionary<PeerId, Node> _nodes = new Dictionary<PeerId, Node>();

        public ITransport Join(ulong id)
        {
            var node = new Node(this, new PeerId(id));
            _nodes.Add(node.Local, node);
            return node;
        }

        sealed class Node : ITransport
        {
            readonly MemoryNetwork _network;
            readonly Queue<TransportEvent> _in = new Queue<TransportEvent>();
            readonly HashSet<PeerId> _links = new HashSet<PeerId>();

            public Node(MemoryNetwork network, PeerId id) { _network = network; Local = id; }
            public PeerId Local { get; }
            public void Update(double now) { }

            public void Send(PeerId to, byte[] data, int length, Delivery delivery)
            {
                if (!_network._nodes.TryGetValue(to, out var other)) { _in.Enqueue(new TransportEvent { Kind = TransportEventKind.Left, From = to }); return; }
                var copy = new byte[length];
                Buffer.BlockCopy(data, 0, copy, 0, length);
                _links.Add(to);
                other._links.Add(Local);
                other._in.Enqueue(new TransportEvent { Kind = TransportEventKind.Message, From = Local, Data = copy });
            }

            public bool TryReceive(out TransportEvent e)
            {
                e = _in.Count > 0 ? _in.Dequeue() : default;
                return e.Kind != TransportEventKind.None;
            }

            public void Close(PeerId peer)
            {
                if (!_links.Remove(peer) || !_network._nodes.TryGetValue(peer, out var other)) return;
                if (other._links.Remove(Local)) other._in.Enqueue(new TransportEvent { Kind = TransportEventKind.Left, From = Local });
            }

            public void Dispose()
            {
                foreach (var peer in new List<PeerId>(_links)) Close(peer);
                _network._nodes.Remove(Local);
            }
        }
    }
}
