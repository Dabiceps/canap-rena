using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace CanapRena.Net.Transport
{
    /// <summary>
    /// Between processes of one computer, for development without Steam: each process listens on a port of 127.0.0.1, and the port is its
    /// identity. Nothing is ever reachable from the outside. Every packet is reliable: use <see cref="BadWeather"/> to lose some.
    /// </summary>
    public sealed class LocalLoop : ITransport
    {
        const int MaxPacket = 1 << 22;

        sealed class Link
        {
            public PeerId Peer;          // none until the other side said its port
            public Socket Socket;
            public byte[] In = new byte[1 << 16];
            public int InCount;
            public readonly Queue<ArraySegment<byte>> Out = new Queue<ArraySegment<byte>>();
            public bool Connecting, Closing, Said; // Said: our last word left, the rest of theirs is read and thrown away
        }

        readonly Socket _listener;
        readonly List<Link> _links = new List<Link>();
        readonly Queue<TransportEvent> _events = new Queue<TransportEvent>();

        public PeerId Local { get; }

        /// <param name="port">0 = any free port.</param>
        public LocalLoop(int port = 0)
        {
            _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { Blocking = false };
            _listener.ExclusiveAddressUse = true;
            _listener.Bind(new IPEndPoint(IPAddress.Loopback, port));
            _listener.Listen(8);
            Local = new PeerId((ulong)((IPEndPoint)_listener.LocalEndPoint).Port);
        }

        public void Send(PeerId to, byte[] data, int length, Delivery delivery)
        {
            var link = _links.Find(l => l.Peer == to && !l.Closing) ?? Open(to);
            Queue(link, data, length);
            Flush(link);
        }

        Link Open(PeerId to)
        {
            var link = new Link { Peer = to, Connecting = true, Socket = NewSocket() };
            _links.Add(link);
            try { link.Socket.Connect(new IPEndPoint(IPAddress.Loopback, (int)to.Value)); }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock || e.SocketErrorCode == SocketError.InProgress) { }
            catch (SocketException) { Drop(link); }
            Queue(link, BitConverter.GetBytes(Local.Value), 8); // the first packet of a link says who calls
            return link;
        }

        static Socket NewSocket() => new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { Blocking = false, NoDelay = true };

        static void Queue(Link link, byte[] data, int length)
        {
            var framed = new byte[length + 4];
            Buffer.BlockCopy(BitConverter.GetBytes(length), 0, framed, 0, 4);
            Buffer.BlockCopy(data, 0, framed, 4, length);
            link.Out.Enqueue(new ArraySegment<byte>(framed));
        }

        public void Update(double now)
        {
            try
            {
                while (_listener.Poll(0, SelectMode.SelectRead))
                {
                    var socket = _listener.Accept();
                    socket.Blocking = false;
                    socket.NoDelay = true;
                    _links.Add(new Link { Socket = socket });
                }
            }
            catch (SocketException) { }
            for (int i = _links.Count - 1; i >= 0; i--)
            {
                var link = _links[i];
                if (link.Connecting)
                {
                    if (link.Socket.Poll(0, SelectMode.SelectError)) { Drop(link); continue; }
                    if (!link.Socket.Poll(0, SelectMode.SelectWrite)) continue;
                    link.Connecting = false;
                }
                if (Flush(link)) Read(link);
            }
        }

        bool Flush(Link link)
        {
            if (link.Connecting) return true;
            try
            {
                while (link.Out.Count > 0)
                {
                    var part = link.Out.Peek();
                    int sent = link.Socket.Send(part.Array, part.Offset, part.Count, SocketFlags.None, out var error);
                    if (error == SocketError.WouldBlock) return true;
                    if (error != SocketError.Success) { Drop(link); return false; }
                    link.Out.Dequeue();
                    if (sent == part.Count) continue;
                    // the rest leaves first next time
                    var rest = new List<ArraySegment<byte>> { new ArraySegment<byte>(part.Array, part.Offset + sent, part.Count - sent) };
                    rest.AddRange(link.Out);
                    link.Out.Clear();
                    foreach (var r in rest) link.Out.Enqueue(r);
                }
            }
            catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { Drop(link); return false; }
            // Closing at once with something unread would make the system throw away what the other side has not read yet.
            if (link.Closing && !link.Said)
            {
                link.Said = true;
                try { link.Socket.Shutdown(SocketShutdown.Send); }
                catch (SocketException) { Drop(link); return false; }
            }
            return true;
        }

        void Read(Link link)
        {
            try
            {
                while (true)
                {
                    if (link.InCount == link.In.Length) Array.Resize(ref link.In, link.In.Length * 2);
                    int n = link.Socket.Receive(link.In, link.InCount, link.In.Length - link.InCount, SocketFlags.None, out var error);
                    if (error == SocketError.WouldBlock) return;
                    if (error != SocketError.Success || n == 0) { Drop(link); return; }
                    if (link.Closing) continue;
                    link.InCount += n;
                    if (!Cut(link)) { Drop(link); return; }
                }
            }
            catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { Drop(link); }
        }

        // Whole packets out of what was received. False = nonsense, the link is dropped.
        bool Cut(Link link)
        {
            int at = 0;
            while (link.InCount - at >= 4)
            {
                int length = BitConverter.ToInt32(link.In, at);
                if (length < 0 || length > MaxPacket) return false;
                if (link.InCount - at - 4 < length) break;
                var data = new byte[length];
                Buffer.BlockCopy(link.In, at + 4, data, 0, length);
                at += 4 + length;
                if (link.Peer.IsNone)
                {
                    if (length != 8) return false;
                    link.Peer = new PeerId(BitConverter.ToUInt64(data, 0));
                }
                else if (!link.Closing) _events.Enqueue(new TransportEvent { Kind = TransportEventKind.Message, From = link.Peer, Data = data });
            }
            Buffer.BlockCopy(link.In, at, link.In, 0, link.InCount - at);
            link.InCount -= at;
            return true;
        }

        void Drop(Link link)
        {
            if (!_links.Remove(link)) return;
            link.Socket.Close();
            if (!link.Closing && !link.Peer.IsNone) _events.Enqueue(new TransportEvent { Kind = TransportEventKind.Left, From = link.Peer });
        }

        public bool TryReceive(out TransportEvent e)
        {
            e = _events.Count > 0 ? _events.Dequeue() : default;
            return e.Kind != TransportEventKind.None;
        }

        public void Close(PeerId peer)
        {
            foreach (var link in _links.FindAll(l => l.Peer == peer)) { link.Closing = true; Flush(link); }
        }

        public void Dispose()
        {
            foreach (var link in new List<Link>(_links)) if (link.Connecting) Drop(link); else { link.Closing = true; Flush(link); }
            for (int i = 0; i < 100 && _links.Count > 0; i++) // the others hang up in turn, half a second at most
            {
                foreach (var link in new List<Link>(_links)) if (Flush(link)) Read(link);
                if (_links.Count > 0) System.Threading.Thread.Sleep(5);
            }
            foreach (var link in new List<Link>(_links)) Drop(link);
            _listener.Close();
        }
    }
}
