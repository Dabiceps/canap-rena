using System.IO;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 5, lot B: Arc electrique (ChainJumpEffect, SimRandom, ChainJumpResolver) and Catalyseur (two stat modifiers).
    /// Real assets; a recording chain world for the effect, a real GameplayWorld for the resolver.
    /// The stat names are literals ("ReactionPower", "ReactionRadius"): dev A owns StatIds, base 1 is set by the simulation (here by the test).
    /// </summary>
    public sealed class Passe5DataTests
    {
        const float Tol = 1e-3f;
        const string ReactionPower = "ReactionPower";
        const string ReactionRadius = "ReactionRadius";

        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static AugmentationLoadout Own(int ownerId, StatSheet stats, IEffectWorld world, params string[] ids)
        {
            var loadout = new AugmentationLoadout(ownerId, stats, world);
            foreach (var id in ids) loadout.Acquire(Aug(id));
            return loadout;
        }

        static TriggerArgs HitArgs(int targetId, int generation = 0)
            => new TriggerArgs { SubjectTags = AugTag.MELEE, SubjectId = 1, TargetId = targetId, Generation = generation, Position = Vector3.zero, Direction = Vector3.forward, Amount = 6f };

        static StatSheet ReactionSheet()
        {
            var s = new StatSheet();
            s.SetBase(ReactionPower, 1f);
            s.SetBase(ReactionRadius, 1f);
            return s;
        }

        // --- Arc electrique ---

        [Test]
        public void Shock_OnHit_AppliesShockStatusToTarget_3s_OneStack_NoDamage()
        {
            var world = new RecordingChainWorld();
            Own(0, new StatSheet(), world, "AUG_ELEM_SHOCK").Dispatch(TriggerKind.OnHit, HitArgs(1));
            Assert.AreEqual(1, world.Statuses.Count);
            var s = world.Statuses[0];
            Assert.AreEqual("shock", s.StatusId);
            Assert.AreEqual(AugTag.SHOCK, s.Tags);
            Assert.AreEqual(0, s.SourceId);
            Assert.AreEqual(1, s.TargetId);
            Assert.AreEqual(3f, s.Duration, Tol);
            Assert.AreEqual(1, s.MaxStacks);
            Assert.AreEqual(0f, s.DamagePerSecond, Tol);
            Assert.AreEqual(0f, s.SlowPerStack, Tol);
            Assert.AreEqual(0f, s.LockDuration, Tol);
        }

        [Test]
        public void Shock_RollTrue_ChainsTwoTargets_4m_5Damage_GenerationPlusOne_WithShockStatus()
        {
            var world = new RecordingChainWorld { RollResult = true };
            Own(2, new StatSheet(), world, "AUG_ELEM_SHOCK").Dispatch(TriggerKind.OnHit, HitArgs(1, 1));
            Assert.AreEqual(1, world.Chains.Count);
            var c = world.Chains[0];
            Assert.AreEqual(2, c.OwnerId);
            Assert.AreEqual(1, c.FromTargetId);
            Assert.AreEqual(2, c.MaxTargets);
            Assert.AreEqual(4f, c.Radius, Tol);
            Assert.AreEqual(5f, c.Damage, Tol);
            Assert.AreEqual(AugTag.SHOCK, c.Tags);
            Assert.AreEqual(2, c.Generation);
            Assert.AreEqual("shock", c.Status.StatusId);
            Assert.AreEqual(3f, c.Status.Duration, Tol);
            Assert.AreEqual(2, c.Status.SourceId);
        }

        [Test]
        public void Shock_RollFalse_NoChain_ButTheHitTargetIsStillShocked()
        {
            var world = new RecordingChainWorld { RollResult = false };
            Own(0, new StatSheet(), world, "AUG_ELEM_SHOCK").Dispatch(TriggerKind.OnHit, HitArgs(1));
            Assert.AreEqual(0, world.Chains.Count);
            Assert.AreEqual(1, world.Statuses.Count);
            Assert.AreEqual(1, world.Rolls.Count);
        }

        [Test]
        public void Shock_ChanceIs25_35_45_PerLevel()
        {
            float[] expected = { 0.25f, 0.35f, 0.45f };
            for (int level = 1; level <= 3; level++)
            {
                var world = new RecordingChainWorld();
                var ids = new string[level];
                for (int i = 0; i < level; i++) ids[i] = "AUG_ELEM_SHOCK";
                Own(0, new StatSheet(), world, ids).Dispatch(TriggerKind.OnHit, HitArgs(1));
                Assert.AreEqual(1, world.Rolls.Count, "level " + level);
                Assert.AreEqual(expected[level - 1], world.Rolls[0], Tol, "level " + level);
            }
        }

        [Test]
        public void Shock_OtherTriggers_DoNothing()
        {
            var world = new RecordingChainWorld { RollResult = true };
            var loadout = Own(0, new StatSheet(), world, "AUG_ELEM_SHOCK");
            foreach (var trigger in new[] { TriggerKind.OnCast, TriggerKind.OnHurt, TriggerKind.OnKill, TriggerKind.OnImpact })
                loadout.Dispatch(trigger, HitArgs(1));
            Assert.AreEqual(0, world.Statuses.Count);
            Assert.AreEqual(0, world.Chains.Count);
            Assert.AreEqual(0, world.Rolls.Count);
        }

        [Test]
        public void Shock_NoTarget_OrSelfTarget_DoesNothing()
        {
            var world = new RecordingChainWorld { RollResult = true };
            var loadout = Own(3, new StatSheet(), world, "AUG_ELEM_SHOCK");
            loadout.Dispatch(TriggerKind.OnHit, HitArgs(-1));
            loadout.Dispatch(TriggerKind.OnHit, HitArgs(3));
            Assert.AreEqual(0, world.Statuses.Count);
            Assert.AreEqual(0, world.Chains.Count);
        }

        [Test]
        public void Shock_TwoPlayers_DoNotMixTheirCalls()
        {
            var world = new RecordingChainWorld { RollResult = true };
            var a = Own(0, new StatSheet(), world, "AUG_ELEM_SHOCK");
            var b = Own(1, new StatSheet(), world, "AUG_ELEM_SHOCK", "AUG_ELEM_SHOCK");
            a.Dispatch(TriggerKind.OnHit, HitArgs(2));
            b.Dispatch(TriggerKind.OnHit, HitArgs(3));
            Assert.AreEqual(2, world.Chains.Count);
            Assert.AreEqual(0, world.Chains[0].OwnerId);
            Assert.AreEqual(2, world.Chains[0].FromTargetId);
            Assert.AreEqual(1, world.Chains[1].OwnerId);
            Assert.AreEqual(3, world.Chains[1].FromTargetId);
            Assert.AreEqual(0.25f, world.Rolls[0], Tol);
            Assert.AreEqual(0.35f, world.Rolls[1], Tol);
        }

        // --- Catalyseur ---

        [Test]
        public void Catalyst_GivesReactionPower1_5_AndRadius1_3()
        {
            var sheet = ReactionSheet();
            Own(0, sheet, new RecordingChainWorld(), "AUG_ELEM_CATALYST");
            Assert.AreEqual(1.5f, sheet.Get(ReactionPower), Tol);
            Assert.AreEqual(1.3f, sheet.Get(ReactionRadius), Tol);
        }

        [Test]
        public void Catalyst_NotAcquired_LeavesStatsAtOne_AndPlayersDoNotShare()
        {
            var with = ReactionSheet();
            var without = ReactionSheet();
            Own(0, with, new RecordingChainWorld(), "AUG_ELEM_CATALYST");
            Own(1, without, new RecordingChainWorld(), "AUG_ELEM_SHOCK");
            Assert.AreEqual(1f, without.Get(ReactionPower), Tol);
            Assert.AreEqual(1f, without.Get(ReactionRadius), Tol);
            Assert.AreEqual(1.5f, with.Get(ReactionPower), Tol);
        }

        // --- SimRandom ---

        [Test]
        public void SimRandom_SameSeed_SameSequence_InRange()
        {
            var a = new SimRandom(1234u);
            var b = new SimRandom(1234u);
            for (int i = 0; i < 1000; i++)
            {
                float x = a.NextFloat();
                Assert.AreEqual(x, b.NextFloat());
                Assert.GreaterOrEqual(x, 0f);
                Assert.Less(x, 1f);
            }
        }

        [Test]
        public void SimRandom_DifferentSeeds_Differ_AndSeedZeroIsValid()
        {
            var a = new SimRandom(1u);
            var b = new SimRandom(2u);
            Assert.AreNotEqual(a.NextFloat(), b.NextFloat());
            var zero = new SimRandom(0u);
            var again = new SimRandom(0u);
            for (int i = 0; i < 50; i++)
            {
                float z = zero.NextFloat();
                Assert.AreEqual(again.NextFloat(), z);
                Assert.Greater(z, 0f);
            }
            Assert.Greater(new SimRandom(1u).NextFloat(), 0.01f, "the first draw of a small seed is not degenerate");
            var unset = default(SimRandom);
            Assert.Greater(unset.NextFloat(), 0f);
        }

        // --- ChainJumpResolver (real GameplayWorld) ---

        static GameplayWorld World(out PlayerTuning tuning)
        {
            tuning = GameplayTestFactory.Tuning();
            return GameplayTestFactory.World();
        }

        static StatusRequest Shock(int source) => new StatusRequest { SourceId = source, TargetId = -1, StatusId = "shock", Tags = AugTag.SHOCK, Duration = 3f, MaxStacks = 1 };

        [Test]
        public void Resolver_PicksTwoNearest_NotOwnerNorOrigin_ExcludesOutOfRadius()
        {
            var world = World(out var t);
            var owner = world.AddPlayer(t, new Vector3(-10f, 0f, 0f));
            var origin = world.AddPlayer(t, Vector3.zero);
            var far = world.AddPlayer(t, new Vector3(3.5f, 0f, 0f));
            var near = world.AddPlayer(t, new Vector3(1f, 0f, 0f));
            var mid = world.AddPlayer(t, new Vector3(0f, 0f, 2f));
            var outside = world.AddPlayer(t, new Vector3(4.5f, 0f, 0f));
            float hp = near.Health;

            int hits = ChainJumpResolver.Resolve(world, owner.Id, origin.Id, 2, 4f, 5f, AugTag.SHOCK, 1, Shock(owner.Id));

            Assert.AreEqual(2, hits);
            Assert.AreEqual(hp - 5f, near.Health, Tol);
            Assert.AreEqual(hp - 5f, mid.Health, Tol);
            Assert.AreEqual(hp, far.Health, Tol, "third in order");
            Assert.AreEqual(hp, outside.Health, Tol, "out of radius");
            Assert.AreEqual(hp, origin.Health, Tol, "origin is not hit again");
            Assert.AreEqual(hp, owner.Health, Tol, "never the owner");
            Assert.GreaterOrEqual(near.Statuses.Find("shock"), 0);
            Assert.GreaterOrEqual(mid.Statuses.Find("shock"), 0);
            Assert.AreEqual(-1, far.Statuses.Find("shock"));
            Assert.AreEqual(-1, origin.Statuses.Find("shock"));
        }

        [Test]
        public void Resolver_EqualDistances_BreakTiesByLowerId_AndIsStable()
        {
            var world = World(out var t);
            var owner = world.AddPlayer(t, new Vector3(-10f, 0f, 0f));
            var origin = world.AddPlayer(t, Vector3.zero);
            var left = world.AddPlayer(t, new Vector3(-2f, 0f, 0f));
            var right = world.AddPlayer(t, new Vector3(2f, 0f, 0f));
            var up = world.AddPlayer(t, new Vector3(0f, 0f, 2f));
            for (int run = 0; run < 3; run++)
            {
                float hl = left.Health, hr = right.Health, hu = up.Health;
                Assert.AreEqual(1, ChainJumpResolver.Resolve(world, owner.Id, origin.Id, 1, 4f, 1f, AugTag.SHOCK, 1, default));
                Assert.AreEqual(hl - 1f, left.Health, Tol, "lowest id of the tie");
                Assert.AreEqual(hr, right.Health, Tol);
                Assert.AreEqual(hu, up.Health, Tol);
            }
        }

        [Test]
        public void Resolver_NoOnHitNoOnHurt_CreditsOwner_NoStatusWhenIdEmpty()
        {
            var world = World(out var t);
            var owner = world.AddPlayer(t, new Vector3(-10f, 0f, 0f));
            var origin = world.AddPlayer(t, Vector3.zero);
            var victim = world.AddPlayer(t, new Vector3(1f, 0f, 0f));
            var onHit = GameplayTestFactory.Listen(owner, TriggerKind.OnHit);
            var onHurt = GameplayTestFactory.Listen(victim, TriggerKind.OnHurt);

            Assert.AreEqual(1, ChainJumpResolver.Resolve(world, owner.Id, origin.Id, 2, 4f, 5f, AugTag.SHOCK, 1, default));

            Assert.AreEqual(0, onHit.Calls.Count);
            Assert.AreEqual(0, onHurt.Calls.Count);
            Assert.AreEqual(owner.Id, victim.LastAttackerId);
            Assert.AreEqual(-1, victim.Statuses.Find("shock"));
        }

        [Test]
        public void Resolver_SkipsDeadAndInvalidInputs()
        {
            var world = World(out var t);
            var owner = world.AddPlayer(t, new Vector3(-10f, 0f, 0f));
            var origin = world.AddPlayer(t, Vector3.zero);
            var victim = world.AddPlayer(t, new Vector3(1f, 0f, 0f));
            Assert.AreEqual(0, ChainJumpResolver.Resolve(world, owner.Id, origin.Id, 0, 4f, 5f, AugTag.SHOCK, 1, default));
            Assert.AreEqual(0, ChainJumpResolver.Resolve(world, owner.Id, origin.Id, 2, 0f, 5f, AugTag.SHOCK, 1, default));
            Assert.AreEqual(0, ChainJumpResolver.Resolve(world, owner.Id, 99, 2, 4f, 5f, AugTag.SHOCK, 1, default));
            Assert.AreEqual(0, ChainJumpResolver.Resolve(null, owner.Id, origin.Id, 2, 4f, 5f, AugTag.SHOCK, 1, default));
            Assert.AreEqual(victim.MaxHealth, victim.Health, Tol);
        }

        [Test]
        public void World_ImplementsChain_ThroughIChainWorld_WhenDevAAddedIt()
        {
            // Documents the contract: GameplayWorld implements IChainWorld (added by dev A). Skipped until then.
            var world = World(out _);
            var chain = (object)world as IChainWorld;
            if (chain == null) Assert.Inconclusive("GameplayWorld does not implement IChainWorld yet (dev A)");
            Assert.IsFalse(chain.Roll(0f));
            Assert.IsTrue(chain.Roll(1f));
        }

        // --- Assets ---

        static readonly (string id, string rarity, AugTag tags)[] Assets =
        {
            ("AUG_ELEM_SHOCK", "RAR_SILVER", AugTag.SHOCK),
            ("AUG_ELEM_CATALYST", "RAR_GOLD", AugTag.FIRE | AugTag.FROST | AugTag.SHOCK),
        };

        [Test]
        public void Assets_LoadWithRarityTagsAndTexts()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Texts/fr.json"));
            foreach (var (id, rarity, tags) in Assets)
            {
                var a = Aug(id);
                Assert.AreEqual(rarity, a.rarity.id, id);
                Assert.IsNotNull(a.family, id);
                Assert.IsNotEmpty(a.effects, id);
                Assert.AreEqual(tags, a.tags, id);
                Assert.AreEqual(id + ".name", a.nameKey);
                Assert.AreEqual(id + ".desc", a.descKey);
                StringAssert.Contains("\"" + a.nameKey + "\"", json, id + " name");
                StringAssert.Contains("\"" + a.descKey + "\"", json, id + " desc");
            }
        }

        [Test]
        public void Shock_HasStatusAndChainEffects_OnOnHitOnly_Max3Levels()
        {
            var a = Aug("AUG_ELEM_SHOCK");
            Assert.AreEqual(3, a.maxLevel);
            Assert.AreEqual(2, a.effects.Count);
            foreach (var b in a.effects) Assert.AreEqual(TriggerKind.OnHit, b.trigger);
            Assert.IsInstanceOf<ApplyStatusEffect>(a.effects[0].effect);
            Assert.IsInstanceOf<ChainJumpEffect>(a.effects[1].effect);
        }
    }
}
