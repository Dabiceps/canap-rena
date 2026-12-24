using System.Collections.Generic;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Session
{
    /// <summary>One player of the lobby. The place in the list is the player id of the match.</summary>
    public sealed class Seat
    {
        /// <summary>The computer that plays it, and which of its own players it is (two on a couch: 0 and 1).</summary>
        public int Peer, Local;
        public int Color;
        public string Name = "";
    }

    public sealed class Computer
    {
        public PeerId Id;
        public string Name = "";
        public bool Ready;
        /// <summary>While loading: its match is built, it waits for the others.</summary>
        public bool Loaded { get; internal set; }
    }

    /// <summary>What the host decides for the next match.</summary>
    public sealed class LobbyOptions
    {
        public string MapId = "RUE";
        public int Bots;
        public bool Events;
        public int TargetScore;
    }

    /// <summary>The lobby as everybody sees it. Only the host changes it; it is sent whole each time.</summary>
    public sealed class SessionRoster
    {
        public const int MaxPlayers = 4;

        /// <summary>By computer number, null = free. A number never changes during a session.</summary>
        public readonly Computer[] Computers = new Computer[MaxPlayers];
        public readonly List<Seat> Seats = new List<Seat>();
        public LobbyOptions Options = new LobbyOptions();
        public int Host;

        public int Count(int peer) { int n = 0; foreach (var s in Seats) if (s.Peer == peer) n++; return n; }
        public int IndexOf(PeerId id) { for (int i = 0; i < Computers.Length; i++) if (Computers[i] != null && Computers[i].Id == id) return i; return -1; }
        public int ComputerCount { get { int n = 0; foreach (var c in Computers) if (c != null) n++; return n; } }

        /// <summary>Free places, bots left aside: they give way to humans.</summary>
        public int FreeSeats => MaxPlayers - Seats.Count;

        internal bool SetSeats(int peer, int count)
        {
            int now = Count(peer);
            if (count < 1 || count - now > FreeSeats) return false;
            for (int i = Seats.Count - 1; i >= 0 && now > count; i--) if (Seats[i].Peer == peer) { Seats.RemoveAt(i); now--; }
            for (; now < count; now++) Seats.Add(new Seat { Peer = peer, Local = now, Color = FreeColor(0), Name = Computers[peer].Name + (now == 0 ? "" : " " + (now + 1)) });
            return true;
        }

        /// <summary>The first colour nobody has, from this one on. Eight colours at most are tried.</summary>
        internal int FreeColor(int from)
        {
            for (int i = 0; i < 8; i++) if (!Seats.Exists(s => s.Color == (from + i) % 8)) return (from + i) % 8;
            return from;
        }

        internal void Remove(int peer)
        {
            Computers[peer] = null;
            Seats.RemoveAll(s => s.Peer == peer);
        }

        public bool EveryoneReady { get { for (int i = 0; i < Computers.Length; i++) if (Computers[i] != null && i != Host && !Computers[i].Ready) return false; return true; } }

        internal void Write(WireWriter w)
        {
            w.Byte(Host);
            for (int i = 0; i < Computers.Length; i++)
            {
                w.Bool(Computers[i] != null);
                if (Computers[i] != null) w.Long(Computers[i].Id.Value).Text(Computers[i].Name).Bool(Computers[i].Ready).Bool(Computers[i].Loaded);
            }
            w.Byte(Seats.Count);
            foreach (var s in Seats) w.Byte(s.Peer).Byte(s.Local).Byte(s.Color).Text(s.Name);
            w.Text(Options.MapId).Byte(Options.Bots).Bool(Options.Events).Byte(Options.TargetScore);
        }

        internal static SessionRoster Read(WireReader r)
        {
            var roster = new SessionRoster { Host = r.Byte() };
            for (int i = 0; i < roster.Computers.Length; i++)
                if (r.Bool()) roster.Computers[i] = new Computer { Id = new PeerId(r.Long()), Name = Clean(r.Text(256)), Ready = r.Bool(), Loaded = r.Bool() };
            int seats = r.Byte();
            if (seats > MaxPlayers || roster.Host >= MaxPlayers || roster.Computers[roster.Host] == null) throw new WireException("impossible lobby");
            for (int i = 0; i < seats; i++)
            {
                var seat = new Seat { Peer = r.Byte(), Local = r.Byte(), Color = r.Byte(), Name = Clean(r.Text(256)) };
                if (seat.Peer >= MaxPlayers || roster.Computers[seat.Peer] == null) throw new WireException("seat of nobody");
                roster.Seats.Add(seat);
            }
            roster.Options = new LobbyOptions { MapId = r.Text(64), Bots = r.Number(MaxPlayers), Events = r.Bool(), TargetScore = r.Byte() };
            return roster;
        }

        /// <summary>A name comes from outside: short, one line, no markup for the texts of the screen.</summary>
        public static string Clean(string name)
        {
            var kept = new System.Text.StringBuilder();
            foreach (char c in name ?? "") if (!char.IsControl(c) && c != '<' && c != '>' && kept.Length < 24) kept.Append(c);
            if (kept.Length > 0 && char.IsHighSurrogate(kept[kept.Length - 1])) kept.Length--;
            return kept.ToString().Trim();
        }
    }
}
