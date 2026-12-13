using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Phases sorted once: topological order of the before/after links, ties broken by id (ordinal).
    /// Immutable, deterministic. Cycles, empty or duplicate ids, and double defaults are refused.
    /// </summary>
    public sealed class ResolutionOrder
    {
        readonly List<ResolutionPhase> _phases;
        readonly Dictionary<ResolutionPhase, int> _rank;
        readonly Dictionary<StatOp, int> _defaultStatRank = new Dictionary<StatOp, int>();
        readonly int _defaultEffectRank;

        public IReadOnlyList<ResolutionPhase> Phases => _phases;
        public int Count => _phases.Count;

        ResolutionOrder(List<ResolutionPhase> sorted)
        {
            _phases = sorted;
            _rank = new Dictionary<ResolutionPhase, int>(sorted.Count);
            _defaultEffectRank = -1;
            for (int i = 0; i < sorted.Count; i++)
            {
                var p = sorted[i];
                _rank.Add(p, i);
                if (!p.isDefault) continue;
                if (p.domain == PhaseDomain.Stat) _defaultStatRank[p.statOp] = i;
                else _defaultEffectRank = i;
            }
        }

        /// <summary>Rank of a phase in the order, -1 if it is not part of it.</summary>
        public int RankOf(ResolutionPhase phase) => phase != null && _rank.TryGetValue(phase, out int r) ? r : -1;

        /// <summary>Default phase of a stat operation, null if none.</summary>
        public ResolutionPhase DefaultStatPhase(StatOp op) => _defaultStatRank.TryGetValue(op, out int r) ? _phases[r] : null;

        /// <summary>Rank of a modifier: its phase, else the default phase of its op, else Count (applied last).</summary>
        public int StatRank(in StatModifier modifier)
        {
            int r = RankOf(modifier.Phase);
            if (r >= 0) return r;
            return _defaultStatRank.TryGetValue(modifier.Op, out r) ? r : Count;
        }

        /// <summary>Rank of an augmentation's effects on a trigger: phase of its rarity, else of its family, else the default effect phase.</summary>
        public int EffectRank(AugmentationDefinition definition)
        {
            if (definition != null)
            {
                int r = definition.rarity != null ? RankOf(definition.rarity.resolutionPhase) : -1;
                if (r < 0 && definition.family != null) r = RankOf(definition.family.resolutionPhase);
                if (r >= 0) return r;
            }
            return _defaultEffectRank >= 0 ? _defaultEffectRank : 0;
        }

        /// <summary>Throws InvalidOperationException with a readable message if the phases are invalid (cycle...).</summary>
        public static ResolutionOrder Build(IEnumerable<ResolutionPhase> phases)
        {
            if (!TryBuild(phases, out var order, out string error)) throw new InvalidOperationException(error);
            return order;
        }

        public static bool TryBuild(IEnumerable<ResolutionPhase> phases, out ResolutionOrder order, out string error)
        {
            order = null;
            error = null;

            // Closure: phases referenced through before/after are part of the order too.
            var nodes = new List<ResolutionPhase>();
            var index = new Dictionary<ResolutionPhase, int>();
            var stack = new Stack<ResolutionPhase>();
            if (phases != null) foreach (var p in phases) if (p != null) stack.Push(p);
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                if (index.ContainsKey(p)) continue;
                index.Add(p, nodes.Count);
                nodes.Add(p);
                if (p.before != null) foreach (var q in p.before) if (q != null) stack.Push(q);
                if (p.after != null) foreach (var q in p.after) if (q != null) stack.Push(q);
            }

            var ids = new Dictionary<string, ResolutionPhase>(StringComparer.Ordinal);
            var defaults = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in nodes)
            {
                if (string.IsNullOrEmpty(p.id)) { error = $"Resolution phase '{p.name}' has no id."; return false; }
                if (ids.ContainsKey(p.id)) { error = $"Duplicate resolution phase id '{p.id}'."; return false; }
                ids.Add(p.id, p);
                if (!p.isDefault) continue;
                string key = p.domain == PhaseDomain.Stat ? "Stat/" + p.statOp : "Effect";
                if (!defaults.Add(key)) { error = $"Two default resolution phases for {key} ('{p.id}' and another)."; return false; }
            }

            // Edges a -> b: a resolves before b.
            int n = nodes.Count;
            var next = new List<int>[n];
            var prev = new List<int>[n];
            for (int i = 0; i < n; i++) { next[i] = new List<int>(); prev[i] = new List<int>(); }
            for (int i = 0; i < n; i++)
            {
                var p = nodes[i];
                if (p.before != null) foreach (var q in p.before) if (q != null) Link(i, index[q], next, prev);
                if (p.after != null) foreach (var q in p.after) if (q != null) Link(index[q], i, next, prev);
            }

            // Kahn, always taking the smallest ready id: same input = same order.
            var indegree = new int[n];
            for (int i = 0; i < n; i++) indegree[i] = prev[i].Count;
            var ready = new List<int>();
            for (int i = 0; i < n; i++) if (indegree[i] == 0) ready.Add(i);
            var sorted = new List<ResolutionPhase>(n);
            while (ready.Count > 0)
            {
                int best = 0;
                for (int k = 1; k < ready.Count; k++)
                    if (string.CompareOrdinal(nodes[ready[k]].id, nodes[ready[best]].id) < 0) best = k;
                int cur = ready[best];
                ready.RemoveAt(best);
                sorted.Add(nodes[cur]);
                foreach (int m in next[cur]) if (--indegree[m] == 0) ready.Add(m);
            }

            if (sorted.Count < n)
            {
                error = "Cycle in resolution phases: " + DescribeCycle(nodes, prev, indegree)
                        + ". Remove one of these before/after links.";
                return false;
            }

            order = new ResolutionOrder(sorted);
            return true;
        }

        static void Link(int from, int to, List<int>[] next, List<int>[] prev)
        {
            if (next[from].Contains(to)) return;
            next[from].Add(to);
            prev[to].Add(from);
        }

        /// <summary>Walks predecessors among unsorted phases until one repeats: that loop is a cycle.</summary>
        static string DescribeCycle(List<ResolutionPhase> nodes, List<int>[] prev, int[] indegree)
        {
            int start = -1;
            for (int i = 0; i < nodes.Count; i++)
                if (indegree[i] > 0 && (start < 0 || string.CompareOrdinal(nodes[i].id, nodes[start].id) < 0)) start = i;
            var seen = new Dictionary<int, int>();
            var path = new List<int>();
            int cur = start;
            while (!seen.ContainsKey(cur))
            {
                seen.Add(cur, path.Count);
                path.Add(cur);
                int pick = -1;
                foreach (int p in prev[cur])
                    if (indegree[p] > 0 && (pick < 0 || string.CompareOrdinal(nodes[p].id, nodes[pick].id) < 0)) pick = p;
                cur = pick;
            }
            // path holds successive predecessors; the cycle is path[seen[cur]..], read backwards = resolution direction.
            var sb = new StringBuilder();
            for (int k = path.Count - 1; k >= seen[cur]; k--) sb.Append(nodes[path[k]].id).Append(" -> ");
            sb.Append(nodes[path[path.Count - 1]].id);
            return sb.ToString();
        }

        /// <summary>Built-in copy of the default phases, used when no phase asset is found (same ids, same order).</summary>
        public static ResolutionOrder CreateFallback()
        {
            var add = Phase("PHASE_STAT_ADD", PhaseDomain.Stat, StatOp.Add);
            var percent = Phase("PHASE_STAT_PERCENT", PhaseDomain.Stat, StatOp.PercentAdd, add);
            var multiply = Phase("PHASE_STAT_MULTIPLY", PhaseDomain.Stat, StatOp.Multiply, percent);
            var effects = Phase("PHASE_EFFECT_DEFAULT", PhaseDomain.Effect, StatOp.Add);
            return Build(new[] { add, percent, multiply, effects });
        }

        static ResolutionPhase Phase(string id, PhaseDomain domain, StatOp op, ResolutionPhase after = null)
        {
            var p = ScriptableObject.CreateInstance<ResolutionPhase>();
            p.name = id;
            p.id = id;
            p.domain = domain;
            p.statOp = op;
            p.isDefault = true;
            p.hideFlags = HideFlags.HideAndDontSave;
            if (after != null) p.after.Add(after);
            return p;
        }
    }
}
