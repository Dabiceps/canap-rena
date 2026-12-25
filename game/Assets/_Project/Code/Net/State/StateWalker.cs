using System;
using System.Collections;
using System.Collections.Generic;

namespace CanapRena.Net.State
{
    /// <summary>
    /// Goes through the meaning of the state, always in the same order on every computer: a list or a queue is its items (not its spare room), a
    /// dictionary its pairs sorted by key, a shared object its name. The fingerprint, the text dump and the network copy are three uses of it.
    /// </summary>
    public abstract unsafe class StateWalker
    {
        internal enum Mark : byte { Null = 0, Seen = 1, New = 2, Shared = 3, Text = 4 }

        internal readonly StateCatalog Catalog;
        readonly ObjectIndex _index = new ObjectIndex();
        readonly List<object> _keys = new List<object>();

        protected StateWalker(StateCatalog catalog) => Catalog = catalog;

        internal abstract void Bytes(byte* at, int size);
        internal abstract void Number(int value);
        internal abstract void Head(Mark mark, object o, int index);
        internal virtual bool Named => false;
        internal virtual void Enter(string name) { }
        internal virtual void Leave() { }

        protected void Walk(object[] roots)
        {
            _index.Clear();
            for (int i = 0; i < roots.Length; i++)
            {
                if (Named) Enter(roots[i].GetType().Name);
                Reference(roots[i]);
                if (Named) Leave();
            }
        }

        void Reference(object o)
        {
            // A listener of this computer is nothing for the others: same mark whether there is one or not.
            if (o == null || Catalog.IsLocal(o)) { Head(Mark.Null, null, 0); return; }
            if (o is string) { Head(Mark.Text, o, 0); return; }
            if (Catalog.IsShared(o)) { Head(Mark.Shared, o, 0); return; }
            int index = _index.Add(o, out bool added);
            if (!added) { Head(Mark.Seen, o, index); return; }
            Head(Mark.New, o, index);
            var layout = TypeLayout.Of(o.GetType());
            switch (layout.Kind)
            {
                case TypeLayout.Shape.Array:
                    var array = (Array)o;
                    Number(array.Length);
                    Elements(layout, array, array.Length);
                    break;
                case TypeLayout.Shape.List:
                    byte* list = TypeLayout.AddressOf(o);
                    int count = *(int*)(list + layout.CountOffset);
                    var items = (Array)TypeLayout.ReadReference(list + layout.ItemsOffset);
                    Number(count);
                    if (count > 0) Elements(TypeLayout.Of(items.GetType()), items, count);
                    break;
                case TypeLayout.Shape.Queue:
                    byte* queue = TypeLayout.AddressOf(o);
                    int size = *(int*)(queue + layout.CountOffset), head = *(int*)(queue + layout.HeadOffset);
                    var ring = (Array)TypeLayout.ReadReference(queue + layout.ItemsOffset);
                    Number(size);
                    if (size == 0) break;
                    int before = Math.Min(size, ring.Length - head); // the rest starts again at the beginning of the array
                    var ringLayout = TypeLayout.Of(ring.GetType());
                    Elements(ringLayout, ring, before, head);
                    if (size > before) Elements(ringLayout, ring, size - before);
                    break;
                case TypeLayout.Shape.Dictionary: Pairs((IDictionary)o); break;
                case TypeLayout.Shape.Set: Members((IEnumerable)o); break;
                default: Fields(layout, TypeLayout.BodyOf(o, layout)); break;
            }
        }

        void Elements(TypeLayout layout, Array array, int count, int from = 0)
        {
            byte* at = TypeLayout.DataOf(array) + from * layout.Stride;
            if (!Named && layout.Element != null && layout.Element.Slots.Length == 0 && layout.Element.Runs.Length == 1 && layout.Element.Runs[0].Size == layout.Stride)
            {
                Bytes(at, count * layout.Stride);
                return;
            }
            for (int k = 0; k < count; k++, at += layout.Stride)
            {
                if (Named) Enter("[" + k + "]");
                if (layout.Element == null) Reference(TypeLayout.ReadReference(at));
                else Fields(layout.Element, at);
                if (Named) Leave();
            }
        }

        void Fields(TypeLayout layout, byte* at)
        {
            if (Named) NamedRuns(layout, at);
            else for (int i = 0; i < layout.Runs.Length; i++) Bytes(at + layout.Runs[i].Offset, layout.Runs[i].Size);
            for (int i = 0; i < layout.Slots.Length; i++)
            {
                if (Named) Enter(layout.Slots[i].Name);
                Reference(TypeLayout.ReadReference(at + layout.Slots[i].Offset));
                if (Named) Leave();
            }
        }

        void NamedRuns(TypeLayout layout, byte* at)
        {
            foreach (var r in layout.Named) { Enter(r.Name); Bytes(at + r.Offset, r.Size); Leave(); }
        }

        void Pairs(IDictionary pairs)
        {
            Number(pairs.Count);
            foreach (object key in Sorted(pairs.Keys))
            {
                if (Named) Enter("{" + key + "}");
                Boxed(key);
                Boxed(pairs[key]);
                if (Named) Leave();
            }
        }

        void Members(IEnumerable set)
        {
            var sorted = Sorted(set);
            Number(sorted.Length);
            foreach (object key in sorted) Boxed(key);
        }

        object[] Sorted(IEnumerable keys)
        {
            _keys.Clear();
            foreach (object k in keys)
            {
                if (!(k is string) && !k.GetType().IsPrimitive && !k.GetType().IsEnum)
                    throw new StateException($"a dictionary or a set of the state has keys of type {k.GetType()}: use a number, an enum or a text.");
                _keys.Add(k);
            }
            var sorted = _keys.ToArray();
            Array.Sort(sorted, (a, b) => a is string s ? string.CompareOrdinal(s, (string)b) : ((IComparable)a).CompareTo(b));
            return sorted;
        }

        // A key or a value of a dictionary: a plain struct comes boxed, with its data after the object header.
        void Boxed(object o)
        {
            if (o == null || !o.GetType().IsValueType) { Reference(o); return; }
            var layout = TypeLayout.Of(o.GetType());
            Fields(layout, TypeLayout.BodyOf(o, layout));
        }
    }

    /// <summary>Fingerprint of the whole state: two computers that agree have the same number.</summary>
    public sealed unsafe class StateHasher : StateWalker
    {
        StateHash _hash;

        public StateHasher(StateCatalog catalog) : base(catalog) { }

        public ulong Compute(params object[] roots)
        {
            _hash = default;
            Walk(roots);
            return _hash.Value;
        }

        internal override void Bytes(byte* at, int size) => _hash.Add(at, size);
        internal override void Number(int value) => _hash.Add((ulong)(uint)value);

        internal override void Head(Mark mark, object o, int index)
        {
            _hash.Add((ulong)mark);
            if (mark == Mark.Seen) _hash.Add((ulong)index);
            else if (mark == Mark.Shared) _hash.Add(Catalog.HashOf(o));
            else if (mark == Mark.Text) _hash.Add(StateHash.OfText((string)o));
        }
    }

    /// <summary>One line per value, with its path: the difference between two dumps names the field that left first.</summary>
    public sealed unsafe class StateDumper : StateWalker
    {
        readonly List<string> _path = new List<string>();
        readonly List<string> _lines = new List<string>();

        public StateDumper(StateCatalog catalog) : base(catalog) { }

        public List<string> Dump(params object[] roots)
        {
            _path.Clear();
            _lines.Clear();
            Walk(roots);
            return new List<string>(_lines);
        }

        /// <summary>First lines that differ between two dumps ("path = a | b").</summary>
        public static List<string> Differences(List<string> a, List<string> b, int max = 20)
        {
            var result = new List<string>();
            for (int i = 0; i < Math.Max(a.Count, b.Count) && result.Count < max; i++)
            {
                string left = i < a.Count ? a[i] : "(nothing)", right = i < b.Count ? b[i] : "(nothing)";
                if (left != right) result.Add(left + "  |  " + right);
            }
            return result;
        }

        internal override bool Named => true;
        internal override void Enter(string name) => _path.Add(name);
        internal override void Leave() => _path.RemoveAt(_path.Count - 1);
        void Line(string value) => _lines.Add(string.Join("/", _path) + " = " + value);

        internal override void Bytes(byte* at, int size)
        {
            ulong raw = 0;
            for (int i = 0; i < size && i < 8; i++) raw |= (ulong)at[i] << (8 * i);
            Line(size == 4 ? $"0x{raw:X8} ({*(int*)at}, {(*(float*)at).ToString("R", System.Globalization.CultureInfo.InvariantCulture)})" : "0x" + raw.ToString("X"));
        }

        internal override void Number(int value) => Line("count " + value);
        internal override void Head(Mark mark, object o, int index)
            => Line(mark == Mark.New ? "new " + o.GetType().Name : mark == Mark.Seen ? "object " + index : mark == Mark.Shared ? Catalog.NameOf(o) : mark == Mark.Text ? "\"" + o + "\"" : mark.ToString());
    }

    public static class StateSupport
    {
        static bool _tested;
        static string _error;

        /// <summary>Null when this runtime can copy and compare states, else the reason: online play then refuses to start.</summary>
        public static string Error
        {
            get
            {
                if (_tested) return _error;
                _error = TypeLayout.SelfTest();
                _tested = true;
                return _error;
            }
        }
    }
}
