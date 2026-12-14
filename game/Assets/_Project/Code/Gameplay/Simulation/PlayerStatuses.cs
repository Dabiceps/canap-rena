using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>One status on a player (burn, frost...). Pure data, generic: no status id is known by the combat code.</summary>
    public struct StatusState
    {
        public string Id;
        public AugTag Tags;
        public int SourceId;
        public float Remaining;
        public int Stacks;
        public float DamagePerSecond;
        public float SlowPerStack;
        public int MaxStacks;
        public float LockDuration;
    }

    /// <summary>The statuses of one player. No allocation after construction (small fixed-capacity list).</summary>
    public sealed class StatusSet
    {
        readonly List<StatusState> _list = new List<StatusState>(8);
        float _eventTimer;
        float _eventDamage;
        int _eventSource = -1;
        AugTag _eventTags;

        public IReadOnlyList<StatusState> All => _list;
        /// <summary>Seconds left of the lock (freeze): the player cannot act or move on its own.</summary>
        public float LockRemaining { get; private set; }
        public bool IsLocked => LockRemaining > 0f;

        /// <summary>Product of (1 - slowPerStack x stacks) over all statuses, 0 when locked.</summary>
        public float SpeedMultiplier
        {
            get
            {
                if (IsLocked) return 0f;
                float m = 1f;
                for (int i = 0; i < _list.Count; i++)
                    m *= Mathf.Max(0f, 1f - _list[i].SlowPerStack * _list[i].Stacks);
                return m;
            }
        }

        public int Find(string id)
        {
            for (int i = 0; i < _list.Count; i++)
                if (string.Equals(_list[i].Id, id, System.StringComparison.Ordinal)) return i;
            return -1;
        }

        public void Clear()
        {
            _list.Clear();
            LockRemaining = 0f;
            _eventTimer = 0f;
            _eventDamage = 0f;
        }

        /// <summary>Applies or refreshes a status: +1 stack up to the cap, duration refreshed. Returns the stacks after the call; lockStarted when the stacks were full.</summary>
        public int Apply(in StatusRequest r, out bool lockStarted)
        {
            lockStarted = false;
            int cap = Mathf.Max(1, r.MaxStacks);
            int at = Find(r.StatusId);
            StatusState s;
            if (at < 0)
            {
                s = new StatusState { Id = r.StatusId, Stacks = 0 };
                _list.Add(s);
                at = _list.Count - 1;
            }
            s = _list[at];
            s.Tags = r.Tags;
            s.SourceId = r.SourceId;
            s.Remaining = r.Duration;
            s.Stacks = Mathf.Min(cap, s.Stacks + 1);
            s.DamagePerSecond = Mathf.Max(s.DamagePerSecond, r.DamagePerSecond);
            s.SlowPerStack = r.SlowPerStack;
            s.MaxStacks = cap;
            s.LockDuration = r.LockDuration;
            int stacks = s.Stacks;
            if (cap > 1 && r.LockDuration > 0f && stacks >= cap)
            {
                LockRemaining = Mathf.Max(LockRemaining, r.LockDuration);
                lockStarted = true;
                _list.RemoveAt(at); // stacks reset: the next freeze needs a full set again
            }
            else _list[at] = s;
            return stacks;
        }

        /// <summary>Advances the timers; returns the damage over time of this step and its last source.</summary>
        public float Advance(float dt, out int sourceId, out AugTag tags)
        {
            LockRemaining = Mathf.Max(0f, LockRemaining - dt);
            float damage = 0f;
            sourceId = -1;
            tags = AugTag.None;
            for (int i = _list.Count - 1; i >= 0; i--)
            {
                var s = _list[i];
                float active = Mathf.Min(dt, s.Remaining);
                if (s.DamagePerSecond > 0f)
                {
                    damage += s.DamagePerSecond * s.Stacks * active;
                    sourceId = s.SourceId;
                    tags = s.Tags;
                }
                s.Remaining -= dt;
                if (s.Remaining <= 0f) _list.RemoveAt(i);
                else _list[i] = s;
            }
            return damage;
        }

        /// <summary>Sums damage over time; true (with the total) once per interval so presentation is not flooded.</summary>
        public bool AccumulateEvent(float damage, int sourceId, AugTag tags, float dt, float interval, out float total, out int source, out AugTag eventTags)
        {
            _eventDamage += damage;
            if (damage > 0f) { _eventSource = sourceId; _eventTags = tags; }
            _eventTimer += dt;
            total = 0f;
            source = _eventSource;
            eventTags = _eventTags;
            if (_eventTimer < interval) return false;
            _eventTimer = 0f;
            total = _eventDamage;
            _eventDamage = 0f;
            return total > 0f;
        }
    }
}
