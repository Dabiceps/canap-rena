using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CanapRena.Net.State
{
    /// <summary>
    /// Everything a data asset holds: other assets, and the plain objects inside (effects, conditions, curves of a card...). They are constants
    /// too, named after the place where they sit, so a new kind of asset or effect needs no line here.
    /// </summary>
    static class SharedGraph
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>Calls found(object, name) for each constant reachable from the asset, itself included, and plain(text) for each plain value.</summary>
        public static void Visit(ScriptableObject asset, HashSet<object> seen, Action<object, string> found, StringBuilder plain = null)
        {
            if (asset == null || !seen.Add(asset)) return;
            found?.Invoke(asset, asset.name);
            Fields(asset, asset.GetType(), asset.name, seen, found, plain);
        }

        static void Fields(object owner, Type type, string path, HashSet<object> seen, Action<object, string> found, StringBuilder plain)
        {
            for (var t = type; t != null && IsOurs(t); t = t.BaseType)
            {
                var fields = t.GetFields(Own);
                Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                foreach (var f in fields) Value(f.GetValue(owner), f.FieldType, path + "." + f.Name, seen, found, plain);
            }
        }

        static void Value(object v, Type slot, string path, HashSet<object> seen, Action<object, string> found, StringBuilder plain)
        {
            if (v == null) { plain?.Append(path).Append("=null\n"); return; }
            var type = v.GetType();
            if (v is ScriptableObject asset) { plain?.Append(path).Append("=>").Append(asset != null ? asset.name : "null").Append('\n'); Visit(asset, seen, found, plain); return; }
            if (v is UnityEngine.Object || v is Delegate) return;
            if (type.IsPrimitive || type.IsEnum || v is string || type.Namespace == "UnityEngine")
            {
                plain?.Append(path).Append('=').Append(v is float x ? x.ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture)).Append('\n');
                return;
            }
            if (!type.IsValueType)
            {
                if (!seen.Add(v)) return;
                found?.Invoke(v, path);
            }
            if (v is IList list)
            {
                plain?.Append(path).Append(".count=").Append(list.Count).Append('\n');
                for (int i = 0; i < list.Count; i++) Value(list[i], null, path + "[" + i + "]", seen, found, plain);
            }
            else if (IsOurs(type)) Fields(v, type, path, seen, found, plain);
        }

        static bool IsOurs(Type t) => t.Assembly.GetName().Name.StartsWith("CanapRena.", StringComparison.Ordinal);
    }
}
