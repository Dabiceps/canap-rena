using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// A player's augmentations. Routes generic triggers to effect bindings: no switch on effect types,
    /// no test on augmentation ids. Iteration is in acquisition order (deterministic).
    /// </summary>
    public sealed class AugmentationLoadout
    {
        readonly List<AugmentationInstance> _instances = new List<AugmentationInstance>();
        readonly EffectContext _context = new EffectContext();
        readonly IAugmentationEventSink _events;

        public int OwnerId { get; }
        public StatSheet Stats { get; }
        public IReadOnlyList<AugmentationInstance> Instances => _instances;

        public AugmentationLoadout(int ownerId, StatSheet stats, IEffectWorld world = null, IAugmentationEventSink events = null)
        {
            OwnerId = ownerId;
            Stats = stats ?? new StatSheet();
            _events = events;
            _context.OwnerId = ownerId;
            _context.OwnerStats = Stats;
            _context.World = world;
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
                _instances.Add(instance);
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

        public bool Remove(AugmentationDefinition definition)
        {
            var instance = Find(definition);
            if (instance == null) return false;
            Stats.RemoveAllFromSource(instance);
            _instances.Remove(instance);
            return true;
        }

        /// <summary>Called by the simulation when a generic trigger happens.</summary>
        public void Dispatch(TriggerKind trigger, in TriggerArgs args)
        {
            for (int i = 0; i < _instances.Count; i++)
                Fire(_instances[i], trigger, args, emitEvent: true);
        }

        /// <summary>Advances Periodic bindings by a fixed simulation step.</summary>
        public void Tick(float deltaTime, in TriggerArgs args)
        {
            for (int i = 0; i < _instances.Count; i++)
            {
                var instance = _instances[i];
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
