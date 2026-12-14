namespace CanapRena.Gameplay
{
    /// <summary>Tiny deterministic generator (SplitMix64). Same seed, same sequence, on every platform.</summary>
    public struct DraftRandom
    {
        ulong _state;

        public DraftRandom(ulong seed) { _state = seed; }

        /// <summary>Derives a seed from the match seed, the round number and the player id.</summary>
        public static ulong Derive(int matchSeed, int round, int playerId)
        {
            unchecked
            {
                ulong h = (ulong)(uint)matchSeed * 0x9E3779B97F4A7C15UL;
                h ^= (ulong)(uint)round * 0xBF58476D1CE4E5B9UL;
                h ^= (ulong)(uint)playerId * 0x94D049BB133111EBUL;
                return h;
            }
        }

        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Uniform in [0, 1).</summary>
        public double NextDouble() => (NextULong() >> 11) * (1.0 / 9007199254740992.0);

        /// <summary>Uniform in [0, max).</summary>
        public int NextInt(int max) => max <= 1 ? 0 : (int)(NextULong() % (ulong)max);
    }
}
