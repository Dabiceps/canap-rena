using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 3, projectile augmentations read from the real assets: Perforant, Tete chercheuse, Boomerang and the
    /// OnBounce trigger. Defaults: spell 15 damage, 14 m/s, range 10 m; body radius 0.4; dt 0.01.
    /// </summary>
    public sealed class Passe3ProjectilesTests
    {
        const float Tol = 0.01f;
        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static void Give(PlayerSimulation player, string id, int level = 1)
        {
            var definition = Aug(id);
            for (int i = 0; i < level; i++) player.Loadout.Acquire(definition);
        }

        static void Val(string id, string key, int level, float expected)
        {
            Assert.IsTrue(Aug(id).TryGetValue(key, level, out float v), $"{id}: no value '{key}' at level {level}");
            Assert.AreEqual(expected, v, 1e-4f, $"{id} {key} level {level}");
        }

        static PlayerCommand Cast(int t) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) };

        static PlayerCommand ForPlayer(int id, int wanted, PlayerCommand command) => id == wanted ? command : default;

        static GridTerrain WalledArena(string row)
        {
            int w = row.Length, d = 5, n = w * d;
            var kinds = new TerrainCellKind[n];
            var levels = new int[n];
            var heights = new float[n];
            var bounces = new bool[n];
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    if (row[x] == 'w') { kinds[i] = TerrainCellKind.Block; heights[i] = 1f; bounces[i] = true; }
                    else kinds[i] = TerrainCellKind.Floor;
                }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, new bool[n], new sbyte[n], new sbyte[n]);
        }

        // ---- Values against the GDD ----

        [Test]
        public void Values_Pierce()
        {
            Val("AUG_PROJ_PIERCE", "pierce", 1, 1f);
            Val("AUG_PROJ_PIERCE", "pierce", 2, 2f);
            Val("AUG_PROJ_PIERCE", "speedMult", 1, 1.1f);
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_PIERCE");
            Assert.AreEqual(1f, a.Stats.Get(StatIds.Pierce, AugTag.PROJ), Tol);
            Assert.AreEqual(14f * 1.1f, a.Stats.Get(StatIds.SpellSpeed, AugTag.PROJ), Tol, "+10 % speed");
            Assert.AreEqual(0f, a.Stats.Get(StatIds.Pierce, AugTag.MELEE), Tol, "scoped to PROJ");
        }

        [Test]
        public void Values_Seek()
        {
            // BUILDS.md: one level, a sharper turn (90 degrees of cone, 240 degrees per second).
            Val("AUG_PROJ_SEEK", "seekCone", 1, 90f);
            Val("AUG_PROJ_SEEK", "seekTurnRate", 1, 240f);
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_SEEK");
            Assert.AreEqual(90f, a.Stats.Get(StatIds.SeekCone, AugTag.PROJ), Tol);
            Assert.AreEqual(240f, a.Stats.Get(StatIds.SeekTurnRate, AugTag.PROJ), Tol);
        }

        [Test]
        public void Values_Boomerang()
        {
            Val("AUG_PROJ_BOOMERANG", "boomerang", 1, 1f);
            Val("AUG_PROJ_BOOMERANG", "returnDamage", 1, 0.7f);
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOOMERANG");
            Assert.AreEqual(1f, a.Stats.Get(StatIds.BoomerangReturn, AugTag.PROJ), Tol);
            Assert.AreEqual(0.7f, a.Stats.Get(StatIds.BoomerangReturnDamage, AugTag.PROJ), Tol);
        }

        // ---- Pierce ----

        static (GameplayWorld world, PlayerSimulation a, PlayerSimulation[] targets) Line(int pierceLevel, int targetCount)
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var targets = new PlayerSimulation[targetCount];
            for (int i = 0; i < targetCount; i++) targets[i] = world.AddPlayer(Tuning(), new Vector3(4f + 2.5f * i, 0f, 2.5f));
            if (pierceLevel > 0) Give(a, "AUG_PROJ_PIERCE", pierceLevel);
            return (world, a, targets);
        }

        [Test]
        public void Pierce1_PassesTheFirstTarget_HitsTheSecond_NotTheThird()
        {
            var (world, a, t) = Line(1, 3);
            Run(world, 100, (tick, id) => ForPlayer(id, a.Id, Cast(tick)));
            Assert.AreEqual(85f, t[0].Health, Tol, "pierced target is still hurt");
            Assert.AreEqual(85f, t[1].Health, Tol, "the second one stops the shot");
            Assert.AreEqual(100f, t[2].Health, Tol, "the third is spared");
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void WithoutPierce_TheShotStopsOnTheFirstTarget()
        {
            var (world, a, t) = Line(0, 2);
            Run(world, 100, (tick, id) => ForPlayer(id, a.Id, Cast(tick)));
            Assert.AreEqual(85f, t[0].Health, Tol);
            Assert.AreEqual(100f, t[1].Health, Tol);
        }

        [Test]
        public void Pierce2_HitsEachOfThreeTargetsOnce()
        {
            var (world, a, t) = Line(2, 3);
            Run(world, 100, (tick, id) => ForPlayer(id, a.Id, Cast(tick)));
            for (int i = 0; i < 3; i++) Assert.AreEqual(85f, t[i].Health, Tol, "target " + i + " hit exactly once");
        }

        // ---- Seek ----

        static Vector3 FlyDirection(Vector3 targetPosition, int ticks, out PlayerSimulation target, out GameplayWorld worldOut, bool seek = true, int level = 1)
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            target = world.AddPlayer(Tuning(), targetPosition);
            if (seek) Give(a, "AUG_PROJ_SEEK", level);
            var self = a;
            Run(world, ticks, (tick, id) => ForPlayer(id, self.Id, Cast(tick)));
            worldOut = world;
            return world.Projectiles.Count > 0 ? world.Projectiles[0].Direction : Vector3.zero;
        }

        [Test]
        public void Seek_BendsTowardATargetAtFortyDegrees_AndHitsIt()
        {
            var at40 = new Vector3(1.5f + 6f * Mathf.Cos(40f * Mathf.Deg2Rad), 0f, 2.5f + 6f * Mathf.Sin(40f * Mathf.Deg2Rad));
            FlyDirection(at40, 100, out var target, out _, level: 3);
            Assert.AreEqual(85f, target.Health, Tol, "the homing shot connects");
            FlyDirection(at40, 100, out var missed, out _, seek: false);
            Assert.AreEqual(100f, missed.Health, Tol, "the same shot goes straight and misses without the augmentation");
        }

        [Test]
        public void Seek_IgnoresATargetAtNinetyDegrees()
        {
            var at90 = new Vector3(1.5f - 0.7f, 0f, 2.5f + 4f); // 100 degrees: outside the 90 degrees of the cone
            var dir = FlyDirection(at90, 10, out var target, out _);
            Assert.AreEqual(100f, target.Health, Tol);
            Assert.AreEqual(1f, dir.x, 1e-4f, "direction untouched");
            Assert.AreEqual(0f, dir.z, 1e-4f);
        }

        [Test]
        public void Seek_TurnsAtTheConfiguredRate()
        {
            // 240 deg/s * 0.01 s = 2.4 degrees per tick, two ticks at most.
            var at40 = new Vector3(1.5f + 6f * Mathf.Cos(40f * Mathf.Deg2Rad), 0f, 2.5f + 6f * Mathf.Sin(40f * Mathf.Deg2Rad));
            var dir = FlyDirection(at40, 2, out _, out _);
            float angle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
            Assert.Greater(angle, 0.5f, "it did turn");
            Assert.LessOrEqual(angle, 4.8f + 0.05f, "at most 2.4 degrees per tick");
        }

        [Test]
        public void Seek_IsDeterministic()
        {
            var at40 = new Vector3(1.5f + 6f * Mathf.Cos(40f * Mathf.Deg2Rad), 0f, 2.5f + 6f * Mathf.Sin(40f * Mathf.Deg2Rad));
            var d1 = FlyDirection(at40, 25, out var t1, out _);
            var d2 = FlyDirection(at40, 25, out var t2, out _);
            Assert.AreEqual(d1, d2);
            Assert.AreEqual(t1.Health, t2.Health);
        }

        // ---- Boomerang ----

        [Test]
        public void Boomerang_ComesBackToItsOwner_ThenDisappears_WithoutHurtingIt()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOOMERANG");
            bool returning = false;
            for (int t = 0; t < 250; t++)
            {
                world.SetCommand(a.Id, Cast(t));
                world.Step(Dt);
                if (world.Projectiles.Count > 0 && world.Projectiles[0].Returning) returning = true;
            }
            Assert.IsTrue(returning, "turned around at the end of its range");
            Assert.AreEqual(0, world.Projectiles.Count, "gone on arrival");
            Assert.AreEqual(100f, a.Health, Tol);
        }

        [Test]
        public void Boomerang_WithPierce_HitsAgainOnTheWayBack_AtSeventyPercent()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(4.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOOMERANG");
            Give(a, "AUG_PROJ_PIERCE");
            Run(world, 300, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            Assert.AreEqual(100f - 15f - 15f * 0.7f, b.Health, Tol, "15 going out, 10.5 coming back");
            Assert.AreEqual(100f, a.Health, Tol);
        }

        [Test]
        public void Boomerang_DiesWithItsOwner()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 4.5f));
            Give(a, "AUG_PROJ_BOOMERANG");
            for (int t = 0; t < 120; t++)
            {
                world.SetCommand(a.Id, Cast(t));
                world.Step(Dt);
            }
            Assert.AreEqual(1, world.Projectiles.Count, "returning");
            Assert.IsTrue(world.Projectiles[0].Returning);
            world.RemovePlayer(a.Id);
            world.Step(Dt);
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Boomerang_WithoutPierce_VanishesOnItsFirstHit_NoReturnDamage()
        {
            // Fixed behaviour (boss decision J2-3 point 6): a shot that connects on the way out dies there, it does not come back.
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(4.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOOMERANG");
            Run(world, 300, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            Assert.AreEqual(85f, b.Health, Tol, "one hit of 15, nothing on the way back");
            Assert.AreEqual(0, world.Projectiles.Count);
            Assert.AreEqual(100f, a.Health, Tol);
        }

        [Test]
        public void Seek_IgnoresADeadPlayerInTheCone()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var at40 = new Vector3(1.5f + 6f * Mathf.Cos(40f * Mathf.Deg2Rad), 0f, 2.5f + 6f * Mathf.Sin(40f * Mathf.Deg2Rad));
            var dead = world.AddPlayer(Tuning(), at40);
            Give(a, "AUG_PROJ_SEEK", 3);
            world.ApplyHit(null, dead, Hit(-1, 9999f, 0f, Vector3.forward));
            Assert.AreEqual(PlayerLifeState.Dead, dead.State);
            Run(world, 10, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            Assert.AreEqual(1, world.Projectiles.Count);
            Assert.AreEqual(1f, world.Projectiles[0].Direction.x, 1e-4f, "no bending toward a corpse");
            Assert.AreEqual(0f, world.Projectiles[0].Direction.z, 1e-4f);
        }

        [Test]
        public void Seek_NeverTurnsTowardItsOwner()
        {
            // The owner stands inside the cone ahead of the shot (it walked there); with no other player the shot must stay straight.
            var world = World();
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_SEEK", 3);
            var at40 = new Vector3(1.5f + 6f * Mathf.Cos(40f * Mathf.Deg2Rad), 0f, 2.5f + 6f * Mathf.Sin(40f * Mathf.Deg2Rad));
            Run(world, 3, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            a.Teleport(at40);
            Run(world, 7, null);
            Assert.AreEqual(1, world.Projectiles.Count);
            Assert.AreEqual(1f, world.Projectiles[0].Direction.x, 1e-4f);
            Assert.AreEqual(0f, world.Projectiles[0].Direction.z, 1e-4f);
        }

        // ---- OnBounce ----

        [Test]
        public void OnBounce_IsDispatchedOncePerRebound()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Terrain = WalledArena("w000000w");
            var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOUNCE");
            a.Stats.SetBase(StatIds.SpellRange, 30f);
            var listener = Listen(a, TriggerKind.OnBounce);

            Run(world, 250, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(4, sink.Count(GameplayEventKind.ProjectileImpact), "three rebounds then the stop");
            Assert.AreEqual(3, listener.Calls.Count, "one OnBounce per rebound, none for the final stop");
            Assert.AreEqual(15f * 0.9f, listener.Calls[0].args.Amount, Tol, "damage after the falloff");
            Assert.Less(listener.Calls[0].args.Direction.x, 0f, "new direction after hitting the right wall");
            Assert.AreEqual(15f * 0.81f, listener.Calls[1].args.Amount, Tol);
            Assert.AreEqual(15f * 0.729f, listener.Calls[2].args.Amount, Tol);
        }

        [Test]
        public void OnBounce_NotDispatched_WithoutRebound()
        {
            var world = World();
            world.Terrain = WalledArena("0000w000");
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var listener = Listen(a, TriggerKind.OnBounce);
            Run(world, 100, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            Assert.AreEqual(0, listener.Calls.Count);
        }
    }
}
