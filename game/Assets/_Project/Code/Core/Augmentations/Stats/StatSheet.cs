using System;
using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Order of application: (base + sum(Add)) * (1 + sum(PercentAdd)) * product(Multiply).</summary>
    public enum StatOp
    {
        Add = 0,
        PercentAdd = 1,
        Multiply = 2,
    }

    public readonly struct StatModifier
    {
        public readonly StatOp Op;
        public readonly float Value;
        /// <summary>Applies only to subjects carrying all these tags (GDD §4.3 inheritance). None = always.</summary>
        public readonly AugTag Scope;
        public readonly object Source;

        public StatModifier(StatOp op, float value, AugTag scope = AugTag.None, object source = null)
        {
            Op = op;
            Value = value;
            Scope = scope;
            Source = source;
        }
    }

    /// <summary>Generic stats by string id. Nothing is ever added as a field on the player.</summary>
    public sealed class StatSheet
    {
        sealed class Entry
        {
            public float Base;
            public readonly List<StatModifier> Modifiers = new List<StatModifier>();
        }

        readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

        Entry GetOrCreate(string statId)
        {
            if (!_entries.TryGetValue(statId, out var e))
            {
                e = new Entry();
                _entries.Add(statId, e);
            }
            return e;
        }

        public void SetBase(string statId, float value) => GetOrCreate(statId).Base = value;

        public float GetBase(string statId) => _entries.TryGetValue(statId, out var e) ? e.Base : 0f;

        public void AddModifier(string statId, StatModifier modifier) => GetOrCreate(statId).Modifiers.Add(modifier);

        public int RemoveAllFromSource(object source)
        {
            int removed = 0;
            foreach (var e in _entries.Values)
                removed += e.Modifiers.RemoveAll(m => ReferenceEquals(m.Source, source));
            return removed;
        }

        /// <summary>Final value for a subject carrying <paramref name="subjectTags"/>. Deterministic: insertion order, fixed op order.</summary>
        public float Get(string statId, AugTag subjectTags = AugTag.None)
        {
            if (!_entries.TryGetValue(statId, out var e)) return 0f;
            float add = 0f, percent = 0f, mult = 1f;
            var mods = e.Modifiers;
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i];
                if (!subjectTags.HasAll(m.Scope)) continue;
                switch (m.Op)
                {
                    case StatOp.Add: add += m.Value; break;
                    case StatOp.PercentAdd: percent += m.Value; break;
                    case StatOp.Multiply: mult *= m.Value; break;
                }
            }
            return (e.Base + add) * (1f + percent) * mult;
        }
    }
}
