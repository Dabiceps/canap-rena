namespace CanapRena.Presentation
{
    /// <summary>One fight theme per round, drawn at random, never the same one twice in a row (across the matches too). Pure.</summary>
    public sealed class ThemePicker
    {
        readonly int _count;
        readonly System.Random _rng;

        public ThemePicker(int count, int seed) { _count = count; _rng = new System.Random(seed); }

        /// <summary>The theme being played, -1 before the first one.</summary>
        public int Current { get; private set; } = -1;

        public int Next()
        {
            if (_count <= 0) return -1;
            if (_count == 1) return Current = 0;
            return Current = Current < 0 ? _rng.Next(_count) : (Current + 1 + _rng.Next(_count - 1)) % _count;
        }
    }
}
