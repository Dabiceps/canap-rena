using System;
using System.Collections.Generic;
using System.Linq;
using CanapRena.Core.Augmentations;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CanapRena.Tests
{
    /// <summary>Records the order in which effects run. Safe with an empty context.</summary>
    [Serializable]
    public sealed class RecordingTestEffect : IAugmentationEffect
    {
        public string label;
        [NonSerialized] public List<string> Log;

        public void Execute(EffectContext context) => Log?.Add(label);
    }

    public class ResolutionOrderTests
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        ResolutionPhase Phase(string id, PhaseDomain domain = PhaseDomain.Stat, StatOp op = StatOp.Add, bool isDefault = false,
            ResolutionPhase[] after = null, ResolutionPhase[] before = null)
        {
            var p = ScriptableObject.CreateInstance<ResolutionPhase>();
            p.name = id;
            p.id = id;
            p.domain = domain;
            p.statOp = op;
            p.isDefault = isDefault;
            if (after != null) p.after.AddRange(after);
            if (before != null) p.before.AddRange(before);
            _created.Add(p);
            return p;
        }

        static List<ResolutionPhase> DefaultAssets() => AssetDiscovery.FindAll<ResolutionPhase>();

        static ResolutionPhase ById(IEnumerable<ResolutionPhase> phases, string id) => phases.Single(p => p.id == id);

        static string[] StatIds(ResolutionOrder order) =>
            order.Phases.Where(p => p.domain == PhaseDomain.Stat).Select(p => p.id).ToArray();

        static StatSheet Sheet(ResolutionOrder order)
        {
            var s = new StatSheet(order);
            s.SetBase("Damage", 10f);
            s.AddModifier("Damage", new StatModifier(StatOp.Multiply, 2f));
            s.AddModifier("Damage", new StatModifier(StatOp.PercentAdd, 0.5f));
            s.AddModifier("Damage", new StatModifier(StatOp.Add, 2f));
            return s;
        }

        [Test]
        public void DefaultOrder_IsUnchanged()
        {
            ResolutionPhaseService.Invalidate();
            var order = ResolutionPhaseService.Current;
            Assert.IsNull(ResolutionPhaseService.LastError, ResolutionPhaseService.LastError);
            Assert.GreaterOrEqual(DefaultAssets().Count, 4, "default phase assets not found");
            CollectionAssert.AreEqual(new[] { "PHASE_STAT_ADD", "PHASE_STAT_PERCENT", "PHASE_STAT_MULTIPLY" }, StatIds(order));
            Assert.AreEqual("PHASE_STAT_ADD", order.DefaultStatPhase(StatOp.Add).id);
            Assert.AreEqual("PHASE_STAT_MULTIPLY", order.DefaultStatPhase(StatOp.Multiply).id);
            // Same result as the former fixed formula: (10 + 2) * (1 + 0.5) * 2.
            Assert.AreEqual(36f, Sheet(order).Get("Damage"), 1e-4f);
            Assert.AreEqual(36f, Sheet(ResolutionOrder.CreateFallback()).Get("Damage"), 1e-4f, "built-in fallback differs from the assets");

            // A modifier naming its phase explicitly resolves like the default of its op.
            var s = new StatSheet(order);
            s.SetBase("Damage", 10f);
            s.AddModifier("Damage", new StatModifier(ById(order.Phases, "PHASE_STAT_MULTIPLY"), 2f));
            s.AddModifier("Damage", new StatModifier(StatOp.Add, 2f));
            s.AddModifier("Damage", new StatModifier(ById(order.Phases, "PHASE_STAT_PERCENT"), 0.5f));
            Assert.AreEqual(36f, s.Get("Damage"), 1e-4f);
        }

        [Test]
        public void InsertingAPhaseBetweenTwo_ChangesTheResult_WithoutCode()
        {
            var assets = DefaultAssets();
            var percent = ById(assets, "PHASE_STAT_PERCENT");
            var multiply = ById(assets, "PHASE_STAT_MULTIPLY");
            // New category: a flat bonus applied after percentages but before multipliers. Data only.
            var lateAdd = Phase("PHASE_STAT_ADD_LATE", PhaseDomain.Stat, StatOp.Add, after: new[] { percent }, before: new[] { multiply });

            var order = ResolutionOrder.Build(assets.Concat(new[] { lateAdd }));
            CollectionAssert.AreEqual(new[] { "PHASE_STAT_ADD", "PHASE_STAT_PERCENT", "PHASE_STAT_ADD_LATE", "PHASE_STAT_MULTIPLY" }, StatIds(order));

            var s = Sheet(order);
            s.AddModifier("Damage", new StatModifier(lateAdd, 3f));
            // ((10 + 2) * 1.5 + 3) * 2 = 42, instead of (10 + 2 + 3) * 1.5 * 2 = 45 as a plain Add.
            Assert.AreEqual(42f, s.Get("Damage"), 1e-4f);

            var plain = Sheet(ResolutionOrder.Build(assets));
            plain.AddModifier("Damage", new StatModifier(StatOp.Add, 3f));
            Assert.AreEqual(45f, plain.Get("Damage"), 1e-4f);
        }

        [Test]
        public void Cycle_IsRefusedWithAClearMessage()
        {
            var a = Phase("PHASE_A");
            var b = Phase("PHASE_B", after: new[] { a });
            var c = Phase("PHASE_C", after: new[] { b });
            a.after.Add(c); // A after C after B after A
            var free = Phase("PHASE_FREE");

            Assert.IsFalse(ResolutionOrder.TryBuild(new[] { a, free }, out var order, out string error));
            Assert.IsNull(order);
            StringAssert.Contains("Cycle", error);
            StringAssert.Contains("PHASE_A", error);
            StringAssert.Contains("PHASE_B", error);
            StringAssert.Contains("PHASE_C", error);
            StringAssert.DoesNotContain("PHASE_FREE", error);
            var ex = Assert.Throws<InvalidOperationException>(() => ResolutionOrder.Build(new[] { b }));
            StringAssert.Contains("Cycle", ex.Message);

            var self = Phase("PHASE_SELF");
            self.before.Add(self);
            Assert.IsFalse(ResolutionOrder.TryBuild(new[] { self }, out _, out error));
            StringAssert.Contains("PHASE_SELF", error);
        }

        [Test]
        public void EffectsOnASameTrigger_RunInPhaseOrder_ThenAcquisitionOrder()
        {
            var normal = Phase("PHASE_EFFECT_DEFAULT", PhaseDomain.Effect, isDefault: true);
            var malusPhase = Phase("PHASE_EFFECT_MALUS", PhaseDomain.Effect, after: new[] { normal });
            var shieldPhase = Phase("PHASE_EFFECT_SHIELD", PhaseDomain.Effect, before: new[] { normal });
            var order = ResolutionOrder.Build(new[] { malusPhase, shieldPhase });

            var malusRarity = ScriptableObject.CreateInstance<RarityDefinition>();
            malusRarity.resolutionPhase = malusPhase;
            var shieldFamily = ScriptableObject.CreateInstance<FamilyDefinition>();
            shieldFamily.resolutionPhase = shieldPhase;
            _created.Add(malusRarity);
            _created.Add(shieldFamily);

            var log = new List<string>();
            AugmentationDefinition Aug(string id, RarityDefinition rarity = null, FamilyDefinition family = null)
            {
                var def = TestFactory.Augmentation(id, AugTag.None,
                    TestFactory.Bind(TriggerKind.OnHit, new RecordingTestEffect { label = id, Log = log }));
                def.rarity = rarity;
                def.family = family;
                _created.Add(def);
                return def;
            }

            var loadout = new AugmentationLoadout(1, new StatSheet(order));
            loadout.Acquire(Aug("MALUS", malusRarity));      // acquired first, runs last
            loadout.Acquire(Aug("FIRST"));
            loadout.Acquire(Aug("SHIELD", null, shieldFamily)); // acquired late, runs first
            loadout.Acquire(Aug("SECOND"));

            loadout.Dispatch(TriggerKind.OnHit, default);
            CollectionAssert.AreEqual(new[] { "SHIELD", "FIRST", "SECOND", "MALUS" }, log);
            Assert.AreEqual("MALUS", loadout.Instances[0].Definition.id, "Instances keeps acquisition order");
        }

        [Test]
        public void Resolution_IsDeterministic()
        {
            var add = Phase("PHASE_X_ADD", op: StatOp.Add, isDefault: true);
            var mul = Phase("PHASE_X_MUL", op: StatOp.Multiply, isDefault: true, after: new[] { add });
            var pct = Phase("PHASE_X_PCT", op: StatOp.PercentAdd, isDefault: true, after: new[] { add });
            var zed = Phase("PHASE_Z_FREE");
            var alpha = Phase("PHASE_A_FREE");

            var first = ResolutionOrder.Build(new[] { zed, mul, pct, alpha, add });
            var second = ResolutionOrder.Build(new[] { pct, alpha, add, zed, mul });
            var ids = first.Phases.Select(p => p.id).ToArray();
            CollectionAssert.AreEqual(ids, second.Phases.Select(p => p.id).ToArray());
            // Ties (no link between them) are broken by id.
            CollectionAssert.AreEqual(new[] { "PHASE_A_FREE", "PHASE_X_ADD", "PHASE_X_MUL", "PHASE_X_PCT", "PHASE_Z_FREE" }, ids);

            var s1 = Sheet(first);
            var s2 = Sheet(second);
            Assert.AreEqual(s1.Get("Damage"), s2.Get("Damage"));
            Assert.AreEqual(s1.Get("Damage"), s1.Get("Damage"));
            // MUL before PCT here (tie broken by id): (10 + 2) * 2 * 1.5 = 36 too, but through another path.
            Assert.AreEqual(36f, s1.Get("Damage"), 1e-4f);
        }
    }
}
