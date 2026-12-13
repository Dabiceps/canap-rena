using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Tests
{
    /// <summary>Example of "new effect = one class": nothing else is modified to support it.</summary>
    [Serializable]
    public sealed class CountingTestEffect : IAugmentationEffect
    {
        [NonSerialized] public int Calls;
        [NonSerialized] public EffectContext Last;

        public void Execute(EffectContext context)
        {
            Calls++;
            Last = context;
        }
    }

    public sealed class FakeWorld : IEffectWorld
    {
        public readonly List<SpawnRequest> Spawns = new List<SpawnRequest>();
        public void Spawn(in SpawnRequest request) => Spawns.Add(request);
    }

    public sealed class FakeEvents : IAugmentationEventSink
    {
        public readonly List<AugmentationAcquiredEvent> Acquired = new List<AugmentationAcquiredEvent>();
        public readonly List<AugmentationTriggeredEvent> Triggered = new List<AugmentationTriggeredEvent>();
        public void OnAugmentationAcquired(in AugmentationAcquiredEvent e) => Acquired.Add(e);
        public void OnAugmentationTriggered(in AugmentationTriggeredEvent e) => Triggered.Add(e);
    }

    public static class TestFactory
    {
        public static AugmentationDefinition Augmentation(string id, AugTag tags, params EffectBinding[] bindings)
        {
            var def = ScriptableObject.CreateInstance<AugmentationDefinition>();
            def.name = id;
            def.id = id;
            def.tags = tags;
            def.vfxId = "vfx_" + id;
            def.sfxId = "sfx_" + id;
            def.effects.AddRange(bindings);
            return def;
        }

        public static EffectBinding Bind(TriggerKind trigger, IAugmentationEffect effect, AugTag filter = AugTag.None, float period = 0f)
            => new EffectBinding { trigger = trigger, effect = effect, subjectFilter = filter, period = period };
    }
}
