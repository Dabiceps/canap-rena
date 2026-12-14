namespace CanapRena.Match.Lobby
{
    /// <summary>
    /// Pure navigation of the draft cards with a gamepad: left/right moves the focus (clamped, no wrap), a stick move counts
    /// once until it comes back to the centre (no auto-repeat, no allocation).
    /// </summary>
    public static class DraftFocusNav
    {
        public const float Engage = 0.6f;
        public const float Release = 0.3f;

        /// <summary>New focus after a step of direction (-1 / 0 / +1). A negative current focus starts on card 0.</summary>
        public static int Move(int current, int direction, int cardCount)
        {
            if (cardCount <= 0) return -1;
            if (current < 0) current = 0;
            int next = current + direction;
            if (next < 0) next = 0;
            if (next > cardCount - 1) next = cardCount - 1;
            return next;
        }

        /// <summary>-1 / 0 / +1 once per stick push; latched stays true until |x| falls under Release.</summary>
        public static int StickStep(float x, ref bool latched)
        {
            float a = x < 0f ? -x : x;
            if (latched)
            {
                if (a < Release) latched = false;
                return 0;
            }
            if (a < Engage) return 0;
            latched = true;
            return x < 0f ? -1 : 1;
        }
    }
}
