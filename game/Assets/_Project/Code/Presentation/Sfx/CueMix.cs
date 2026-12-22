namespace CanapRena.Presentation
{
    /// <summary>
    /// Four players choose at the same time: the same menu sound rings once per window, and the more menu sounds have just started,
    /// the lower the next one. Pure: volume 0 = do not play.
    /// </summary>
    public sealed class CueMix
    {
        const float Window = 0.06f, Crowd = 0.25f, Step = 0.3f;

        readonly float[] _last;

        public CueMix(int kinds)
        {
            _last = new float[kinds];
            for (int i = 0; i < kinds; i++) _last[i] = float.NegativeInfinity;
        }

        public float Volume(int kind, float time)
        {
            if (time - _last[kind] < Window) return 0f;
            int recent = 0;
            for (int i = 0; i < _last.Length; i++) if (time - _last[i] < Crowd) recent++;
            _last[kind] = time;
            return 1f / (1f + Step * recent);
        }
    }
}
