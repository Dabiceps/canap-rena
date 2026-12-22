namespace CanapRena.Presentation
{
    /// <summary>
    /// Anti-doublon of the impact sounds (FEEL §4): counted per sound and per target, not per sound alone.
    /// Two players hit at the same moment ring twice; one player hit twice within the window rings once.
    /// </summary>
    public sealed class SoundGate
    {
        readonly float _window;
        readonly float[,] _last;

        public SoundGate(int kinds, int players, float window = 0.04f)
        {
            _window = window;
            _last = new float[kinds, players];
            for (int k = 0; k < kinds; k++) for (int p = 0; p < players; p++) _last[k, p] = float.NegativeInfinity;
        }

        public bool Allow(int kind, int target, float time)
        {
            if (kind < 0 || kind >= _last.GetLength(0) || target < 0 || target >= _last.GetLength(1)) return true;
            if (time - _last[kind, target] < _window) return false;
            _last[kind, target] = time;
            return true;
        }
    }
}
