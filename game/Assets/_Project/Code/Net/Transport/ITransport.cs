using System;

namespace CanapRena.Net.Transport
{
    /// <summary>One computer of the session: a Steam id, a local port or a number in a test. Never an IP address.</summary>
    public readonly struct PeerId : IEquatable<PeerId>
    {
        public readonly ulong Value;
        public PeerId(ulong value) => Value = value;
        public bool IsNone => Value == 0;
        public bool Equals(PeerId other) => Value == other.Value;
        public override bool Equals(object o) => o is PeerId p && Equals(p);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => Value.ToString();
        public static bool operator ==(PeerId a, PeerId b) => a.Value == b.Value;
        public static bool operator !=(PeerId a, PeerId b) => a.Value != b.Value;
    }

    public enum Delivery
    {
        /// <summary>May be lost, doubled or late: the inputs, sent again until they are known.</summary>
        Fast,
        /// <summary>Arrives once and in order: lobby, pause, whole states.</summary>
        Reliable,
    }

    public enum TransportEventKind { None, Message, Left }

    public struct TransportEvent
    {
        public TransportEventKind Kind;
        public PeerId From;
        public byte[] Data;
    }

    /// <summary>
    /// Carries packets between computers, and nothing else: it knows neither the lobby nor the game. Realisations: memory (tests),
    /// local loop between two processes, Steam relay. Everything runs on the calling thread.
    /// </summary>
    public interface ITransport : IDisposable
    {
        PeerId Local { get; }
        /// <param name="now">Seconds, any origin, never going back.</param>
        void Update(double now);
        /// <summary>Opens the link when there is none yet. A peer that cannot be reached ends in a Left event.</summary>
        void Send(PeerId to, byte[] data, int length, Delivery delivery);
        bool TryReceive(out TransportEvent e);
        /// <summary>Hangs up; what was sent before still leaves. No Left event on this side.</summary>
        void Close(PeerId peer);
    }
}
