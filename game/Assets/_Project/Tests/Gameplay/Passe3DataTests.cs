using System.Collections.Generic;
using System.IO;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 3, lot données (dev B): Turbo, Gros cœur, Grand arc, Gros calibre, Titan, Œil du cyclone, Feu d'artifice,
    /// Flipper, Comète de feu. Real assets, a StatSheet and a fake world: no simulation. Each test checks a number.
    /// Base stats are those of PlayerTuning (move 6, health 100, arc 120, range 1.6, spell 15 / 14 m/s / radius 0.25).
    /// </summary>
    public sealed class Passe3DataTests
    {
        const float Tol = 1e-3f;
        const TriggerKind OnBounce = (TriggerKind)9;

        sealed class FakeWorld : IEffectWorld, IStatusWorld
        {
            public readonly List<SpawnRequest> Spawns = new List<SpawnRequest>();
            public readonly List<StatusRequest> Statuses = new List<StatusRequest>();
            public void Spawn(in SpawnRequest request) => Spawns.Add(request);
            public void ApplyStatus(in StatusRequest request) => Statuses.Add(request);
        }

        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static StatSheet Sheet()
        {
            var s = new StatSheet();
            s.SetBase(StatIds.MoveSpeed, 6f);
            s.SetBase(StatIds.MaxHealth, 100f);
            s.SetBase(StatIds.StrikeArc, 120f);
            s.SetBase(StatIds.StrikeRange, 1.6f);
            s.SetBase(StatIds.SpellDamage, 15f);
            s.SetBase(StatIds.SpellSpeed, 14f);
            s.SetBase(StatIds.SpellRadius, 0.25f);
            s.SetBase(StatIds.KnockbackTaken, 1f);
            s.SetBase(StatIds.Bounces, 0f);
            return s;
        }

        static AugmentationLoadout Own(StatSheet stats, FakeWorld world, params string[] ids)
        {
            var loadout = new AugmentationLoadout(3, stats, world);
            foreach (var id in ids) loadout.Acquire(Aug(id));
            return loadout;
        }

        // ---- Stat augmentations ----

        [Test]
        public void Turbo_MoveSpeed_Level1And2()
        {
            var stats = Sheet();
            var loadout = Own(stats, null, "AUG_STAT_TURBO");
            Assert.AreEqual(6f * 1.12f, stats.Get(StatIds.MoveSpeed), Tol);
            loadout.Acquire(Aug("AUG_STAT_TURBO"));
            Assert.AreEqual(6f * 1.18f, stats.Get(StatIds.MoveSpeed), Tol);
        }

        [Test]
        public void Heart_MaxHealth_Level1And2_NoSizePromised()
        {
            var stats = Sheet();
            var loadout = Own(stats, null, "AUG_DEF_HEART");
            Assert.AreEqual(125f, stats.Get(StatIds.MaxHealth), Tol);
            loadout.Acquire(Aug("AUG_DEF_HEART"));
            Assert.AreEqual(140f, stats.Get(StatIds.MaxHealth), Tol);
        }

        [Test]
        public void GrandArc_ArcAndRange_OnlyForMelee()
        {
            var stats = Sheet();
            var loadout = Own(stats, null, "AUG_MELEE_ARC");
            Assert.AreEqual(200f, stats.Get(StatIds.StrikeArc, AugTag.MELEE), Tol);
            Assert.AreEqual(1.6f * 1.3f, stats.Get(StatIds.StrikeRange, AugTag.MELEE), Tol);
            Assert.AreEqual(120f, stats.Get(StatIds.StrikeArc, AugTag.PROJ), Tol, "scoped to MELEE");
            loadout.Acquire(Aug("AUG_MELEE_ARC"));
            Assert.AreEqual(200f, stats.Get(StatIds.StrikeArc, AugTag.MELEE), Tol, "the arc does not grow with levels");
            Assert.AreEqual(1.6f * 1.45f, stats.Get(StatIds.StrikeRange, AugTag.MELEE), Tol);
        }

        [Test]
        public void GrosCalibre_RadiusDamageSpeed_ForProjectilesOnly()
        {
            var stats = Sheet();
            var loadout = Own(stats, null, "AUG_PROJ_BIG");
            Assert.AreEqual(0.25f * 2f, stats.Get(StatIds.SpellRadius, AugTag.PROJ), Tol, "twice as big (BUILDS.md)");
            Assert.AreEqual(15f * 1.25f, stats.Get(StatIds.SpellDamage, AugTag.PROJ), Tol);
            Assert.AreEqual(14f * 0.7f, stats.Get(StatIds.SpellSpeed, AugTag.PROJ), Tol, "and slower");
            Assert.AreEqual(15f, stats.Get(StatIds.SpellDamage, AugTag.MELEE), Tol);
            loadout.Acquire(Aug("AUG_PROJ_BIG"));
            Assert.AreEqual(15f * 1.25f, stats.Get(StatIds.SpellDamage, AugTag.PROJ), Tol, "one level");
            Assert.AreEqual(0.25f * 2f, stats.Get(StatIds.SpellRadius, AugTag.PROJ), Tol, "size does not grow with levels");
        }

        [Test]
        public void Titan_HealthKnockbackSpeed()
        {
            var stats = Sheet();
            var loadout = Own(stats, null, "AUG_PRISM_TITAN");
            Assert.AreEqual(150f, stats.Get(StatIds.MaxHealth), Tol);
            Assert.AreEqual(0.6f, stats.Get(StatIds.KnockbackTaken), Tol);
            Assert.AreEqual(6f * 0.88f, stats.Get(StatIds.MoveSpeed), Tol);
            loadout.Acquire(Aug("AUG_PRISM_TITAN"));
            Assert.AreEqual(1, loadout.Find(Aug("AUG_PRISM_TITAN")).Level, "no level");
            Assert.AreEqual(150f, stats.Get(StatIds.MaxHealth), Tol);
        }

        // ---- Spawners ----

        [Test]
        public void Nova_EveryFourSeconds_EightBaseSpellsEvery45Degrees()
        {
            var world = new FakeWorld();
            var stats = Sheet();
            var loadout = Own(stats, world, "AUG_PRISM_NOVA");
            var args = new TriggerArgs { SubjectId = 3, TargetId = -1, Position = new Vector3(2f, 0f, 1f), Direction = Vector3.right };
            loadout.Tick(3.9f, args);
            Assert.AreEqual(0, world.Spawns.Count);
            loadout.Tick(0.2f, args);
            Assert.AreEqual(8, world.Spawns.Count);
            var angles = new HashSet<int>();
            foreach (var s in world.Spawns)
            {
                Assert.AreEqual(OffensiveKind.Projectile, s.Kind);
                Assert.AreEqual(1, s.Generation);
                Assert.AreEqual(15f, s.Damage, Tol, "a base spell");
                Assert.AreEqual(3, s.OwnerId);
                Assert.AreEqual(args.Position, s.Position);
                angles.Add(Mathf.RoundToInt(Mathf.Repeat(Vector3.SignedAngle(Vector3.right, s.Direction, Vector3.up), 360f)) % 360);
            }
            Assert.AreEqual(8, angles.Count, "8 distinct directions");
            foreach (int a in angles) Assert.AreEqual(0, a % 45);
            loadout.Tick(4f, args);
            Assert.AreEqual(16, world.Spawns.Count, "fires again 4 s later");
        }

        [Test]
        public void Nova_UsesCurrentSpellDamage_BigCalibreIncluded()
        {
            var world = new FakeWorld();
            var stats = Sheet();
            var loadout = Own(stats, world, "AUG_PRISM_NOVA", "AUG_PROJ_BIG");
            loadout.Tick(4f, new TriggerArgs { Direction = Vector3.forward });
            Assert.AreEqual(8, world.Spawns.Count);
            Assert.AreEqual(15f * 1.25f, world.Spawns[0].Damage, Tol);
        }

        [Test]
        public void Firework_OnKill_EightProjectilesFromTheVictim()
        {
            var world = new FakeWorld();
            var loadout = Own(Sheet(), world, "AUG_KILL_FIREWORK");
            var at = new Vector3(-4f, 0f, 2f);
            loadout.Dispatch(TriggerKind.OnKill, new TriggerArgs { SubjectId = 9, TargetId = 9, Position = at, Direction = Vector3.forward });
            Assert.AreEqual(8, world.Spawns.Count);
            foreach (var s in world.Spawns)
            {
                Assert.AreEqual(at, s.Position);
                Assert.AreEqual(1, s.Generation);
                Assert.AreEqual(15f, s.Damage, Tol);
                Assert.AreEqual(3, s.OwnerId, "the killer's projectiles");
            }
            loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs { Position = at, Direction = Vector3.forward });
            Assert.AreEqual(8, world.Spawns.Count, "only on a kill");
        }

        [Test]
        public void RingOffset_EvenlySpread_NoDuplicateAtTheSeam()
        {
            Assert.AreEqual(0f, SpawnProjectilesEffect.RingOffset(0, 8, 360f), Tol);
            Assert.AreEqual(45f, SpawnProjectilesEffect.RingOffset(1, 8, 360f), Tol);
            Assert.AreEqual(315f, SpawnProjectilesEffect.RingOffset(7, 8, 360f), Tol);
        }

        // ---- Fusions ----

        [Test]
        public void Pinball_BounceExplodesAt60Percent_AndAddsOneBounce()
        {
            var world = new FakeWorld();
            var stats = Sheet();
            var loadout = Own(stats, world, "AUG_PROJ_BOUNCE", "AUG_PROJ_EXPLODE");
            Assert.AreEqual(3f, stats.Get(StatIds.Bounces, AugTag.PROJ), Tol);
            loadout.Acquire(Aug("FUS_PINBALL"));
            Assert.AreEqual(4f, stats.Get(StatIds.Bounces, AugTag.PROJ), Tol, "Ricochet 3 + 1");
            Assert.IsTrue(loadout.Owns(Aug("AUG_PROJ_BOUNCE")) && loadout.Owns(Aug("AUG_PROJ_EXPLODE")), "parents stay");

            var args = new TriggerArgs { SubjectTags = AugTag.PROJ, SubjectId = 5, Generation = 0, Amount = 20f, Position = new Vector3(1f, 0f, 1f), Direction = Vector3.right };
            loadout.Dispatch(OnBounce, args);
            Assert.AreEqual(1, world.Spawns.Count);
            var e = world.Spawns[0];
            Assert.AreEqual(OffensiveKind.Explosion, e.Kind);
            Assert.AreEqual(12f, e.Damage, Tol);
            Assert.AreEqual(1.5f, e.Radius, Tol);
            Assert.AreEqual(1, e.Generation);
            Assert.AreEqual(args.Position, e.Position);
        }

        [Test]
        public void Inferno_TrailHitBurnsDouble_OtherHitsDoNot()
        {
            var world = new FakeWorld();
            var loadout = Own(Sheet(), world, "AUG_PROJ_TRAIL", "AUG_ELEM_FIRE", "FUS_INFERNO");
            loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs { SubjectTags = AugTag.PROJ, TargetId = 1, Amount = 10f });
            Assert.AreEqual(1, world.Statuses.Count, "only Brasier: not a trail");
            Assert.AreEqual(3f, world.Statuses[0].DamagePerSecond, Tol);
            world.Statuses.Clear();
            loadout.Dispatch(TriggerKind.OnHit, new TriggerArgs { SubjectTags = AugTag.TRAIL, TargetId = 1, Amount = 6f });
            Assert.AreEqual(2, world.Statuses.Count);
            float max = 0f;
            foreach (var s in world.Statuses) { Assert.AreEqual("burn", s.StatusId); max = Mathf.Max(max, s.DamagePerSecond); }
            Assert.AreEqual(6f, max, Tol, "x2 of Brasier level 1 (the status keeps the highest dps)");
            Assert.AreEqual(3f, world.Statuses[1].Duration, Tol);
        }

        [Test]
        public void Fusions_OnlyOfferedWithBothParents()
        {
            Check("FUS_PINBALL", "AUG_PROJ_BOUNCE", "AUG_PROJ_EXPLODE");
            Check("FUS_INFERNO", "AUG_PROJ_TRAIL", "AUG_ELEM_FIRE");
        }

        static void Check(string fusionId, string a, string b)
        {
            var fusion = Aug(fusionId);
            Assert.AreEqual("RAR_FUSION", fusion.rarity.id);
            Assert.AreEqual(2, fusion.fusionParents.Count);
            Assert.Contains(Aug(a), fusion.fusionParents);
            Assert.Contains(Aug(b), fusion.fusionParents);
            var loadout = new AugmentationLoadout(0, new StatSheet());
            Assert.AreEqual(0f, OfferWeighting.ComputeWeight(fusion, loadout, null), "no parent");
            loadout.Acquire(Aug(a));
            Assert.AreEqual(0f, OfferWeighting.ComputeWeight(fusion, loadout, null), "one parent");
            loadout.Acquire(Aug(b));
            Assert.AreEqual(fusion.rarity.offerWeight, OfferWeighting.ComputeWeight(fusion, loadout, null), Tol);
        }

        // ---- Assets and texts ----

        static readonly (string id, string rarity)[] Assets =
        {
            ("AUG_STAT_TURBO", "RAR_SILVER"), ("AUG_DEF_HEART", "RAR_SILVER"), ("AUG_MELEE_ARC", "RAR_SILVER"),
            ("AUG_PROJ_BIG", "RAR_SILVER"), ("AUG_PRISM_TITAN", "RAR_PRISMATIC"), ("AUG_PRISM_NOVA", "RAR_PRISMATIC"),
            ("AUG_KILL_FIREWORK", "RAR_GOLD"), ("FUS_PINBALL", "RAR_FUSION"), ("FUS_INFERNO", "RAR_FUSION"),
        };

        [Test]
        public void Assets_LoadWithTheirRarity_AndTheirTextsExistInFrJson()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Texts/fr.json"));
            foreach (var (id, rarity) in Assets)
            {
                var a = Aug(id);
                Assert.AreEqual(rarity, a.rarity.id, id);
                Assert.IsNotNull(a.family, id);
                Assert.IsNotEmpty(a.effects, id);
                StringAssert.Contains("\"" + a.nameKey + "\"", json, id + " name");
                StringAssert.Contains("\"" + a.descKey + "\"", json, id + " desc");
            }
        }

        [Test]
        public void TextsOfThePassAreAllPresent()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Texts/fr.json"));
            string[] ids =
            {
                "AUG_PROJ_PIERCE", "AUG_PROJ_SEEK", "AUG_PROJ_BOOMERANG", "AUG_PROJ_BIG", "AUG_MELEE_ARC", "AUG_MELEE_THIRD",
                "AUG_DASH_IMPACT", "AUG_DEF_HEART", "AUG_DEF_VAMP", "AUG_DEF_THORNS", "AUG_STAT_TURBO", "AUG_KILL_FIREWORK",
                "AUG_PRISM_ECHO", "AUG_PRISM_TITAN", "AUG_PRISM_NOVA", "FUS_PINBALL", "FUS_INFERNO",
            };
            foreach (var id in ids)
            {
                StringAssert.Contains("\"" + id + ".name\"", json);
                StringAssert.Contains("\"" + id + ".desc\"", json);
            }
        }
    }
}
