using System;

namespace CanapRena.Net.State
{
    /// <summary>Objects already met, by address: open addressing, cleared in one step, no allocation once grown.</summary>
    internal sealed unsafe class ObjectIndex
    {
        long[] _keys = new long[4096];
        int[] _stamps = new int[4096];
        int[] _values = new int[4096];
        object[] _objects = new object[2048];
        int _stamp;

        public int Count { get; private set; }
        public object this[int index] => _objects[index];

        public void Clear() { _stamp++; Count = 0; }

        /// <summary>Drops the references kept from the last use.</summary>
        public void Release() { Array.Clear(_objects, 0, _objects.Length); Clear(); }

        /// <summary>Index of the object; <paramref name="added"/> when it is met for the first time.</summary>
        public int Add(object o, out bool added)
        {
            if (Count * 2 >= _keys.Length) Grow();
            long key = (long)TypeLayout.AddressOf(o);
            int mask = _keys.Length - 1, at = (int)((ulong)(key * -7046029254386353131L) >> 40) & mask;
            while (_stamps[at] == _stamp)
            {
                if (_keys[at] == key) { added = false; return _values[at]; }
                at = (at + 1) & mask;
            }
            _stamps[at] = _stamp;
            _keys[at] = key;
            _values[at] = Count;
            if (Count == _objects.Length) Array.Resize(ref _objects, Count * 2);
            _objects[Count] = o;
            added = true;
            return Count++;
        }

        void Grow()
        {
            int count = Count, size = _keys.Length * 2;
            _keys = new long[size];
            _stamps = new int[size];
            _values = new int[size];
            _stamp = 1;
            Count = 0;
            for (int i = 0; i < count; i++) Add(_objects[i], out _);
        }
    }
}
