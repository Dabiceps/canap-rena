using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// docs/design/BUILDS.md : les cartes transforment le sort et s'enchaînent. Cartes lues dans les vrais assets, posées sur le sort 1
    /// (la boule de feu de base), mesures faites sur la simulation.
    /// </summary>
    public sealed class BuildsTests
    {
        const float Tol = 0.01f;
        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static PlayerCommand Cast(int t) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) };

        /// <summary>One caster on the left of an empty floor; the cards are posed on spell 1.</summary>
        static (GameplayWorld world, PlayerSimulation caster) Setup(params string[] cards)
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            foreach (var id in cards) Assert.IsTrue(caster.Kit.Place(Aug(id), Carrier.Spell1), "the card " + id + " takes a place on the spell");
            return (world, caster);
        }

        /// <summary>Casts once and steps; returns the most shots at once and the shots seen (by generation).</summary>
        static int Fly(GameplayWorld world, PlayerSimulation caster, int ticks, out int peak, List<ProjectileState> seen = null)
        {
            peak = 0;
            var ids = new HashSet<int>();
            for (int t = 0; t < ticks; t++)
            {
                world.SetCommand(caster.Id, Cast(t));
                world.Step(Dt);
                peak = Mathf.Max(peak, world.Projectiles.Count);
                foreach (var p in world.Projectiles)
                    if (ids.Add(p.Id)) seen?.Add(p);
            }
            return ids.Count;
        }

        [Test]
        public void Division_BurstsIntoFiveSmallerFireballs_WhereItEnds()
        {
            var (world, caster) = Setup("AUG_PROJ_SPLIT");
            var seen = new List<ProjectileState>();
            Fly(world, caster, 90, out _, seen);
            var children = seen.FindAll(p => p.Generation == 1);
            Assert.AreEqual(5, children.Count, "five real shots at the end of the range");
            float radius = world.Projectiles.Count > 0 ? 0f : 0f;
            foreach (var c in children)
            {
                Assert.AreEqual(0.65f, c.Scale, Tol, "a child is 0.65 of its mother");
                Assert.AreEqual(0.25f * 0.65f, c.Radius, Tol);
                Assert.AreEqual(seen[0].LaunchId, c.LaunchId, "same cast");
                Assert.AreEqual(15f * 0.5f, c.Damage, Tol, "half the damage of the mother");
            }
        }

        [Test]
        public void BigCaliber_OnlyTheMotherIsHuge_TheChildrenStartFromTheSpellRadius()
        {
            var (world, caster) = Setup("AUG_PROJ_BIG", "AUG_PROJ_SPLIT");
            var seen = new List<ProjectileState>();
            Fly(world, caster, 120, out _, seen);
            var mother = seen.Find(p => p.Generation == 0);
            var children = seen.FindAll(p => p.Generation == 1);
            Assert.AreEqual(0.5f, mother.Radius, Tol, "the mother has the doubled radius");
            Assert.AreEqual(5, children.Count);
            foreach (var c in children) Assert.AreEqual(0.25f * 0.65f, c.Radius, Tol, "a child: the radius of the spell times its scale");
        }

        [Test]
        public void ACardActsOncePerLineage_AndTheChainEnds()
        {
            var (world, caster) = Setup("AUG_PROJ_SPLIT", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO");
            var seen = new List<ProjectileState>();
            Fly(world, caster, 400, out int peak, seen);
            Assert.AreEqual(0, world.Projectiles.Count, "every chain ends");
            Assert.LessOrEqual(peak, 40, "40 objects of a cast at most");
            Assert.Greater(seen.Count, 8, "the three cards made something");
            foreach (var p in seen) Assert.GreaterOrEqual(p.Scale, PlayerTuning.MinScale - 1e-3f, "nothing is born under a quarter of the first shot");
        }

        [Test]
        public void ACastNeverTakesMoreThanSixtyFromOnePerson()
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var target = world.AddPlayer(Tuning(), new Vector3(7f, 0f, 2.5f));
            foreach (var id in new[] { "AUG_PROJ_SPLIT", "AUG_PROJ_MULTI", "AUG_PRISM_ECHO", "AUG_PROJ_EXPLODE", "AUG_PROJ_BIG" }) caster.Kit.Place(Aug(id), Carrier.Spell1);
            Fly(world, caster, 500, out _);
            Assert.Greater(100f - target.Health, 0f, "it hit");
            Assert.LessOrEqual(100f - target.Health, 60f + Tol, "at most 60 from one cast");
        }

        [Test]
        public void RicochetAlsoBouncesOffABody()
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var target = world.AddPlayer(Tuning(), new Vector3(5f, 0f, 2.5f));
            caster.Kit.Place(Aug("AUG_PROJ_BOUNCE"), Carrier.Spell1);
            world.SetCommand(caster.Id, Cast(0));
            bool alive = false;
            for (int t = 0; t < 60; t++) { world.Step(Dt); if (t > 30 && world.Projectiles.Count > 0) alive = true; }
            Assert.Less(target.Health, 100f, "it hit");
            Assert.IsTrue(alive, "and it flies on");
        }
    
        static SpellDefinition SpellAsset(string id)
        {
            var spell = System.Array.Find(KitCatalog.Spells(), x => x.id == id);
            Assert.IsNotNull(spell, "missing spell " + id);
            return spell;
        }

        [Test]
        public void Tornado_DivisionMakesSmallerWhirls_WhereItTakesSomeoneOut()
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var target = world.AddPlayer(Tuning(), new Vector3(5f, 0f, 2.5f));
            caster.Kit.SetSpell(0, SpellAsset("SPELL_TORNADO"));
            Assert.IsTrue(caster.Kit.Place(Aug("AUG_PROJ_SPLIT"), Carrier.Spell1));
            int most = 0;
            float smallest = 99f;
            for (int t = 0; t < 600; t++)
            {
                world.SetCommand(caster.Id, Cast(t));
                world.Step(Dt);
                most = Mathf.Max(most, world.Tornadoes.Count);
                foreach (var w in world.Tornadoes) smallest = Mathf.Min(smallest, w.Scale);
            }
            Assert.Greater(most, 1, "the whirl made children");
            Assert.AreEqual(0.65f, smallest, Tol, "a child whirl is 0.65 of its mother");
            Assert.LessOrEqual(most, 40);
        }

        [Test]
        public void Wall_DivisionMakesSmallWalls_WhereItFalls()
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var target = world.AddPlayer(Tuning(), new Vector3(4.2f, 0f, 2.5f));
            caster.Kit.SetSpell(0, SpellAsset("SPELL_WALL"));
            Assert.IsTrue(caster.Kit.Place(Aug("AUG_PROJ_SPLIT"), Carrier.Spell1));
            int most = 0;
            for (int t = 0; t < 300; t++)
            {
                world.SetCommand(caster.Id, new PlayerCommand { Spell = t == 0 || t == 30, Aim = new Vector2(1f, 0f) });
                world.Step(Dt);
                most = Mathf.Max(most, world.Walls.Count);
            }
            Assert.Greater(most, 1, "the wall made children when it fell");
        }
    }
}
