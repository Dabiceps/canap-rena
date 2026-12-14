namespace CanapRena.Gameplay
{
    /// <summary>Deterministic xorshift32 generator for the simulation (the only source of chance). Value type: copy = same sequence.</summary>
    public struct SimRandom
    {
        uint _state;

        /// <summary>
        /// The seed is scrambled (splitmix-style finalizer) so close seeds (round 1, round 2...) give unrelated sequences and the first
        /// draw is never degenerate. A scrambled 0 is replaced by 1 (xorshift never leaves 0).
        /// </summary>
        public SimRandom(uint seed)
        {
            uint z = seed + 0x9E3779B9u;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            z ^= z >> 16;
            _state = z == 0u ? 1u : z;
        }

        /// <summary>Next value in [0, 1).</summary>
        public float NextFloat()
        {
            if (_state == 0u) _state = 1u; // default(SimRandom)
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return (x >> 8) * (1f / 16777216f);
        }
    }
}
