using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CanapRena.Net.State
{
    /// <summary>
    /// What the state points at without owning it. Assets (every UnityEngine.Object) and catalogue entries never change during a match and
    /// travel by name; local objects (event listeners, probes) belong to one computer and never travel. Everything else is state.
    /// </summary>
    public sealed class StateCatalog
    {
        internal sealed class ByReference : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
        }

        readonly Dictionary<object, string> _names = new Dictionary<object, string>(new ByReference());
        readonly Dictionary<string, object> _byName = new Dictionary<string, object>(StringComparer.Ordinal);
        readonly Dictionary<object, ulong> _hashes = new Dictionary<object, ulong>(new ByReference());
        readonly HashSet<object> _visited = new HashSet<object>(new ByReference());
        readonly HashSet<object> _local = new HashSet<object>(new ByReference());

        /// <summary>A constant shared by every computer, found by its key (asset of the data folder, entry of a coded catalogue).</summary>
        public void AddShared(object constant, string key)
        {
            if (constant == null) return;
            string name = constant.GetType().Name + ":" + key;
            if (_byName.TryGetValue(name, out var other) && !ReferenceEquals(other, constant)) throw new ArgumentException("State catalogue: two entries named " + name);
            _names[constant] = name;
            _byName[name] = constant;
        }

        /// <summary>A data asset with all it holds: other assets, effects, conditions.</summary>
        public void AddAsset(UnityEngine.ScriptableObject asset) => SharedGraph.Visit(asset, _visited, AddShared);

        /// <summary>Every value of the constants, as text: must be the same before and after a match (a test compares).</summary>
        public string Values()
        {
            var text = new System.Text.StringBuilder(1 << 16);
            var seen = new HashSet<object>(new ByReference());
            var assets = new List<UnityEngine.ScriptableObject>();
            foreach (var pair in _byName) if (pair.Value is UnityEngine.ScriptableObject asset) assets.Add(asset);
            foreach (var asset in assets) SharedGraph.Visit(asset, seen, null, text);
            return text.ToString();
        }

        /// <summary>An object of this computer only: neither copied, nor hashed, nor sent.</summary>
        public void AddLocal(object local) { if (local != null) _local.Add(local); }

        internal bool IsLocal(object o) => o is Delegate || _local.Contains(o);
        internal bool IsShared(object o) => o is UnityEngine.Object || _names.ContainsKey(o);

        internal string NameOf(object o)
        {
            if (_names.TryGetValue(o, out var name)) return name;
            name = o.GetType().Name + ":" + (o is UnityEngine.Object u && u != null ? u.name : "?");
            _names[o] = name;
            return name;
        }

        internal bool Knows(object o) => _names.TryGetValue(o, out var name) && _byName.ContainsKey(name);
        internal object Find(string name) => _byName.TryGetValue(name, out var o) ? o : throw new StateException("unknown shared object " + name);

        internal ulong HashOf(object o)
        {
            if (_hashes.TryGetValue(o, out ulong hash)) return hash;
            hash = StateHash.OfText(NameOf(o));
            _hashes[o] = hash;
            return hash;
        }
    }

    /// <summary>The state could not be read, or cannot be handled.</summary>
    public sealed class StateException : Exception { public StateException(string message) : base("State: " + message) { } }
}
