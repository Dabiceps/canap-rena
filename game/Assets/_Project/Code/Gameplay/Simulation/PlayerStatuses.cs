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
        /// <summary>True for the entry that mirrors the lock (freeze): removing it releases the lock.</summary>
        public bool IsLock;
    }

    /// <summary>The statuses of one player. No allocation after construction (small fixed-capacity list).</summary>
    public sealed class StatusSet
    {
        /// <summary>Id of the entry added while a lock lasts, so "frozen" is readable as a status (tags of the freezing status, no damage, no slow).</summary>
        public const string FrozenId = "frozen";
        /// <summary>Seconds after a freeze during which nothing can freeze again, whatever the source (SORTS_V3 §1).</summary>
        public const float RefreezeSeconds = 2.5f;

        /// <summary>Seconds before a new freeze is possible (counted from the start of the last one).</summary>
        public float RefreezeLeft { get; private set; }
        public bool CanFreeze => RefreezeLeft <= 0f;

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
            RefreezeLeft = 0f;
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
            if (cap > 1 && r.LockDuration > 0f && stacks >= cap && !CanFreeze)
            {
                s.Stacks = stacks = cap - 1; // still protected: the last mark waits
                _list[at] = s;
                return stacks;
            }
            if (cap > 1 && r.LockDuration > 0f && stacks >= cap)
            {
                StartLock(r.LockDuration);
                lockStarted = true;
                _list.RemoveAt(at); // stacks reset: the next freeze needs a full set again
                AddFrozenEntry(in r);
            }
            else _list[at] = s;
            return stacks;
        }

        /// <summary>Locks outright (no stacks needed), with the "frozen" entry.</summary>
        public bool Lock(in StatusRequest r)
        {
            if (!CanFreeze) return false;
            StartLock(r.LockDuration);
            AddFrozenEntry(in r);
            return true;
        }

        void StartLock(float seconds)
        {
            LockRemaining = Mathf.Max(LockRemaining, seconds);
            RefreezeLeft = LockRemaining + RefreezeSeconds;
        }

        /// <summary>Adds (or refreshes) the "frozen" entry: same duration as the lock, tags of the freezing status plus FROST, inert otherwise.</summary>
        void AddFrozenEntry(in StatusRequest r)
        {
            int at = Find(FrozenId);
            StatusState f = at >= 0 ? _list[at] : new StatusState { Id = FrozenId, Stacks = 1, MaxStacks = 1 };
            f.Tags = r.Tags | AugTag.FROST;
            f.SourceId = r.SourceId;
            f.Remaining = LockRemaining;
            f.IsLock = true;
            if (at >= 0) _list[at] = f; else _list.Add(f);
        }

        /// <summary>True when a status carries every bit of <paramref name="tag"/> (never for None). No allocation.</summary>
        public bool HasTag(AugTag tag) => FindByTag(tag) >= 0;

        /// <summary>
        /// Index of the first status carrying <paramref name="tag"/>, skipping <paramref name="skipIndex"/>; -1 if none.
        /// With <paramref name="preferLock"/> and a lock running, the "frozen" entry wins over the other matches.
        /// </summary>
        public int FindByTag(AugTag tag, int skipIndex = -1, bool preferLock = false)
        {
            if (tag == AugTag.None) return -1;
            if (preferLock && IsLocked)
                for (int i = 0; i < _list.Count; i++)
                    if (i != skipIndex && _list[i].IsLock && _list[i].Tags.HasAll(tag)) return i;
            for (int i = 0; i < _list.Count; i++)
                if (i != skipIndex && _list[i].Tags.HasAll(tag)) return i;
            return -1;
        }

        /// <summary>Removes the status at <paramref name="index"/>; removing the "frozen" entry releases the lock.</summary>
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _list.Count) return;
            if (_list[index].IsLock) LockRemaining = 0f;
            _list.RemoveAt(index);
        }

        /// <summary>Removes the first status carrying <paramref name="tag"/> (and the lock if it is the "frozen" entry).</summary>
        public bool RemoveByTag(AugTag tag)
        {
            int at = FindByTag(tag);
            if (at < 0) return false;
            RemoveAt(at);
            return true;
        }

        /// <summary>Advances the timers; returns the damage over time of this step and its last source.</summary>
        public float Advance(float dt, out int sourceId, out AugTag tags)
        {
            LockRemaining = Mathf.Max(0f, LockRemaining - dt);
            RefreezeLeft = Mathf.Max(0f, RefreezeLeft - dt);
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
