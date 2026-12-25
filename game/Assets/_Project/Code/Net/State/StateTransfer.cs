using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

namespace CanapRena.Net.State
{
    /// <summary>The whole state as a compressed packet, for a computer whose match no longer agrees (or who comes back).</summary>
    public sealed unsafe class StateWriter : StateWalker
    {
        readonly MemoryStream _stream = new MemoryStream(1 << 17);
        readonly Dictionary<string, int> _texts = new Dictionary<string, int>(StringComparer.Ordinal);
        BinaryWriter _out;

        public StateWriter(StateCatalog catalog) : base(catalog) { }

        public byte[] Write(params object[] roots)
        {
            _stream.SetLength(0);
            _texts.Clear();
            _out = new BinaryWriter(_stream, Encoding.UTF8, true);
            Walk(roots);
            _out.Flush();
            var packed = new MemoryStream();
            using (var deflate = new DeflateStream(packed, CompressionLevel.Fastest, true)) deflate.Write(_stream.GetBuffer(), 0, (int)_stream.Length);
            return packed.ToArray();
        }

        internal override void Bytes(byte* at, int size) => _out.Write(new ReadOnlySpan<byte>(at, size));
        internal override void Number(int value) => _out.Write(value);

        internal override void Head(Mark mark, object o, int index)
        {
            _out.Write((byte)mark);
            switch (mark)
            {
                case Mark.Seen: _out.Write(index); break;
                case Mark.New: Text(StateTypes.NameOf(o.GetType())); break;
                case Mark.Text: Text((string)o); break;
                case Mark.Shared:
                    if (!Catalog.Knows(o)) throw new StateException($"{Catalog.NameOf(o)} is not in the catalogue: it cannot travel. Add it in MatchFactory.Catalog.");
                    Text(Catalog.NameOf(o));
                    break;
            }
        }

        // The same names come back hundreds of times: a number after the first time.
        void Text(string text)
        {
            if (_texts.TryGetValue(text, out int index)) { _out.Write(index); return; }
            _out.Write(-1);
            _out.Write(text);
            _texts.Add(text, _texts.Count);
        }
    }

    /// <summary>
    /// Reads a packet of <see cref="StateWriter"/> into the local objects: the ones that sit at the same place are filled, never replaced,
    /// so the screen keeps the right players. Everything received is checked: types, sizes, references. An error leaves the match unusable:
    /// the caller restores its snapshot or leaves.
    /// </summary>
    public sealed unsafe class StateReader
    {
        const int MaxBytes = 1 << 25;

        readonly StateCatalog _catalog;
        readonly List<object> _objects = new List<object>();
        readonly List<string> _texts = new List<string>();
        readonly HashSet<object> _claimed = new HashSet<object>(new StateCatalog.ByReference());
        byte[] _data;
        int _at;

        public StateReader(StateCatalog catalog) => _catalog = catalog;

        public void Read(byte[] packet, params object[] roots)
        {
            _data = Unpack(packet);
            _at = 0;
            _objects.Clear();
            _texts.Clear();
            _claimed.Clear();
            foreach (object root in roots)
                if (!ReferenceEquals(Reference(root, root.GetType()), root)) throw new StateException("the packet is not a state of this match");
            if (_at != _data.Length) throw new StateException("the packet is longer than the state");
        }

        static byte[] Unpack(byte[] packet)
        {
            var plain = new MemoryStream();
            var buffer = new byte[1 << 15];
            try
            {
                using (var inflate = new DeflateStream(new MemoryStream(packet), CompressionMode.Decompress))
                    for (int n; (n = inflate.Read(buffer, 0, buffer.Length)) > 0;)
                    {
                        plain.Write(buffer, 0, n);
                        if (plain.Length > MaxBytes) throw new StateException("packet too large");
                    }
            }
            catch (Exception e) when (e is InvalidDataException || e is IOException) { throw new StateException("damaged packet"); }
            return plain.ToArray();
        }

        void Need(long size) { if (size < 0 || _at + size > _data.Length) throw new StateException("packet cut short"); }

        int Number()
        {
            Need(4);
            int v = BitConverter.ToInt32(_data, _at);
            _at += 4;
            return v;
        }

        // A count of things that take at least one byte each: a wrong count never allocates more than the packet itself.
        int Count(int smallest)
        {
            int n = Number();
            if (n < 0) throw new StateException("negative count");
            Need((long)n * smallest);
            return n;
        }

        string Text()
        {
            int index = Number();
            if (index >= 0) return index < _texts.Count ? _texts[index] : throw new StateException("unknown text");
            int length = 0;
            for (int shift = 0; ; shift += 7)
            {
                Need(1);
                byte b = _data[_at++];
                length |= (b & 127) << shift;
                if (b < 128) break;
                if (shift >= 21) throw new StateException("text too long");
            }
            Need(length);
            string text = Encoding.UTF8.GetString(_data, _at, length);
            _at += length;
            _texts.Add(text);
            return text;
        }

        object Reference(object local, Type slot)
        {
            Need(1);
            var mark = (StateWalker.Mark)_data[_at++];
            object value;
            switch (mark)
            {
                case StateWalker.Mark.Null: return local != null && _catalog.IsLocal(local) ? local : null; // this computer keeps its listeners
                case StateWalker.Mark.Text: value = Text(); break;
                case StateWalker.Mark.Shared: value = _catalog.Find(Text()); break;
                case StateWalker.Mark.Seen:
                    int index = Number();
                    value = index >= 0 && index < _objects.Count ? _objects[index] : throw new StateException("unknown object");
                    break;
                case StateWalker.Mark.New: value = New(local); break;
                default: throw new StateException("unknown mark");
            }
            if (!slot.IsInstanceOfType(value)) throw new StateException($"{value.GetType().Name} in a place for {slot.Name}");
            return value;
        }

        object New(object local)
        {
            var type = StateTypes.Find(Text());
            if (type == typeof(string) || typeof(UnityEngine.Object).IsAssignableFrom(type) || type.IsAbstract) throw new StateException("type refused: " + type);
            var layout = TypeLayout.Of(type);
            bool same = local != null && local.GetType() == type && _claimed.Add(local);
            if (layout.Kind == TypeLayout.Shape.Array)
            {
                int n = Count(1);
                var array = same && ((Array)local).Length == n ? (Array)local : Array.CreateInstance(type.GetElementType(), n);
                _objects.Add(array);
                Elements(layout, array, n);
                return array;
            }
            object o = same ? local : layout.Kind == TypeLayout.Shape.Object ? RuntimeHelpers.GetUninitializedObject(type) : Activator.CreateInstance(type);
            _objects.Add(o);
            switch (layout.Kind)
            {
                case TypeLayout.Shape.List: ReadList(layout, o); break;
                case TypeLayout.Shape.Queue: ReadQueue(layout, o); break;
                case TypeLayout.Shape.Dictionary: ReadPairs((IDictionary)o, type.GetGenericArguments()); break;
                case TypeLayout.Shape.Set: throw new StateException("sets do not travel yet: use a list or a dictionary");
                default: Fields(layout, TypeLayout.BodyOf(o, layout)); break;
            }
            return o;
        }

        void ReadList(TypeLayout layout, object list)
        {
            int n = Count(1);
            byte* at = TypeLayout.AddressOf(list);
            var items = (Array)TypeLayout.ReadReference(at + layout.ItemsOffset);
            if (items == null || items.Length < n)
            {
                items = Array.CreateInstance(layout.Type.GetGenericArguments()[0], Math.Max(4, n));
                TypeLayout.WriteReference(at + layout.ItemsOffset, items);
            }
            Elements(TypeLayout.Of(items.GetType()), items, n);
            Array.Clear(items, n, items.Length - n);
            *(int*)(at + layout.CountOffset) = n;
            ++*(int*)(at + layout.VersionOffset);
        }

        void ReadQueue(TypeLayout layout, object queue)
        {
            int n = Count(1);
            byte* at = TypeLayout.AddressOf(queue);
            var items = (Array)TypeLayout.ReadReference(at + layout.ItemsOffset);
            if (items == null || items.Length < n)
            {
                items = Array.CreateInstance(layout.Type.GetGenericArguments()[0], Math.Max(4, n));
                TypeLayout.WriteReference(at + layout.ItemsOffset, items);
            }
            Elements(TypeLayout.Of(items.GetType()), items, n);
            Array.Clear(items, n, items.Length - n);
            *(int*)(at + layout.HeadOffset) = 0;
            *(int*)(at + layout.TailOffset) = items.Length == n ? 0 : n;
            *(int*)(at + layout.CountOffset) = n;
            ++*(int*)(at + layout.VersionOffset);
        }

        void ReadPairs(IDictionary pairs, Type[] types)
        {
            int n = Count(1);
            var keys = new object[n];
            var values = new object[n];
            for (int i = 0; i < n; i++)
            {
                keys[i] = Boxed(null, types[0]) ?? throw new StateException("null key");
                values[i] = Boxed(pairs.Contains(keys[i]) ? pairs[keys[i]] : null, types[1]);
            }
            pairs.Clear();
            for (int i = 0; i < n; i++)
            {
                if (pairs.Contains(keys[i])) throw new StateException("key given twice");
                pairs.Add(keys[i], values[i]);
            }
        }

        object Boxed(object local, Type type)
        {
            if (!type.IsValueType) return Reference(local, type);
            object box = RuntimeHelpers.GetUninitializedObject(type);
            var layout = TypeLayout.Of(type);
            Fields(layout, TypeLayout.BodyOf(box, layout));
            return box;
        }

        void Elements(TypeLayout layout, Array array, int count)
        {
            var element = layout.Type.GetElementType();
            byte* at = TypeLayout.DataOf(array);
            for (int k = 0; k < count; k++, at += layout.Stride)
            {
                if (layout.Element == null) TypeLayout.WriteReference(at, Reference(TypeLayout.ReadReference(at), element));
                else Fields(layout.Element, at);
            }
        }

        void Fields(TypeLayout layout, byte* at)
        {
            foreach (var run in layout.Runs)
            {
                Need(run.Size);
                fixed (byte* data = _data) Buffer.MemoryCopy(data + _at, at + run.Offset, run.Size, run.Size);
                _at += run.Size;
            }
            foreach (var slot in layout.Slots)
                TypeLayout.WriteReference(at + slot.Offset, Reference(TypeLayout.ReadReference(at + slot.Offset), slot.Type));
        }
    }

    /// <summary>The types allowed in a packet: ours, plain values and the usual containers. Nothing else is ever created from the network.</summary>
    internal static class StateTypes
    {
        static readonly Dictionary<string, Type> Found = new Dictionary<string, Type>(StringComparer.Ordinal);

        public static string NameOf(Type type)
        {
            if (!Allowed(type)) throw new StateException($"{type} cannot travel");
            string name = type.AssemblyQualifiedName;
            Found[name] = type;
            return name;
        }

        public static Type Find(string name)
        {
            if (Found.TryGetValue(name, out var type)) return type;
            type = Type.GetType(name, false);
            if (type == null || !Allowed(type)) throw new StateException("type refused: " + name);
            Found[name] = type;
            return type;
        }

        static bool Allowed(Type type)
        {
            if (type.IsArray) return Allowed(type.GetElementType());
            if (type.IsPrimitive || type == typeof(string)) return true;
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return true; // the element of a list; an instance only ever comes from the catalogue
            if (type.IsGenericType && type.Namespace == "System.Collections.Generic")
            {
                var open = type.GetGenericTypeDefinition();
                if (open != typeof(List<>) && open != typeof(Queue<>) && open != typeof(Dictionary<,>)) return false;
                return Array.TrueForAll(type.GetGenericArguments(), Allowed);
            }
            string assembly = type.Assembly.GetName().Name;
            return assembly.StartsWith("CanapRena.", StringComparison.Ordinal) || type.Namespace == "UnityEngine" && type.IsValueType;
        }
    }
}
