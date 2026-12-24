using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// A player's augmentations. Routes generic triggers to effect bindings: no switch on effect types,
    /// no test on augmentation ids. On a same trigger, augmentations run in the resolution order of their
    /// category (rarity, else family: a ResolutionPhase asset); acquisition order breaks ties (deterministic).
    /// </summary>
    public sealed class AugmentationLoadout
    {
        readonly List<AugmentationInstance> _instances = new List<AugmentationInstance>();
        readonly List<AugmentationInstance> _dispatchOrder = new List<AugmentationInstance>();
        readonly EffectContext _context = new EffectContext();
        readonly IAugmentationEventSink _events;
        readonly bool _tracksLineage;

        public int OwnerId { get; }
        public StatSheet Stats { get; }
        public IReadOnlyList<AugmentationInstance> Instances => _instances;

        /// <param name="tracksLineage">True for the cards of a carrier: each one gets a bit of the lineage of what it makes (BUILDS.md).</param>
        public AugmentationLoadout(int ownerId, StatSheet stats, IEffectWorld world = null, IAugmentationEventSink events = null, bool tracksLineage = false)
        {
            _tracksLineage = tracksLineage;
            OwnerId = ownerId;
            Stats = stats ?? new StatSheet();
            _events = events;
            _context.OwnerId = ownerId;
            _context.OwnerStats = Stats;
            _context.World = world;
        }

        /// <summary>The lowest bit of the 64 that no card of this loadout uses (0 when all are taken: that card is then not tracked).</summary>
        ulong FreeBit()
        {
            ulong used = 0;
            for (int i = 0; i < _instances.Count; i++) used |= _instances[i].Bit;
            for (int b = 0; b < 64; b++) if ((used & (1UL << b)) == 0) return 1UL << b;
            return 0;
        }

        public AugmentationInstance Find(AugmentationDefinition definition)
        {
            for (int i = 0; i < _instances.Count; i++)
                if (_instances[i].Definition == definition) return _instances[i];
            return null;
        }

        public bool Owns(AugmentationDefinition definition) => Find(definition) != null;

        public int CountWithAnyTag(AugTag tags)
        {
            int n = 0;
            for (int i = 0; i < _instances.Count; i++)
                if (_instances[i].Definition.tags.HasAny(tags)) n++;
            return n;
        }

        /// <summary>Adds the augmentation, or levels it up if already owned (GDD §4.4). Reapplies its Passive effects.</summary>
        public AugmentationInstance Acquire(AugmentationDefinition definition)
        {
            var instance = Find(definition);
            if (instance == null)
            {
                instance = new AugmentationInstance(definition);
                if (_tracksLineage) instance.Bit = FreeBit();
                _instances.Add(instance);
                RebuildDispatchOrder();
            }
            else if (!instance.IsMaxLevel)
            {
                instance.Level++;
            }
            Stats.RemoveAllFromSource(instance);
            Fire(instance, TriggerKind.Passive, default, emitEvent: false);
            _events?.OnAugmentationAcquired(new AugmentationAcquiredEvent(OwnerId, definition.id, instance.Level, definition.iconId));
            return instance;
        }

        /// <summary>
        /// Acquires a temporary augmentation (anti-snowball malus): removed by <see cref="EndRound"/> after
        /// <paramref name="rounds"/> finished rounds, or at once when the owner does not win a round.
        /// </summary>
        public AugmentationInstance AcquireTemporary(AugmentationDefinition definition, int rounds)
        {
            var instance = Acquire(definition);
            if (rounds > 0) instance.RoundsLeft = rounds;
            return instance;
        }

        /// <summary>
        /// A round just finished: temporary instances lose one round and are removed when none is left, or at once when
        /// <paramref name="wonRound"/> is false. Removed definitions are appended to <paramref name="expired"/> (may be null).
        /// </summary>
        public int EndRound(bool wonRound, List<AugmentationDefinition> expired = null)
        {
            int removed = 0;
            for (int i = _instances.Count - 1; i >= 0; i--)
            {
                var instance = _instances[i];
                if (!instance.IsTemporary) continue;
                instance.RoundsLeft--;
                if (wonRound && instance.RoundsLeft > 0) continue;
                expired?.Add(instance.Definition);
                Remove(instance.Definition);
                removed++;
            }
            return removed;
        }

        public bool Remove(AugmentationDefinition definition)
        {
            var instance = Find(definition);
            if (instance == null) return false;
            Stats.RemoveAllFromSource(instance);
            _instances.Remove(instance);
            RebuildDispatchOrder();
            return true;
        }

        /// <summary>Called by the simulation when a generic trigger happens.</summary>
        public void Dispatch(TriggerKind trigger, in TriggerArgs args)
        {
            for (int i = 0; i < _dispatchOrder.Count; i++)
                Fire(_dispatchOrder[i], trigger, args, emitEvent: true);
        }

        /// <summary>Advances Periodic bindings by a fixed simulation step.</summary>
        public void Tick(float deltaTime, in TriggerArgs args)
        {
            for (int i = 0; i < _dispatchOrder.Count; i++)
            {
                var instance = _dispatchOrder[i];
                var effects = instance.Definition.effects;
                for (int b = 0; b < effects.Count; b++)
                {
                    var binding = effects[b];
                    if (binding.trigger != TriggerKind.Periodic || binding.period <= 0f) continue;
                    instance.PeriodicTimers[b] += deltaTime;
                    while (instance.PeriodicTimers[b] >= binding.period)
                    {
                        instance.PeriodicTimers[b] -= binding.period;
                        Execute(instance, binding, TriggerKind.Periodic, args, emitEvent: true);
                    }
                }
            }
        }

        /// <summary>Augmentations in dispatch order: phase of their category, then acquisition.</summary>
        public IReadOnlyList<AugmentationInstance> DispatchOrder => _dispatchOrder;

        /// <summary>Stable insertion sort by effect phase rank; acquisition order breaks ties.</summary>
        void RebuildDispatchOrder()
        {
            var order = Stats.Order;
            _dispatchOrder.Clear();
            for (int i = 0; i < _instances.Count; i++)
            {
                var instance = _instances[i];
                int rank = order.EffectRank(instance.Definition);
                int at = _dispatchOrder.Count;
                while (at > 0 && order.EffectRank(_dispatchOrder[at - 1].Definition) > rank) at--;
                _dispatchOrder.Insert(at, instance);
            }
        }

        void Fire(AugmentationInstance instance, TriggerKind trigger, in TriggerArgs args, bool emitEvent)
        {
            var effects = instance.Definition.effects;
            for (int b = 0; b < effects.Count; b++)
            {
                var binding = effects[b];
                if (binding.trigger != trigger || trigger == TriggerKind.Periodic) continue;
                Execute(instance, binding, trigger, args, emitEvent);
            }
        }

        void Execute(AugmentationInstance instance, EffectBinding binding, TriggerKind trigger, in TriggerArgs args, bool emitEvent)
        {
            if (binding.effect == null || !args.SubjectTags.HasAll(binding.subjectFilter)) return;
            _context.Source = instance;
            _context.Trigger = trigger;
            _context.Args = args;
            binding.effect.Execute(_context);
            _context.Source = null;
            if (emitEvent && _events != null)
            {
                var def = instance.Definition;
                _events.OnAugmentationTriggered(new AugmentationTriggeredEvent(OwnerId, def.id, trigger, def.vfxId, def.sfxId, args.Position));
            }
        }
    }
}
