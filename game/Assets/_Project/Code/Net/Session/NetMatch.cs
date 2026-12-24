using System;
using CanapRena.Gameplay;
using CanapRena.Net.Play;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Session
{
    /// <summary>
    /// One match over the network, seen from one computer. The host receives the inputs, decides the final one of each step (the first
    /// received, or a guess when it comes too late: nobody can hold the others back) and gives them to all. Everybody, host included, plays
    /// at once with guesses and corrects (<see cref="RollbackMatch"/>). Fingerprints are compared all along; a computer that differs gets the whole state.
    /// </summary>
    public sealed class NetMatch
    {
        /// <summary>Steps the host waits for an input before deciding without it.</summary>
        public const int Patience = 12;
        const int MaxDelay = 4;          // steps between a press and its effect, at worst
        const int PacketBudget = 1100;   // bytes: one packet of any network
        const double StateEvery = 2.0;   // seconds between two whole states to the same computer

        public delegate void Sender(int peer, WireWriter message, Delivery delivery);

        sealed class Link
        {
            public int[] Ack;            // by player: what it said it knows
            public double Heard;
            public uint TheirTime; public double TheirTimeAt; public bool HasTheirTime;
            public double Rtt = -1;
            public int Printed = -1;     // last fingerprint compared
            public double StateAt = double.NegativeInfinity;
            public int StateTick = -1;
        }

        readonly RollbackMatch _run;
        readonly int[] _owner;           // by player, the index of its computer
        readonly bool[] _left;
        readonly Link[] _links;          // by computer
        readonly Sender _send;
        readonly WireWriter _out = new WireWriter();
        readonly WireInput[] _pending, _last;
        readonly int[] _filled;          // by local player: next step without an input
        double _now, _error;
        bool _hasError;
        int _delay = 1;
        double _delaySince;

        public int LocalPeer { get; }
        public int HostPeer { get; private set; }
        public bool IsHost => LocalPeer == HostPeer;
        public bool Paused;
        public RollbackMatch Run => _run;
        public int InputDelay => _delay;
        /// <summary>Asked by the clock: a little faster or slower than real time, never enough to be felt.</summary>
        public float Speed { get; private set; } = 1f;
        // measures
        public int Stalls { get; private set; }
        public int FilledInputs { get; private set; }
        public int StatesSent { get; private set; }
        public int StatesTaken { get; private set; }

        public NetMatch(RollbackMatch run, int[] ownerOfPlayer, int peers, int localPeer, int hostPeer, Sender send, double now)
        {
            _run = run;
            _owner = ownerOfPlayer;
            _send = send;
            _now = now;
            LocalPeer = localPeer;
            HostPeer = hostPeer;
            _left = new bool[_owner.Length];
            _pending = new WireInput[_owner.Length];
            _last = new WireInput[_owner.Length];
            _filled = new int[_owner.Length];
            _links = new Link[peers];
            for (int i = 0; i < peers; i++) _links[i] = new Link { Ack = new int[_owner.Length], Heard = now };
        }

        bool IsLocal(int player) => _owner[player] == LocalPeer;
        double StepSeconds => _run.Match.StepSeconds;

        /// <summary>Round trip in seconds with a computer, -1 = not known yet.</summary>
        public double Rtt(int peer) => _links[peer].Rtt;
        public double Heard(int peer) => _links[peer].Heard;

        /// <summary>What a local player does now. Call before FixedStep; several calls add up.</summary>
        public void Press(int player, in MatchInput input) { if (IsLocal(player)) _pending[player] = WireInput.From(input).After(_pending[player]); }

        /// <summary>The computer of these players is gone.</summary>
        public void PeerLeft(int peer) { for (int p = 0; p < _owner.Length; p++) if (_owner[p] == peer) _left[p] = true; }

        /// <summary>Every StepSeconds / Speed.</summary>
        public void FixedStep(double now)
        {
            _now = now;
            _run.Correct();
            if (!Paused)
            {
                if (IsHost) Speed = 1f; else FollowTheHost();
                int steps = 1;
                if (!IsHost && _hasError && _error > 8) steps = 4;        // far behind: catches up
                else if (!IsHost && _hasError && _error < -8) steps = 0;  // far ahead: waits
                ChooseDelay();
                for (int i = 0; i < steps; i++)
                {
                    if (IsHost) Decide();
                    if (!_run.CanStep) { Stalls++; break; }
                    Fill();
                    _run.Step();
                    _error -= 1; // and the host moved by one meanwhile
                }
                _error += 1 / Speed;
            }
            for (int peer = 0; peer < _links.Length; peer++) if (peer != LocalPeer && (IsHost || peer == HostPeer) && Present(peer)) SendInputs(peer);
        }

        bool Present(int peer)
        {
            for (int p = 0; p < _owner.Length; p++) if (_owner[p] == peer && !_left[p]) return true;
            return false;
        }

        // ---- inputs ----

        // The local inputs up to the step they are due for: now + delay.
        void Fill()
        {
            for (int p = 0; p < _owner.Length; p++)
            {
                if (!IsLocal(p)) continue;
                if (_filled[p] < _run.Tick) _filled[p] = _run.Tick;
                if (_filled[p] < _run.KnownUntil(p)) _filled[p] = _run.KnownUntil(p);
                bool used = false;
                while (_filled[p] <= _run.Tick + _delay)
                {
                    _last[p] = used ? _last[p].Continued() : _pending[p];
                    used = true;
                    if (IsHost)
                    {
                        while (_run.KnownUntil(p) < _filled[p]) _run.AddTruth(p, _last[p].Continued());
                        _run.AddTruth(p, _last[p]);
                    }
                    else _run.AddGuess(p, _filled[p], _last[p]);
                    _filled[p]++;
                }
                // Nothing to fill (the delay just went down): the presses wait for the next step.
                if (used) _pending[p] = _pending[p].Continued();
            }
        }

        // Host: an input that does not come is guessed for good, and a player who left plays "left".
        void Decide()
        {
            for (int p = 0; p < _owner.Length; p++)
            {
                if (IsLocal(p)) continue;
                if (_left[p]) { while (_run.KnownUntil(p) <= _run.Tick) _run.AddTruth(p, new WireInput { Flags = WireInput.Bits.Left }); continue; }
                while (_run.Tick - _run.KnownUntil(p) >= Patience)
                {
                    int known = _run.KnownUntil(p);
                    _run.AddTruth(p, known == 0 ? default : _run.Truth(p, known - 1).Continued());
                    FilledInputs++;
                }
            }
        }

        void ChooseDelay()
        {
            double rtt = 0;
            if (IsHost) { for (int i = 0; i < _links.Length; i++) if (i != LocalPeer && Present(i)) rtt = Math.Max(rtt, _links[i].Rtt); }
            else rtt = _links[HostPeer].Rtt;
            int wanted = Math.Max(1, Math.Min(MaxDelay, (int)Math.Round(rtt * 0.25 / StepSeconds)));
            if (wanted == _delay) { _delaySince = _now; return; }
            if (_run.Tick < 50) { _delay = wanted; return; }
            if (_now - _delaySince < 1.0) return; // a lasting change only
            _delay += Math.Sign(wanted - _delay);
            _delaySince = _now;
        }

        // ---- clock ----

        // _error = steps this computer is late on the host (smoothed). Everybody aims at the same step at the same time.
        void FollowTheHost()
        {
            if (!_hasError) { Speed = 1f; return; }
            Speed = Math.Abs(_error) < 0.5 ? 1f : (float)(1 + Math.Max(-0.04, Math.Min(0.04, _error * 0.02)));
            // Between two packets the host goes on at normal speed, and so does this computer: the gap only moves by what Speed adds.
        }

        void Header(WireWriter w, MatchMessage kind, Link link)
        {
            double held = link.HasTheirTime ? (_now - link.TheirTimeAt) * 1000 : 0;
            w.Clear().Byte((int)kind).Number((uint)(long)(_now * 1000)).Number(link.HasTheirTime ? link.TheirTime + 1 : 0).Number((uint)Math.Max(0, Math.Min(60000, held)));
        }

        void ReadHeader(WireReader r, Link link)
        {
            uint time = r.UNumber(), echo = r.UNumber(), held = r.UNumber();
            link.Heard = _now;
            if (!link.HasTheirTime || (int)(time - link.TheirTime) >= 0) { link.TheirTime = time; link.TheirTimeAt = _now; link.HasTheirTime = true; }
            if (echo == 0) return;
            double rtt = ((uint)(long)(_now * 1000) - (echo - 1) - held) / 1000.0;
            if (rtt < 0 || rtt > 10) return;
            link.Rtt = link.Rtt < 0 ? rtt : link.Rtt + (rtt - link.Rtt) * 0.1;
        }

        // ---- packets ----

        void SendInputs(int peer)
        {
            var link = _links[peer];
            if (IsHost && LostTrack(link)) { SendState(peer); return; }
            Header(_out, IsHost ? MatchMessage.Decided : MatchMessage.Inputs, link);
            _out.Number(_run.Tick);
            if (!IsHost)
            {
                for (int p = 0; p < _owner.Length; p++) _out.Number(_run.KnownUntil(p));
                int print = _run.LastFingerprintTick;
                _run.TryFingerprint(Math.Max(0, print), out ulong hash);
                _out.Number(print + 1);
                if (print >= 0) _out.Long(hash);
            }
            int players = 0;
            for (int p = 0; p < _owner.Length; p++) if (IsHost || IsLocal(p)) players++;
            for (int p = 0; p < _owner.Length; p++)
            {
                if (!IsHost && !IsLocal(p)) continue;
                int from = IsHost ? link.Ack[p] : _run.KnownUntil(p);
                int to = IsHost ? _run.KnownUntil(p) : Math.Max(from, _filled[p]);
                WriteInputs(_out, p, from, to, !IsHost, PacketBudget / players);
            }
            _send(peer, _out, Delivery.Fast);
        }

        static bool TooFar(int known, int ack) => known - ack > RollbackMatch.History / 2;

        bool LostTrack(Link link)
        {
            for (int p = 0; p < _owner.Length; p++) if (TooFar(_run.KnownUntil(p), link.Ack[p])) return true;
            return false;
        }

        // player, first step, count, then groups of equal inputs.
        void WriteInputs(WireWriter w, int player, int from, int to, bool guesses, int budget)
        {
            int start = w.Length, n = 0;
            to = Math.Min(to, from + 120);
            w.Byte(player).Number(from);
            for (int t = from; t < to && w.Length - start < budget;)
            {
                var input = Known(player, t, guesses);
                int same = 1;
                while (t + same < to && same < 120 && Known(player, t + same, guesses).Equals(input)) same++;
                w.Number(same).Input(input);
                t += same;
                n += same;
            }
            w.Number(0);
        }

        WireInput Known(int player, int tick, bool guesses) => guesses ? _run.Guess(player, tick) : _run.Truth(player, tick);

        void ReadInputs(WireReader r, int from)
        {
            while (r.Left > 0)
            {
                int player = r.Byte(), tick = r.Number();
                if (player >= _owner.Length) throw new WireException("unknown player");
                bool mine = !IsHost || _owner[player] == from && !_left[player]; // to the host, a computer only speaks for its own players
                for (int same = r.Number(120); same > 0; same = r.Number(120))
                {
                    var input = r.Input();
                    if (IsHost) input.Flags &= ~WireInput.Bits.Left; // only the host says who left
                    for (int i = 0; i < same; i++, tick++)
                        if (mine && tick == _run.KnownUntil(player) && _run.HasRoom(player)) _run.AddTruth(player, input);
                }
            }
        }

        /// <summary>A match message from another computer. Nonsense throws WireException and changes nothing that matters.</summary>
        public void Receive(int from, MatchMessage kind, WireReader r, double now)
        {
            _now = now;
            var link = _links[from];
            if (kind == MatchMessage.State)
            {
                if (from != HostPeer) return;
                int tick = r.Number();
                _run.ReadCertain(tick, r.Bytes(1 << 22));
                StatesTaken++;
                return;
            }
            if (kind == MatchMessage.Claim) return;
            bool toHost = kind == MatchMessage.Inputs;
            if (toHost != IsHost || !toHost && from != HostPeer) return; // sent before a change of host
            ReadHeader(r, link);
            int theirTick = r.Number();
            if (toHost)
            {
                for (int p = 0; p < _owner.Length; p++) link.Ack[p] = Math.Max(link.Ack[p], Math.Min(r.Number(), _run.KnownUntil(p)));
                int print = r.Number() - 1;
                if (print >= 0) Compare(from, print, r.Long());
            }
            else if (link.Rtt >= 0 && !Paused)
            {
                double error = theirTick + link.Rtt * 0.5 / StepSeconds - _run.Tick;
                _error = _hasError && Math.Abs(error - _error) < 20 ? _error + (error - _error) * 0.1 : error;
                _hasError = true;
            }
            ReadInputs(r, from);
        }

        // ---- when two computers do not agree ----

        void Compare(int peer, int tick, ulong print)
        {
            var link = _links[peer];
            if (tick <= link.Printed || tick <= link.StateTick) return;
            if (!_run.TryFingerprint(tick, out ulong mine)) return;
            link.Printed = tick;
            if (mine != print) { Differences++; DifferenceAt = tick; SendState(peer); }
        }

        /// <summary>How many times another computer did not have the same match. 0 is the only good value.</summary>
        public int Differences { get; private set; }
        public int DifferenceAt { get; private set; } = -1;

        void SendState(int peer)
        {
            var link = _links[peer];
            if (_now - link.StateAt < StateEvery) return;
            link.StateAt = _now;
            var packet = _run.WriteCertain(out int tick);
            link.StateTick = tick;
            for (int p = 0; p < _owner.Length; p++) link.Ack[p] = Math.Max(link.Ack[p], tick);
            StatesSent++;
            _send(peer, _out.Clear().Byte((int)MatchMessage.State).Number(tick).Bytes(packet, packet.Length), Delivery.Reliable);
        }

        // ---- change of host ----

        /// <summary>What this computer knows for certain, for the one that takes over.</summary>
        public void WriteClaim(WireWriter w)
        {
            for (int p = 0; p < _owner.Length; p++) w.Number(_run.KnownUntil(p));
            for (int p = 0; p < _owner.Length; p++) WriteInputs(w, p, Math.Max(0, _run.KnownUntil(p) - 100), _run.KnownUntil(p), false, int.MaxValue);
        }

        /// <summary>New host: the last inputs decided by the old one and heard by this survivor only.</summary>
        public void ReadClaim(int from, WireReader r)
        {
            for (int p = 0; p < _owner.Length; p++) _links[from].Ack[p] = r.Number();
            while (r.Left > 0)
            {
                int player = r.Byte(), tick = r.Number();
                if (player >= _owner.Length) throw new WireException("unknown player");
                for (int same = r.Number(120); same > 0; same = r.Number(120))
                {
                    var input = r.Input();
                    for (int i = 0; i < same; i++, tick++) if (tick == _run.KnownUntil(player)) _run.AddTruth(player, input);
                }
            }
        }

        /// <summary>After the claims: the one that takes over goes on from there, the others listen to it.</summary>
        public void SetHost(int peer, double now)
        {
            HostPeer = peer;
            _now = now;
            _hasError = false;
            Speed = 1f;
            foreach (var link in _links) { link.Heard = now; link.HasTheirTime = false; link.Printed = Math.Max(link.Printed, _run.Certain); }
            if (!IsHost) return;
            for (int p = 0; p < _owner.Length; p++)
                while (IsLocal(p) && _run.KnownUntil(p) < _filled[p]) _run.AddTruth(p, _run.Guess(p, _run.KnownUntil(p)));
        }
    }

    /// <summary>First byte of a message during a match. The session has its own, above 32.</summary>
    public enum MatchMessage : byte { Inputs = 1, Decided = 2, State = 3, Claim = 4 }
}
