using System;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Net.State;
using UnityEngine;

namespace CanapRena.Net.Play
{
    /// <summary>
    /// A match that never waits for the others: it plays a step with the inputs it has, guesses the missing ones, and when the true ones differ,
    /// goes back to that step and plays again up to now. Knows nothing of the network. Tick = the next step to play; "known until t" = every
    /// step before t is known.
    /// </summary>
    public sealed class RollbackMatch
    {
        /// <summary>Inputs kept per player: at least the longest delay between two computers, twice.</summary>
        public const int History = 512;
        /// <summary>A replay copies the state only this often: a copy costs ten steps.</summary>
        const int CopyEvery = 4;

        readonly WireInput[][] _truth, _guess, _played;
        readonly int[] _known;       // by player: the true input is known for every tick before
        readonly int[] _guessed;     // by player: a local guess (one's own input) exists before this tick
        readonly StateSnapshot[] _copies;
        readonly int[] _copyTick;
        readonly StateSnapshot _present;
        readonly MatchInput[] _inputs;
        readonly ulong[] _prints = new ulong[8];
        readonly int[] _printTick = new int[8];
        readonly EventGate _events;
        readonly Vector3[] _jumps;
        int _wrongFrom = int.MaxValue;

        public MatchSimulation Match { get; }
        public int Tick { get; private set; }
        /// <summary>Steps the present may run ahead of what is certain.</summary>
        public int MaxAhead { get; }
        public int Humans { get; }
        /// <summary>One fingerprint every so many steps.</summary>
        public int PrintEvery = 50;

        // measures
        public int Rollbacks { get; private set; }
        public int ReplayedSteps { get; private set; }
        public int DeepestRollback { get; private set; }

        public RollbackMatch(MatchSimulation match, int humans, int maxAhead = 26, EventGate events = null)
        {
            Match = match;
            Humans = humans;
            MaxAhead = maxAhead;
            _events = events;
            _truth = Table(); _guess = Table(); _played = Table();
            _known = new int[humans];
            _guessed = new int[humans];
            _inputs = new MatchInput[match.PlayerCount];
            _jumps = new Vector3[match.PlayerCount];
            _copies = new StateSnapshot[maxAhead + 2 + CopyEvery];
            _copyTick = new int[_copies.Length];
            for (int i = 0; i < _copies.Length; i++) { _copies[i] = new StateSnapshot(match.Catalog); _copyTick[i] = -1; }
            for (int i = 0; i < _printTick.Length; i++) _printTick[i] = -1;
            _present = new StateSnapshot(match.Catalog);
        }

        WireInput[][] Table()
        {
            var t = new WireInput[Humans][];
            for (int i = 0; i < t.Length; i++) t[i] = new WireInput[History];
            return t;
        }

        public int KnownUntil(int player) => _known[player];
        public WireInput Guess(int player, int tick) => _guess[player][tick % History];
        public WireInput Truth(int player, int tick) => _truth[player][tick % History];

        /// <summary>Every step before this one is played with true inputs for good.</summary>
        public int Certain { get { int m = int.MaxValue; for (int i = 0; i < _known.Length; i++) m = Math.Min(m, _known[i]); return m; } }

        /// <summary>The present may take one more step without outrunning what can be undone.</summary>
        public bool CanStep => Tick - Certain < MaxAhead;

        /// <summary>False when the match is so late that more inputs would overwrite some it has not played.</summary>
        public bool HasRoom(int player) => _known[player] - Math.Min(Tick, Certain) < History - 2 * MaxAhead;

        /// <summary>The true input of a player for the next unknown step, in order.</summary>
        public void AddTruth(int player, in WireInput input)
        {
            int tick = _known[player]++;
            _truth[player][tick % History] = input;
            if (tick < Tick && !_played[player][tick % History].Equals(input)) _wrongFrom = Math.Min(_wrongFrom, tick);
        }

        /// <summary>What a local player pressed for a step to come: played until the truth is known (it is nearly always the same).</summary>
        public void AddGuess(int player, int tick, in WireInput input)
        {
            _guess[player][tick % History] = input;
            _guessed[player] = tick + 1;
        }

        WireInput InputFor(int player, int tick)
        {
            if (tick < _known[player]) return _truth[player][tick % History];
            if (tick < _guessed[player]) return _guess[player][tick % History];
            return tick == 0 ? default : _played[player][(tick - 1) % History].Continued();
        }

        /// <summary>Goes back and replays if a guess was wrong. Call before Step, and whenever inputs arrived.</summary>
        public void Correct()
        {
            if (_wrongFrom < Tick)
            {
                int now = Tick, from = _wrongFrom;
                for (int i = 0; i < _jumps.Length; i++) _jumps[i] += Match.World.GetPlayer(i).Position;
                _wrongFrom = int.MaxValue;
                int ground = Match.World.Terrain.Version;
                from = RestoreBefore(from);
                if (Match.World.Terrain.Version != ground) GridTerrain.Redraws++;
                Rollbacks++;
                ReplayedSteps += now - from;
                DeepestRollback = Math.Max(DeepestRollback, now - from);
                _events?.GoBack(from);
                Tick = from;
                while (Tick < now) Play(true);
                for (int i = 0; i < _jumps.Length; i++) _jumps[i] -= Match.World.GetPlayer(i).Position;
            }
            _wrongFrom = int.MaxValue;
            _events?.Confirm(Math.Min(Certain, Tick));
        }

        /// <summary>How far the corrections since the last call moved a player: the picture may glide there instead of jumping.</summary>
        public Vector3 TakeJump(int player) { var jump = _jumps[player]; _jumps[player] = Vector3.zero; return jump; }

        /// <summary>One new step of the present.</summary>
        public void Step()
        {
            Correct();
            if (!CanStep) throw new InvalidOperationException("too far ahead of what is certain");
            Play();
            _events?.Confirm(Math.Min(Certain, Tick));
        }

        void Play(bool again = false)
        {
            int certain = Certain;
            if (certain <= Tick && (!again || Tick == certain || Tick % CopyEvery == 0)) // some input of this step is a guess: it may have to be undone
            {
                int slot = Tick % _copies.Length;
                Match.Save(_copies[slot]);
                _copyTick[slot] = Tick;
            }
            for (int p = 0; p < Humans; p++)
            {
                var input = InputFor(p, Tick);
                _played[p][Tick % History] = input;
                _inputs[p] = input.ToMatch();
            }
            _events?.BeginTick(Tick);
            Match.Step(_inputs);
            _events?.EndTick();
            Tick++;
            if (Tick % PrintEvery != 0) return;
            int at = Tick / PrintEvery % _prints.Length;
            _prints[at] = Match.Fingerprint();
            _printTick[at] = Tick;
        }

        // The last copy at this step or just before; the later ones came from wrong guesses.
        int RestoreBefore(int tick)
        {
            int slot = CopyBefore(tick);
            _copies[slot].Restore();
            tick = _copyTick[slot];
            for (int i = 0; i < _copyTick.Length; i++) if (_copyTick[i] > tick) _copyTick[i] = -1;
            return tick;
        }

        int CopyBefore(int tick)
        {
            int best = -1;
            for (int i = 0; i < _copyTick.Length; i++) if (_copyTick[i] >= 0 && _copyTick[i] <= tick && (best < 0 || _copyTick[i] > _copyTick[best])) best = i;
            return best >= 0 ? best : throw new InvalidOperationException($"no copy of step {tick} (now {Tick}, certain {Certain})");
        }

        /// <summary>Fingerprint of the state before a step, once it is certain. Multiple of PrintEvery.</summary>
        public bool TryFingerprint(int tick, out ulong print)
        {
            int at = tick / PrintEvery % _prints.Length;
            print = _prints[at];
            return _printTick[at] == tick && tick <= Certain && tick <= Tick && _wrongFrom >= tick;
        }

        /// <summary>The last certain step whose fingerprint is known, or -1.</summary>
        public int LastFingerprintTick
        {
            get
            {
                int best = -1;
                for (int i = 0; i < _printTick.Length; i++) if (_printTick[i] > best && TryFingerprint(_printTick[i], out _)) best = _printTick[i];
                return best;
            }
        }

        /// <summary>The whole state at the last certain step copied, to give to a computer that lost its way.</summary>
        public byte[] WriteCertain(out int tick)
        {
            Correct();
            tick = Math.Min(Certain, Tick);
            if (tick == Tick) return Match.Write();
            Match.Save(_present);
            int slot = CopyBefore(tick);
            _copies[slot].Restore();
            tick = _copyTick[slot];
            var packet = Match.Write();
            _present.Restore();
            return packet;
        }

        /// <summary>
        /// Takes the state of another computer at a step, and plays again up to the present. Inputs already known after that step are kept.
        /// A state older than what was already certain here is taken too: that is what being wrong means.
        /// </summary>
        public void ReadCertain(int tick, byte[] packet)
        {
            int now = Math.Max(Tick, tick);
            for (int p = 0; p < Humans; p++)
                if (_known[p] < tick) _known[p] = tick;
            Match.Read(packet);
            GridTerrain.Redraws++;
            for (int i = 0; i < _copyTick.Length; i++) _copyTick[i] = -1;
            for (int i = 0; i < _printTick.Length; i++) if (_printTick[i] > tick) _printTick[i] = -1;
            // The step before a state is not known here: a guess then starts from neutral sticks.
            if (tick > 0) for (int p = 0; p < Humans; p++) if (_known[p] == tick) _played[p][(tick - 1) % History] = default;
            _wrongFrom = int.MaxValue;
            _events?.GoBack(tick);
            Tick = tick;
            now = Math.Min(now, Certain + MaxAhead);
            while (Tick < now) Play(true);
            _events?.Confirm(Math.Min(Certain, Tick));
        }
    }
}
