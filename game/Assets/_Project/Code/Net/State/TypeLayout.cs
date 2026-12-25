using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;

namespace CanapRena.Net.State
{
    /// <summary>
    /// Where the data of a type sits in memory: runs of plain bytes (numbers, enums, plain structs) and slots holding a reference.
    /// Built once per type by reflection, so a new spell, card or field needs no code here. Fields are taken in a fixed order (base type
    /// first, then by name), never in the order the runtime lists them.
    /// </summary>
    internal sealed unsafe class TypeLayout
    {
        internal struct Run { public int Offset, Size; public string Name; }
        internal struct Slot { public int Offset; public string Name; public Type Type; }
        /// <summary>A managed reference seen through a raw address (written with the garbage collector's barrier).</summary>
        internal struct Reference { public object Value; }

        internal enum Shape { Object, Array, List, Dictionary, Set, Queue }

        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public readonly Type Type;
        public readonly Shape Kind;
        /// <summary>Merged runs (no padding inside), for copies and prints; <see cref="Named"/> keeps one entry per field, for the text dump.</summary>
        public readonly Run[] Runs;
        public readonly Run[] Named;
        public readonly Slot[] Slots;
        /// <summary>Element layout and stride (arrays), items array and count (lists), entries (dictionaries, sets).</summary>
        public readonly TypeLayout Element;
        public readonly int Stride;
        public readonly int ItemsOffset = -1, CountOffset = -1, VersionOffset = -1;
        /// <summary>Queues turn round in their array: first item, next free place.</summary>
        public readonly int HeadOffset = -1, TailOffset = -1;

        static readonly Dictionary<Type, TypeLayout> Cache = new Dictionary<Type, TypeLayout>();
        static int _arrayHeader = -1;

        public static TypeLayout Of(Type type)
        {
            if (Cache.TryGetValue(type, out var layout)) return layout;
            layout = new TypeLayout(type);
            Cache[type] = layout;
            return layout;
        }

        TypeLayout(Type type)
        {
            Type = type;
            var named = new List<Run>();
            var slots = new List<Slot>();
            if (type.IsArray)
            {
                if (type.GetArrayRank() != 1) throw new NotSupportedException($"State: {type} has several dimensions; use a flat array.");
                Kind = Shape.Array;
                var element = type.GetElementType();
                if (element.IsValueType) Element = Of(element);
                Stride = StrideOf(element);
            }
            else
            {
                if (type.IsPrimitive || type.IsEnum) named.Add(new Run { Offset = 0, Size = SizeOfPlain(type), Name = "" });
                else Collect(type, 0, "", named, slots);
                if (type.IsGenericType)
                {
                    var open = type.GetGenericTypeDefinition();
                    if (open == typeof(List<>)) Kind = Shape.List;
                    else if (open == typeof(Dictionary<,>)) Kind = Shape.Dictionary;
                    else if (open == typeof(HashSet<>)) Kind = Shape.Set;
                    else if (open == typeof(Queue<>)) Kind = Shape.Queue;
                }
                if (Kind == Shape.Queue)
                {
                    ItemsOffset = OffsetOf(type, "_array");
                    HeadOffset = OffsetOf(type, "_head");
                    TailOffset = OffsetOf(type, "_tail");
                    CountOffset = OffsetOf(type, "_size");
                    VersionOffset = OffsetOf(type, "_version");
                }
                if (Kind == Shape.List)
                {
                    ItemsOffset = OffsetOf(type, "_items");
                    CountOffset = OffsetOf(type, "_size");
                    VersionOffset = OffsetOf(type, "_version");
                }
            }
            Named = named.ToArray();
            Slots = slots.ToArray();
            Runs = Merge(named);
        }

        static void Collect(Type type, int at, string path, List<Run> runs, List<Slot> slots)
        {
            var chain = new List<Type>();
            for (var t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType) chain.Insert(0, t);
            foreach (var level in chain)
            {
                var fields = level.GetFields(Own);
                Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                foreach (var f in fields)
                {
                    int offset = at + UnsafeUtility.GetFieldOffset(f);
                    string name = path.Length == 0 ? f.Name : path + "." + f.Name;
                    var ft = f.FieldType;
                    if (ft.IsPointer || ft == typeof(IntPtr) || ft == typeof(UIntPtr)) throw new NotSupportedException($"State: {type}.{name} is a native pointer.");
                    if (ft.IsPrimitive || ft.IsEnum) runs.Add(new Run { Offset = offset, Size = SizeOfPlain(ft), Name = name });
                    else if (ft.IsValueType) Collect(ft, offset, name, runs, slots);
                    else slots.Add(new Slot { Offset = offset, Name = name, Type = ft });
                }
            }
        }

        static Run[] Merge(List<Run> named)
        {
            var sorted = new List<Run>(named);
            sorted.Sort((a, b) => a.Offset.CompareTo(b.Offset));
            var merged = new List<Run>();
            foreach (var r in sorted)
            {
                int last = merged.Count - 1;
                if (last >= 0 && merged[last].Offset + merged[last].Size == r.Offset)
                    merged[last] = new Run { Offset = merged[last].Offset, Size = merged[last].Size + r.Size };
                else merged.Add(new Run { Offset = r.Offset, Size = r.Size });
            }
            return merged.ToArray();
        }

        static int OffsetOf(Type type, string field)
        {
            var f = type.GetField(field, Own) ?? throw new NotSupportedException($"State: {type} has no field {field} in this runtime.");
            return UnsafeUtility.GetFieldOffset(f);
        }

        internal static int SizeOfPlain(Type type)
        {
            if (type.IsEnum) type = Enum.GetUnderlyingType(type);
            switch (System.Type.GetTypeCode(type))
            {
                case TypeCode.Boolean: case TypeCode.Byte: case TypeCode.SByte: return 1;
                case TypeCode.Char: case TypeCode.Int16: case TypeCode.UInt16: return 2;
                case TypeCode.Int32: case TypeCode.UInt32: case TypeCode.Single: return 4;
                case TypeCode.Int64: case TypeCode.UInt64: case TypeCode.Double: return 8;
                default: throw new NotSupportedException("State: unknown plain type " + type);
            }
        }

        static int StrideOf(Type element)
        {
            if (!element.IsValueType) return IntPtr.Size;
            var two = Array.CreateInstance(element, 2);
            return (int)((byte*)Marshal.UnsafeAddrOfPinnedArrayElement(two, 1) - (byte*)Marshal.UnsafeAddrOfPinnedArrayElement(two, 0));
        }

        // Unity's collector never moves an object, so its address can be used as long as it is referenced. SelfTest checks both facts at start.
        internal static byte* AddressOf(object o) => (byte*)UnsafeUtility.As<object, IntPtr>(ref o);

        /// <summary>Where the fields start: a boxed struct keeps them after the object header, an object counts them from its own address.</summary>
        internal static byte* BodyOf(object o, TypeLayout layout) => AddressOf(o) + (layout.Type.IsValueType ? IntPtr.Size * 2 : 0);

        internal static byte* DataOf(Array array) => AddressOf(array) + ArrayHeader;

        internal static object ReadReference(byte* at) => UnsafeUtility.AsRef<Reference>(at).Value;
        internal static void WriteReference(byte* at, object value) => UnsafeUtility.AsRef<Reference>(at).Value = value;

        static int ArrayHeader
        {
            get
            {
                if (_arrayHeader >= 0) return _arrayHeader;
                var probe = new int[4];
                var pin = GCHandle.Alloc(probe, GCHandleType.Pinned);
                _arrayHeader = (int)((byte*)pin.AddrOfPinnedObject() - AddressOf(probe));
                pin.Free();
                return _arrayHeader;
            }
        }

        // ---- Self test ----

        class ProbeBase { protected byte Small = 7; public object Link; }
        sealed class Probe : ProbeBase { public float Number = 1.5f; public Reference Nested; public long Large = 1234567890123L; }

        /// <summary>Checks that this runtime lays objects out as this class expects. Null = fine, else what is wrong: online play must then refuse to start.</summary>
        internal static string SelfTest()
        {
            var probe = new Probe { Link = "link" };
            probe.Nested.Value = probe;
            byte* at = AddressOf(probe);
            foreach (var r in Of(typeof(Probe)).Named)
            {
                if (r.Name == "Small" && at[r.Offset] != 7) return "byte field";
                if (r.Name == "Number" && *(float*)(at + r.Offset) != 1.5f) return "float field";
                if (r.Name == "Large" && *(long*)(at + r.Offset) != 1234567890123L) return "long field";
            }
            foreach (var s in Of(typeof(Probe)).Slots)
            {
                var value = ReadReference(at + s.Offset);
                if (s.Name == "Link" && !ReferenceEquals(value, probe.Link)) return "reference field";
                if (s.Name == "Nested.Value" && !ReferenceEquals(value, probe)) return "nested reference";
            }
            var array = new[] { 3, 5 };
            if (((int*)DataOf(array))[1] != 5) return "array";
            GC.Collect();
            return AddressOf(probe) == at ? null : "the collector moves objects";
        }
    }
}
