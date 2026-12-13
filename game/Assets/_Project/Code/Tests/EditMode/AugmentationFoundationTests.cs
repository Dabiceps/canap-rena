using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Core.Augmentations;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CanapRena.Tests
{
    public class AugmentationFoundationTests
    {
        static readonly string[] ExampleIds = { "AUG_PROJ_BOUNCE", "AUG_PROJ_TRAIL", "AUG_MELEE_BAT" };
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        AugmentationDefinition Make(string id, AugTag tags, params EffectBinding[] bindings)
        {
            var def = TestFactory.Augmentation(id, tags, bindings);
            _created.Add(def);
            return def;
        }

        // --- Registry ---

        [Test]
        public void Registry_DiscoversTheExampleAssets()
        {
            var registry = AugmentationRegistry.Discover();
            foreach (var id in ExampleIds)
                Assert.IsTrue(registry.TryGet(id, out var def) && def != null, $"{id} not discovered");
        }

        [Test]
        public void Registry_DiscoveredIdsAreUniqueAndValid()
        {
            var registry = AugmentationRegistry.Discover();
            CollectionAssert.IsEmpty(registry.Errors, string.Join("\n", registry.Errors));
            var ids = registry.All.Select(d => d.id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            foreach (var def in registry.All)
            {
                Assert.IsNotNull(def.rarity, $"{def.id}: rarity missing");
                Assert.IsNotNull(def.family, $"{def.id}: family missing");
                foreach (var b in def.effects) Assert.IsNotNull(b.effect, $"{def.id}: empty effect binding");
            }
        }

        [Test]
        public void Registry_RejectsDuplicateIds()
        {
            var registry = AugmentationRegistry.Build(new[] { Make("AUG_X", AugTag.None), Make("AUG_X", AugTag.None) });
            Assert.AreEqual(1, registry.All.Count);
            Assert.AreEqual(1, registry.Errors.Count);
        }

        // --- Stats ---

        [Test]
        public void Stats_ApplyInDefinedOrder_RegardlessOfInsertionOrder()
        {
            var a = new StatSheet();
            a.SetBase("Damage", 10f);
            a.AddModifier("Damage", new StatModifier(StatOp.Multiply, 2f));
            a.AddModifier("Damage", new StatModifier(StatOp.PercentAdd, 0.5f));
            a.AddModifier("Damage", new StatModifier(StatOp.Add, 2f));
            // (10 + 2) * (1 + 0.5) * 2 = 36
            Assert.AreEqual(36f, a.Get("Damage"), 1e-4f);

            var b = new StatSheet();
            b.SetBase("Damage", 10f);
            b.AddModifier("Damage", new StatModifier(StatOp.Add, 2f));
            b.AddModifier("Damage", new StatModifier(StatOp.PercentAdd, 0.5f));
            b.AddModifier("Damage", new StatModifier(StatOp.Multiply, 2f));
            Assert.AreEqual(a.Get("Damage"), b.Get("Damage"));
        }

        [Test]
        public void Stats_ScopedModifierAppliesOnlyToTaggedSubjects()
        {
            var s = new StatSheet();
            s.SetBase("Bounces", 0f);
            s.AddModifier("Bounces", new StatModifier(StatOp.Add, 2f, AugTag.PROJ));
            Assert.AreEqual(2f, s.Get("Bounces", AugTag.PROJ | AugTag.MELEE));
            Assert.AreEqual(0f, s.Get("Bounces", AugTag.MELEE));
        }

        [Test]
        public void ExampleStatAugmentation_LevelsUpWithoutStacking()
        {
            Assert.IsTrue(AugmentationRegistry.Discover().TryGet("AUG_MELEE_BAT", out var bat));
            var stats = new StatSheet();
            stats.SetBase("Knockback", 1f);
            var loadout = new AugmentationLoadout(1, stats);
            loadout.Acquire(bat);
            Assert.AreEqual(1.6f, stats.Get("Knockback", AugTag.MELEE), 1e-4f);
            Assert.AreEqual(1f, stats.Get("Knockback", AugTag.PROJ), 1e-4f);
            loadout.Acquire(bat);
            Assert.AreEqual(1.9f, stats.Get("Knockback", AugTag.MELEE), 1e-4f);
            loadout.Acquire(bat);
            loadout.Acquire(bat); // already max level 3
            Assert.AreEqual(3, loadout.Find(bat).Level);
            Assert.AreEqual(2.2f, stats.Get("Knockback", AugTag.MELEE), 1e-4f);
        }

        // --- Triggers ---

        [Test]
        public void Trigger_CallsBoundEffectOnly()
        {
            var effect = new CountingTestEffect();
            var def = Make("AUG_TEST", AugTag.PROJ, TestFactory.Bind(TriggerKind.OnHit, effect, AugTag.PROJ));
            var events = new FakeEvents();
            var loadout = new AugmentationLoadout(7, new StatSheet(), null, events);
            loadout.Acquire(def);

            loadout.Dispatch(TriggerKind.OnCast, new TriggerArgs { SubjectTags = AugTag.PROJ });
            Assert.AreEqual(0, effect.Calls);
            loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs { SubjectTags = AugTag.MELEE });
            Assert.AreEqual(0, effect.Calls, "subject filter ignored");
            loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs { SubjectTags = AugTag.PROJ, TargetId = 3 });
            Assert.AreEqual(1, effect.Calls);
            Assert.AreEqual(7, effect.Last.OwnerId);
            Assert.AreEqual(3, effect.Last.Args.TargetId);

            Assert.AreEqual(1, events.Triggered.Count);
            Assert.AreEqual("vfx_AUG_TEST", events.Triggered[0].VfxId);
            Assert.AreEqual("sfx_AUG_TEST", events.Triggered[0].SfxId);
            Assert.AreEqual(1, events.Acquired.Count);
        }

        [Test]
        public void Trigger_PeriodicFiresOnFixedSteps()
        {
            var effect = new CountingTestEffect();
            var loadout = new AugmentationLoadout(1, new StatSheet());
            loadout.Acquire(Make("AUG_TICK", AugTag.None, TestFactory.Bind(TriggerKind.Periodic, effect, period: 0.5f)));
            for (int i = 0; i < 10; i++) loadout.Tick(0.125f, default); // 1.25 s
            Assert.AreEqual(2, effect.Calls);
        }

        [Test]
        public void ExampleSpawnAugmentation_RespectsGenerationRule()
        {
            Assert.IsTrue(AugmentationRegistry.Discover().TryGet("AUG_PROJ_TRAIL", out var comet));
            var world = new FakeWorld();
            var loadout = new AugmentationLoadout(2, new StatSheet(), world);
            loadout.Acquire(comet);

            loadout.Dispatch(TriggerKind.OnCast, new TriggerArgs { SubjectTags = AugTag.PROJ, SubjectId = 42, Generation = 0 });
            Assert.AreEqual(1, world.Spawns.Count);
            Assert.AreEqual(OffensiveKind.Zone, world.Spawns[0].Kind);
            Assert.AreEqual(1, world.Spawns[0].Generation);
            Assert.AreEqual(42, world.Spawns[0].FollowSubjectId);
            Assert.AreEqual(6f, world.Spawns[0].Damage, 1e-4f);
            Assert.AreEqual(2f, world.Spawns[0].Duration, 1e-4f);

            loadout.Dispatch(TriggerKind.OnCast, new TriggerArgs { SubjectTags = AugTag.PROJ, Generation = 2 });
            Assert.AreEqual(1, world.Spawns.Count, "g2 subject must not create objects");
        }

        // --- Synergy ---

        [Test]
        public void Synergy_RuleBoostsTaggedCandidates()
        {
            var registry = AugmentationRegistry.Discover();
            Assert.IsTrue(registry.TryGet("AUG_PROJ_BOUNCE", out var bounce));
            Assert.IsTrue(registry.TryGet("AUG_PROJ_TRAIL", out var trail));
            Assert.IsTrue(registry.TryGet("AUG_MELEE_BAT", out var bat));
            var rules = AssetDiscovery.FindAll<SynergyRule>();
            var projRule = rules.Single(r => r.id == "SYN_PROJ");

            var loadout = new AugmentationLoadout(1, new StatSheet());
            float before = OfferWeighting.ComputeWeight(trail, loadout, new[] { projRule });
            loadout.Acquire(bounce);
            Assert.AreEqual(before * projRule.weightMultiplier, OfferWeighting.ComputeWeight(trail, loadout, new[] { projRule }), 1e-4f);
            Assert.AreEqual(bat.rarity.offerWeight, OfferWeighting.ComputeWeight(bat, loadout, new[] { projRule }), 1e-4f);
        }

        // --- Every effect class ---

        static IEnumerable<Type> AllEffectTypes() =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); } })
                .Where(t => typeof(IAugmentationEffect).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract);

        [Test]
        public void EveryEffectClass_IsSerializableAndExecutesSafely()
        {
            var types = AllEffectTypes().ToList();
            Assert.That(types, Has.Member(typeof(StatModifierEffect)));
            Assert.That(types, Has.Member(typeof(SpawnObjectEffect)));
            Assert.That(types, Has.Member(typeof(CountingTestEffect)));

            foreach (var type in types)
            {
                Assert.IsTrue(type.IsSerializable, $"{type.Name} must be [Serializable] for [SerializeReference]");
                Assert.IsFalse(type.IsGenericTypeDefinition, $"{type.Name} must not be generic");
                Assert.IsNotNull(type.GetConstructor(Type.EmptyTypes), $"{type.Name} needs a parameterless constructor");
                var effect = (IAugmentationEffect)Activator.CreateInstance(type);
                var def = Make("AUG_REFLECT_" + type.Name, AugTag.None, TestFactory.Bind(TriggerKind.OnHit, effect));
                var loadout = new AugmentationLoadout(1, new StatSheet(), new FakeWorld(), new FakeEvents());
                loadout.Acquire(def);
                Assert.DoesNotThrow(() => loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs()), type.Name);
                Assert.DoesNotThrow(() => effect.Execute(new EffectContext()), type.Name + " with empty context");
            }
        }
    }
}
