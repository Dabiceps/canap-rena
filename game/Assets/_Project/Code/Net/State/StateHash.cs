namespace CanapRena.Net.State
{
    /// <summary>64-bit running hash: only integer operations, so the same on every processor.</summary>
    internal unsafe struct StateHash
    {
        const ulong Prime = 0x9E3779B185EBCA87UL;
        public ulong Value;

        public void Add(ulong v)
        {
            ulong h = (Value ^ v) * Prime;
            Value = h ^ (h >> 29);
        }

        public void Add(byte* at, int size)
        {
            for (; size >= 8; size -= 8, at += 8) Add(*(ulong*)at);
            if (size == 0) return;
            ulong tail = 0;
            for (int i = 0; i < size; i++) tail |= (ulong)at[i] << (8 * i);
            Add(tail);
        }

        public static ulong OfText(string text)
        {
            var h = new StateHash { Value = Prime ^ (ulong)text.Length };
            fixed (char* c = text) h.Add((byte*)c, text.Length * 2);
            return h.Value;
        }
    }
}
