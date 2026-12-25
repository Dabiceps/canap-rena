using System;
using System.Text;
using CanapRena.Gameplay;
using CanapRena.Net.Play;

namespace CanapRena.Net.Session
{
    /// <summary>A packet that lies or is cut short.</summary>
    public sealed class WireException : Exception { public WireException(string what) : base(what) { } }

    public sealed class WireWriter
    {
        byte[] _data = new byte[256];
        public byte[] Data => _data;
        public int Length { get; private set; }

        public WireWriter Clear() { Length = 0; return this; }

        public WireWriter Byte(int v)
        {
            if (Length == _data.Length) Array.Resize(ref _data, Length * 2);
            _data[Length++] = (byte)v;
            return this;
        }

        /// <summary>Whole number from 0 up: 1 byte under 128.</summary>
        public WireWriter Number(uint v)
        {
            while (v >= 128) { Byte((int)(v | 128)); v >>= 7; }
            return Byte((int)v);
        }

        public WireWriter Number(int v) => Number((uint)v);
        public WireWriter Bool(bool v) => Byte(v ? 1 : 0);

        public WireWriter Long(ulong v)
        {
            for (int i = 0; i < 8; i++) Byte((int)(v >> (8 * i)));
            return this;
        }

        public WireWriter Bytes(byte[] v, int length)
        {
            Number(length);
            while (_data.Length < Length + length) Array.Resize(ref _data, _data.Length * 2);
            Buffer.BlockCopy(v, 0, _data, Length, length);
            Length += length;
            return this;
        }

        public WireWriter Text(string v) { var b = Encoding.UTF8.GetBytes(v ?? ""); return Bytes(b, b.Length); }

        public WireWriter Input(in WireInput v)
        {
            int mask = (v.Flags != 0 ? 1 : 0) | (v.MoveX != 0 || v.MoveY != 0 ? 2 : 0) | (v.AimX != 0 || v.AimY != 0 ? 4 : 0) | (v.Choice.Kind != ChoiceKind.None ? 8 : 0);
            Byte(mask);
            if ((mask & 1) != 0) Byte((int)v.Flags).Byte((int)v.Flags >> 8);
            if ((mask & 2) != 0) Byte(v.MoveX).Byte(v.MoveY);
            if ((mask & 4) != 0) Byte(v.AimX).Byte(v.AimX >> 8).Byte(v.AimY).Byte(v.AimY >> 8);
            if ((mask & 8) != 0) Byte((int)v.Choice.Kind).Byte(v.Choice.Index);
            return this;
        }
    }

    public sealed class WireReader
    {
        readonly byte[] _data;
        int _at;
        public WireReader(byte[] data) => _data = data;
        public int Left => _data.Length - _at;

        public int Byte() => _at < _data.Length ? _data[_at++] : throw new WireException("cut short");

        public uint UNumber()
        {
            uint v = 0;
            for (int shift = 0; shift < 35; shift += 7)
            {
                int b = Byte();
                v |= (uint)(b & 127) << shift;
                if (b < 128) return v;
            }
            throw new WireException("endless number");
        }

        public int Number(int max = int.MaxValue)
        {
            uint v = UNumber();
            if (v > (uint)max) throw new WireException("number out of bounds");
            return (int)v;
        }

        public bool Bool() => Byte() != 0;

        public ulong Long()
        {
            ulong v = 0;
            for (int i = 0; i < 8; i++) v |= (ulong)Byte() << (8 * i);
            return v;
        }

        public byte[] Bytes(int max)
        {
            int n = Number(max);
            if (n > Left) throw new WireException("cut short");
            var b = new byte[n];
            Buffer.BlockCopy(_data, _at, b, 0, n);
            _at += n;
            return b;
        }

        public string Text(int maxBytes) => Encoding.UTF8.GetString(Bytes(maxBytes));

        public WireInput Input()
        {
            var v = default(WireInput);
            int mask = Byte();
            if (mask > 15) throw new WireException("unknown input");
            if ((mask & 1) != 0) v.Flags = (WireInput.Bits)(Byte() | Byte() << 8);
            if ((mask & 2) != 0) { v.MoveX = (sbyte)Byte(); v.MoveY = (sbyte)Byte(); }
            if ((mask & 4) != 0) { v.AimX = (short)(Byte() | Byte() << 8); v.AimY = (short)(Byte() | Byte() << 8); }
            if ((mask & 8) != 0) v.Choice = new ChoiceCommand((ChoiceKind)Byte(), Byte());
            return v;
        }
    }
}
