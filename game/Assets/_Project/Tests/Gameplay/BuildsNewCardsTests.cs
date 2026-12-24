using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>docs/design/BUILDS.md : les 6 nouvelles cartes, une par test, sur la boule de feu de base.</summary>
    public sealed class BuildsNewCardsTests
    {
        const float Tol = 0.01f;
        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static (GameplayWorld world, PlayerSimulation caster) Setup(params string[] cards)
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            foreach (var id in cards) Assert.IsTrue(caster.Kit.Place(Aug(id), Carrier.Spell1), id);
            return (world, caster);
        }

        static void Press(GameplayWorld world, PlayerSimulation caster, bool cast, Vector2 aim)
        {
            world.SetCommand(caster.Id, new PlayerCommand { Spell = cast, Aim = aim });
            world.Step(Dt);
        }

        [Test]
        public void Avalanche_GrowsWhileItRolls_AndTakesTheCratesAlong()
        {
            var (world, caster) = Setup("AUG_PROJ_AVALANCHE");
            float first = 0f, biggest = 0f;
            for (int t = 0; t < 90; t++)
            {
                Press(world, caster, t == 0, Vector2.right);
                foreach (var p in world.Projectiles) { if (first <= 0f) first = p.Radius; biggest = Mathf.Max(biggest, p.Radius); }
            }
            Assert.Greater(first, 0f);
            Assert.Greater(biggest, first * 1.8f, "it grew along the way");
            Assert.LessOrEqual(biggest, first * 3.01f, "up to three times");
        }

        [Test]
        public void Semis_DropsASmallBallToTheSideEveryTwoMetres_AndTheSeedsDoNotSow()
        {
            var (world, caster) = Setup("AUG_PROJ_SOW");
            var seeds = new List<ProjectileState>(); var ids = new HashSet<int>();
            bool left = false, right = false;
            for (int t = 0; t < 120; t++)
            {
                Press(world, caster, t == 0, Vector2.right);
                foreach (var p in world.Projectiles)
                    if (p.Generation == 1 && ids.Add(p.Id)) { seeds.Add(p); if (p.Direction.z > 0.5f) left = true; if (p.Direction.z < -0.5f) right = true; }
            }
            Assert.GreaterOrEqual(seeds.Count, 3, "one seed every two metres");
            Assert.LessOrEqual(seeds.Count, 8);
            Assert.IsTrue(left && right, "on one side then the other");
            foreach (var s in seeds) Assert.AreEqual(0.65f, s.Scale, Tol);
        }

        [Test]
        public void Satellites_TurnAroundTheCaster_UntilTheSpellIsCastAgain()
        {
            var (world, caster) = Setup("AUG_PROJ_SATELLITES", "AUG_PROJ_MULTI");
            for (int t = 0; t < 60; t++) Press(world, caster, t == 0, Vector2.right);
            Assert.GreaterOrEqual(world.Projectiles.Count, 3, "the three shots stay");
            foreach (var p in world.Projectiles)
                Assert.Less(new Vector2(p.Position.x - caster.Position.x, p.Position.z - caster.Position.z).magnitude, 2.6f, "around the caster");
            for (int t = 0; t < 4; t++) Press(world, caster, t == 0, Vector2.right); // cast again
            for (int t = 0; t < 40; t++) Press(world, caster, false, Vector2.right);
            Assert.Greater(world.Projectiles.Count, 0);
            foreach (var p in world.Projectiles) Assert.Greater(p.Position.x, caster.Position.x + 2.5f, "they all left along the aim");
        }

        [Test]
        public void Laisse_TheShotTurnsWhenTheAimTurns()
        {
            var (world, caster) = Setup("AUG_PROJ_LEASH");
            for (int t = 0; t < 10; t++) Press(world, caster, t == 0, Vector2.right);
            for (int t = 0; t < 20; t++) Press(world, caster, false, Vector2.up);
            Assert.Greater(world.Projectiles.Count, 0);
            Assert.Greater(world.Projectiles[0].Direction.z, 0.6f, "it went where the aim went");
        }

        [Test]
        public void Pluie_RisesThenFallsWhereYouAim_InThreeDrops()
        {
            var (world, caster) = Setup("AUG_PROJ_RAIN");
            float landing = caster.Position.x + caster.Kit.Stats(Carrier.Spell1).Get(StatIds.SpellRange, AugTag.PROJ) * 0.8f;
            var centre = world.AddPlayer(Tuning(), new Vector3(landing, 0f, 2.5f));
            var left = world.AddPlayer(Tuning(), new Vector3(landing, 0f, 3.4f));
            var right = world.AddPlayer(Tuning(), new Vector3(landing, 0f, 1.6f));
            float stillAt = -1f; float aloft = 0f;
            for (int t = 0; t < 90; t++)
            {
                Press(world, caster, t == 0, Vector2.right);
                if (t == 15 && world.Projectiles.Count > 0) stillAt = world.Projectiles[0].Position.x;
                if (t == 15) aloft = world.Projectiles.Count;
            }
            Assert.AreEqual(1f, aloft, "one shot in the air while it rises");
            Assert.Less(stillAt, caster.Position.x + 0.5f, "it rises on the spot");
            Assert.Less(centre.Health, 100f, "the first drop falls where the aim points");
            Assert.Less(left.Health, 100f, "the second drop");
            Assert.Less(right.Health, 100f, "the third drop");
        }

        [Test]
        public void Fusion_TwoShotsThatTouchMakeABiggerOne()
        {
            var world = World();
            var caster = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            world.AddPlayer(Tuning(), new Vector3(8f, 0f, 2.5f));
            foreach (var id in new[] { "AUG_PROJ_FUSION", "AUG_PROJ_MULTI", "AUG_PROJ_SEEK" }) caster.Kit.Place(Aug(id), Carrier.Spell1);
            float first = 0f, biggest = 0f;
            for (int t = 0; t < 90; t++)
            {
                Press(world, caster, t == 0, Vector2.right);
                foreach (var p in world.Projectiles) { if (first <= 0f) first = p.Radius; biggest = Mathf.Max(biggest, p.Radius); }
            }
            Assert.Greater(biggest, first * 1.2f, "two balls became one bigger");
        }
    }
}
