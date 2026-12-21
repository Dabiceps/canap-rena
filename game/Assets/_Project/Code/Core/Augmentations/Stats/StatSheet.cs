using System;
using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>How a phase combines its modifiers with the running value. The ORDER is data: see ResolutionPhase.</summary>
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
        /// <summary>Phase in which the modifier resolves. Null = default phase of <see cref="Op"/>.</summary>
        public readonly ResolutionPhase Phase;

        public StatModifier(StatOp op, float value, AugTag scope = AugTag.None, object source = null)
        {
            Op = op;
            Value = value;
            Scope = scope;
            Source = source;
            Phase = null;
        }

        /// <summary>Modifier resolved in <paramref name="phase"/>, combined with the phase's statOp.</summary>
        public StatModifier(ResolutionPhase phase, float value, AugTag scope = AugTag.None, object source = null)
        {
            Op = phase != null ? phase.statOp : StatOp.Add;
            Value = value;
            Scope = scope;
            Source = source;
            Phase = phase;
        }
    }

    /// <summary>Generic stats by string id. Nothing is ever added as a field on the player.</summary>
    public sealed class StatSheet
    {
        sealed class Entry
        {
            public float Base;
            public bool HasBase;
            public readonly List<StatModifier> Modifiers = new List<StatModifier>();
        }

        readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly ResolutionOrder _order;

        /// <param name="order">Resolution order; null = the project's order (ResolutionPhaseService.Current).</param>
        public StatSheet(ResolutionOrder order = null) => _order = order;

        readonly StatSheet _parent;

        /// <summary>A sheet laid over another one (a carrier over its player): same modifiers, its own bases where set.</summary>
        public StatSheet(StatSheet parent)
        {
            _parent = parent;
            _order = parent._order;
        }

        Entry Find(string statId) => _entries.TryGetValue(statId, out var e) ? e : null;

        public ResolutionOrder Order => _order ?? ResolutionPhaseService.Current;

        Entry GetOrCreate(string statId)
        {
            if (!_entries.TryGetValue(statId, out var e))
            {
                e = new Entry();
                _entries.Add(statId, e);
            }
            return e;
        }

        public void SetBase(string statId, float value)
        {
            var e = GetOrCreate(statId);
            e.Base = value;
            e.HasBase = true;
        }

        public float GetBase(string statId)
        {
            var e = Find(statId);
            if (e != null && (e.HasBase || _parent == null)) return e.Base;
            return _parent != null ? _parent.GetBase(statId) : 0f;
        }

        public void AddModifier(string statId, StatModifier modifier) => GetOrCreate(statId).Modifiers.Add(modifier);

        public int RemoveAllFromSource(object source)
        {
            int removed = 0;
            foreach (var e in _entries.Values)
                removed += e.Modifiers.RemoveAll(m => ReferenceEquals(m.Source, source));
            return removed;
        }

        /// <summary>
        /// Final value for a subject carrying <paramref name="subjectTags"/>. Phases are applied in the
        /// resolution order; inside a phase: v = (v + sum Add) * (1 + sum PercentAdd) * product Multiply.
        /// Deterministic: fixed phase order, insertion order inside a phase.
        /// </summary>
        public float Get(string statId, AugTag subjectTags = AugTag.None)
        {
            var own = Find(statId);
            var inherited = _parent?.Find(statId);
            if (own == null && inherited == null) return 0f;
            var order = Order;
            var mods = own?.Modifiers;
            var parentMods = inherited?.Modifiers;
            int parentCount = parentMods?.Count ?? 0, count = parentCount + (mods?.Count ?? 0);
            float value = GetBase(statId);
            // Rank Count = modifiers whose phase and op have no place in the order: applied last.
            for (int rank = 0; rank <= order.Count; rank++)
            {
                float add = 0f, percent = 0f, mult = 1f;
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    var m = i < parentCount ? parentMods[i] : mods[i - parentCount];
                    if (!subjectTags.HasAll(m.Scope) || order.StatRank(in m) != rank) continue;
                    any = true;
                    switch (m.Op)
                    {
                        case StatOp.Add: add += m.Value; break;
                        case StatOp.PercentAdd: percent += m.Value; break;
                        case StatOp.Multiply: mult *= m.Value; break;
                    }
                }
                if (any) value = (value + add) * (1f + percent) * mult;
            }
            return value;
        }
    }
}
