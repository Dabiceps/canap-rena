using System;
using CanapRena.Net.Transport;

namespace CanapRena.Net.Steam
{
    /// <summary>
    /// The code read aloud to a friend: who the host is (32 bits of its Steam number) and a secret of 8 bits, in 8 signs that cannot be
    /// mistaken for each other. Nothing is published anywhere: without the code, nobody gets in.
    /// </summary>
    public static class JoinCode
    {
        const string Signs = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        const ulong Person = 0x0110000100000000; // a player account of the public Steam

        public static string Write(PeerId host, int secret)
        {
            ulong v = (host.Value & 0xFFFFFFFF) << 8 | (byte)secret;
            var s = new char[9];
            for (int i = 8; i >= 0; i--) { if (i == 4) { s[i] = '-'; continue; } s[i] = Signs[(int)(v & 31)]; v >>= 5; }
            return new string(s);
        }

        public static bool TryRead(string text, out PeerId host, out int secret)
        {
            host = default; secret = 0;
            ulong v = 0;
            int n = 0;
            foreach (char typed in (text ?? "").ToUpperInvariant())
            {
                if (typed == '-' || char.IsWhiteSpace(typed)) continue;
                int sign = Signs.IndexOf(typed == 'O' ? '0' : typed == 'I' || typed == 'L' ? '1' : typed);
                if (sign < 0 || ++n > 8) return false;
                v = v << 5 | (uint)sign;
            }
            if (n != 8 || v >> 8 == 0) return false;
            secret = (int)(v & 255);
            host = new PeerId(Person | v >> 8);
            return true;
        }
    }
}
