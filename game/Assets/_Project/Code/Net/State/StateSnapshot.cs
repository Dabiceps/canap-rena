using System;

namespace CanapRena.Net.State
{
    /// <summary>
    /// A copy of every object reachable from the roots, put back in the same objects: whoever holds a player or the world keeps the right one.
    /// Objects born after the copy are simply no longer referenced. Reusable, no allocation once grown.
    /// </summary>
    public sealed unsafe class StateSnapshot
    {
        readonly StateCatalog _catalog;
        readonly ObjectIndex _index = new ObjectIndex();
        byte[] _bytes = new byte[1 << 16];
        object[] _references = new object[4096];
        int _byteCount, _referenceCount, _objectCount;

        public StateSnapshot(StateCatalog catalog) => _catalog = catalog;

        public int ObjectCount => _objectCount;
        public int ByteCount => _byteCount;
        public bool IsEmpty => _objectCount == 0;

        public void Save(object[] roots)
        {
            _index.Clear();
            _byteCount = _referenceCount = 0;
            for (int i = 0; i < roots.Length; i++) Meet(roots[i]);
            for (int i = 0; i < _index.Count; i++) SaveObject(_index[i]); // the list grows while objects are met
            _objectCount = _index.Count;
        }

        public void Restore()
        {
            if (IsEmpty) throw new StateException("nothing to restore");
            int b = 0, r = 0;
            fixed (byte* bytes = _bytes)
                for (int i = 0; i < _objectCount; i++)
                {
                    var o = _index[i];
                    var layout = TypeLayout.Of(o.GetType());
                    if (layout.Kind != TypeLayout.Shape.Array) { Put(layout, TypeLayout.BodyOf(o, layout), bytes, ref b, ref r); continue; }
                    var array = (Array)o;
                    byte* at = TypeLayout.DataOf(array);
                    int n = array.Length;
                    if (layout.Element == null)
                        for (int k = 0; k < n; k++) TypeLayout.WriteReference(at + k * layout.Stride, _references[r++]);
                    else if (layout.Element.Slots.Length == 0)
                    {
                        Buffer.MemoryCopy(bytes + b, at, (long)n * layout.Stride, (long)n * layout.Stride);
                        b += n * layout.Stride;
                    }
                    else for (int k = 0; k < n; k++) Put(layout.Element, at + k * layout.Stride, bytes, ref b, ref r);
                }
        }

        void Put(TypeLayout layout, byte* at, byte* bytes, ref int b, ref int r)
        {
            var runs = layout.Runs;
            for (int i = 0; i < runs.Length; i++) { Buffer.MemoryCopy(bytes + b, at + runs[i].Offset, runs[i].Size, runs[i].Size); b += runs[i].Size; }
            var slots = layout.Slots;
            for (int i = 0; i < slots.Length; i++) TypeLayout.WriteReference(at + slots[i].Offset, _references[r++]);
        }

        void SaveObject(object o)
        {
            var layout = TypeLayout.Of(o.GetType());
            if (layout.Kind != TypeLayout.Shape.Array) { Take(layout, TypeLayout.BodyOf(o, layout)); return; }
            var array = (Array)o;
            byte* at = TypeLayout.DataOf(array);
            int n = array.Length;
            if (layout.Element == null) for (int k = 0; k < n; k++) TakeReference(at + k * layout.Stride);
            else if (layout.Element.Slots.Length == 0) TakeBytes(at, n * layout.Stride);
            else for (int k = 0; k < n; k++) Take(layout.Element, at + k * layout.Stride);
        }

        void Take(TypeLayout layout, byte* at)
        {
            var runs = layout.Runs;
            for (int i = 0; i < runs.Length; i++) TakeBytes(at + runs[i].Offset, runs[i].Size);
            var slots = layout.Slots;
            for (int i = 0; i < slots.Length; i++) TakeReference(at + slots[i].Offset);
        }

        void TakeBytes(byte* at, int size)
        {
            if (_byteCount + size > _bytes.Length) Array.Resize(ref _bytes, Math.Max(_bytes.Length * 2, _byteCount + size));
            fixed (byte* bytes = _bytes) Buffer.MemoryCopy(at, bytes + _byteCount, size, size);
            _byteCount += size;
        }

        void TakeReference(byte* at)
        {
            var value = TypeLayout.ReadReference(at);
            if (_referenceCount == _references.Length) Array.Resize(ref _references, _referenceCount * 2);
            _references[_referenceCount++] = value;
            Meet(value);
        }

        // Text and shared or local objects are kept by reference and never opened.
        void Meet(object o)
        {
            if (o == null || o is string || o is UnityEngine.Object || _catalog.IsLocal(o) || _catalog.IsShared(o)) return;
            _index.Add(o, out _);
        }
    }
}
