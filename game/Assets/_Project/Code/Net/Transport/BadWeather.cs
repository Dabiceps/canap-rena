using System;
using System.Collections.Generic;

namespace CanapRena.Net.Transport
{
    /// <summary>
    /// A transport made worse on purpose, on its outgoing side: delay, jitter (hence disorder), losses, doubles. A lost reliable packet only
    /// arrives later, in order, as with a real link that sends it again.
    /// </summary>
    public sealed class BadWeather : ITransport
    {
        struct Packet { public double At; public long Order; public PeerId To; public byte[] Data; public Delivery Delivery; }

        readonly ITransport _inner;
        readonly Random _random;
        readonly List<Packet> _flying = new List<Packet>();
        readonly Dictionary<PeerId, double> _lastReliable = new Dictionary<PeerId, double>();
        double _now;
        long _order;

        /// <summary>One way, in seconds.</summary>
        public double Delay, Jitter;
        /// <summary>0 to 1.</summary>
        public double Loss, Double;
        /// <summary>Nothing leaves any more, without anybody being told: a pulled cable.</summary>
        public bool Cut;

        public long SentBytes { get; private set; }
        public int SentPackets { get; private set; }

        public BadWeather(ITransport inner, int seed) { _inner = inner; _random = new Random(seed); }

        public PeerId Local => _inner.Local;

        public void Send(PeerId to, byte[] data, int length, Delivery delivery)
        {
            SentBytes += length;
            SentPackets++;
            if (Cut) return;
            double at = _now + Delay + _random.NextDouble() * Jitter;
            bool lost = _random.NextDouble() < Loss;
            if (delivery == Delivery.Fast) { if (lost) return; }
            else
            {
                if (lost) at += 2 * Delay + 0.05;
                if (_lastReliable.TryGetValue(to, out double last)) at = Math.Max(at, last);
                _lastReliable[to] = at;
            }
            var copy = new byte[length];
            Buffer.BlockCopy(data, 0, copy, 0, length);
            Fly(new Packet { At = at, To = to, Data = copy, Delivery = delivery });
            if (delivery == Delivery.Fast && _random.NextDouble() < Double) Fly(new Packet { At = at + _random.NextDouble() * Jitter, To = to, Data = copy, Delivery = delivery });
        }

        void Fly(Packet p) { p.Order = _order++; _flying.Add(p); }

        public void Update(double now)
        {
            _now = now;
            _flying.Sort((a, b) => a.At != b.At ? a.At.CompareTo(b.At) : a.Order.CompareTo(b.Order));
            int ready = 0;
            for (; ready < _flying.Count && _flying[ready].At <= now; ready++)
                if (!Cut) _inner.Send(_flying[ready].To, _flying[ready].Data, _flying[ready].Data.Length, _flying[ready].Delivery);
            _flying.RemoveRange(0, ready);
            _inner.Update(now);
        }

        public bool TryReceive(out TransportEvent e)
        {
            if (!Cut) return _inner.TryReceive(out e);
            e = default;
            return false;
        }

        public void Close(PeerId peer)
        {
            foreach (var p in _flying) if (p.To == peer && !Cut) _inner.Send(p.To, p.Data, p.Data.Length, p.Delivery);
            _flying.RemoveAll(p => p.To == peer);
            _inner.Close(peer);
        }

        public void Dispose() => _inner.Dispose();
    }
}
