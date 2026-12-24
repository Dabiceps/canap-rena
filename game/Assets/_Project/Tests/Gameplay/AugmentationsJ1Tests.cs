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
    /// The 10 augmentations of J1 (GDD §4.6) read from the real assets: values at level 1 and 2 against the GDD,
    /// then their behaviour in the simulation, then the interactions that matter (inheritance of PROJ effects).
    /// Player defaults: spell 15 damage, 14 m/s, range 10 m, radius 0.25; strike 12 damage; body radius 0.4; dt 0.01.
    /// </summary>
    public sealed class AugmentationsJ1Tests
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

        static GridTerrain Draw(params string[] rows)
        {
            int d = rows.Length, w = rows[0].Length, n = w * d;
            var kinds = new TerrainCellKind[n];
            var levels = new int[n];
            var heights = new float[n];
            var bounces = new bool[n];
            var destructible = new bool[n];
            var riseX = new sbyte[n];
            var riseZ = new sbyte[n];
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    if (rows[z][x] == 'w') { kinds[i] = TerrainCellKind.Block; heights[i] = 1f; bounces[i] = true; }
                    else kinds[i] = TerrainCellKind.Floor;
                }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ);
        }

        static GridTerrain Arena(string row)
        {
            var rows = new string[5];
            for (int i = 0; i < rows.Length; i++) rows[i] = row;
            return Draw(rows);
        }

        static PlayerCommand Cast(int t) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) };

        static PlayerCommand ForPlayer(int id, int wanted, PlayerCommand command) => id == wanted ? command : default;

        static int CountActive(GameplayWorld world)
        {
            int n = 0;
            for (int i = 0; i < world.Zones.Count; i++) if (world.Zones[i].Active) n++;
            return n;
        }

        // ---- Values against the GDD (level 1 and 2) ----

        [Test]
        public void AUG_PROJ_BOUNCE_Values()
        {
            Assert.AreEqual(AugTag.PROJ | AugTag.BOUNCE, Aug("AUG_PROJ_BOUNCE").tags);
            Val("AUG_PROJ_BOUNCE", "bounces", 1, 3f); // BUILDS.md: 3 rebounds, one level
            Val("AUG_PROJ_BOUNCE", "bounces", 2, 3f);
            Val("AUG_PROJ_BOUNCE", "bounceDamageFalloff", 1, 0.1f);
            Val("AUG_PROJ_BOUNCE", "bounceDamageFalloff", 2, 0.1f);
        }

        [Test]
        public void AUG_PROJ_EXPLODE_Values()
        {
            Assert.AreEqual(AugTag.PROJ | AugTag.EXPLO, Aug("AUG_PROJ_EXPLODE").tags);
            Val("AUG_PROJ_EXPLODE", "radius", 1, 2.4f); // BUILDS.md: a big blast, one level
            Val("AUG_PROJ_EXPLODE", "radius", 2, 2.4f);
            Val("AUG_PROJ_EXPLODE", "damage", 1, 16f);
            Val("AUG_PROJ_EXPLODE", "damage", 2, 16f);
        }

        [Test]
        public void AUG_PROJ_TRAIL_Values()
        {
            Val("AUG_PROJ_TRAIL", "duration", 1, 2f);
            Val("AUG_PROJ_TRAIL", "duration", 2, 2f);
            Val("AUG_PROJ_TRAIL", "damage", 1, 6f);
            Val("AUG_PROJ_TRAIL", "damage", 2, 8f);
        }

        [Test]
        public void AUG_PROJ_SPLIT_Values()
        {
            Assert.AreEqual(AugTag.PROJ | AugTag.SPLIT, Aug("AUG_PROJ_SPLIT").tags);
            Val("AUG_PROJ_SPLIT", "count", 1, 5f); // BUILDS.md: Division, five real shots in a ring, half the damage, 0.65 of the size
            Val("AUG_PROJ_SPLIT", "count", 2, 5f);
            Val("AUG_PROJ_SPLIT", "angle", 1, 360f);
            Val("AUG_PROJ_SPLIT", "damageFactor", 1, 0.5f);
            Val("AUG_PROJ_SPLIT", "scale", 1, 0.65f);
        }

        [Test]
        public void AUG_PROJ_MULTI_Values()
        {
            Val("AUG_PROJ_MULTI", "count", 1, 2f);
            Val("AUG_PROJ_MULTI", "count", 2, 2f); // BUILDS.md: Fourche, one level
            Val("AUG_PROJ_MULTI", "angle", 1, 30f);
            Val("AUG_PROJ_MULTI", "angle", 2, 30f);
            Val("AUG_PROJ_MULTI", "damageFactor", 1, 0.7f);
            Val("AUG_PROJ_MULTI", "damageFactor", 2, 0.7f);
        }

        [Test]
        public void AUG_MELEE_WAVE_Values()
        {
            Assert.AreEqual(AugTag.MELEE | AugTag.PROJ, Aug("AUG_MELEE_WAVE").tags);
            Val("AUG_MELEE_WAVE", "range", 1, 5f);
            Val("AUG_MELEE_WAVE", "range", 2, 5f);
            Val("AUG_MELEE_WAVE", "damageFactor", 1, 0.5f);
            Val("AUG_MELEE_WAVE", "damageFactor", 2, 0.65f);
            Val("AUG_MELEE_WAVE", "count", 2, 1f);
        }

        [Test]
        public void AUG_MELEE_BAT_Values()
        {
            Val("AUG_MELEE_BAT", "knockbackMult", 1, 1.6f);
            Val("AUG_MELEE_BAT", "knockbackMult", 2, 1.9f);
        }

        [Test]
        public void AUG_DASH_TRAIL_Values()
        {
            Assert.AreEqual(AugTag.DASH | AugTag.TRAIL, Aug("AUG_DASH_TRAIL").tags);
            Val("AUG_DASH_TRAIL", "duration", 1, 2.5f);
            Val("AUG_DASH_TRAIL", "duration", 2, 2.5f);
            Val("AUG_DASH_TRAIL", "damage", 1, 8f);
            Val("AUG_DASH_TRAIL", "damage", 2, 11f);
        }

        [Test]
        public void AUG_ELEM_FIRE_Values()
        {
            Assert.AreEqual(AugTag.FIRE, Aug("AUG_ELEM_FIRE").tags);
            Val("AUG_ELEM_FIRE", "duration", 1, 3f);
            Val("AUG_ELEM_FIRE", "duration", 2, 3f);
            Val("AUG_ELEM_FIRE", "damagePerSecond", 1, 3f);
            Val("AUG_ELEM_FIRE", "damagePerSecond", 2, 4f);
        }

        [Test]
        public void AUG_ELEM_FROST_Values()
        {
            Assert.AreEqual(AugTag.FROST, Aug("AUG_ELEM_FROST").tags);
            Assert.AreEqual(AugTag.FROST, Aug("AUG_ELEM_FROST").passive, "the mark is the family passive: its numbers are in the tuning");
            var t = Tuning();
            Assert.AreEqual(2f, t.baseFrostSeconds);
            Assert.AreEqual(0.12f, t.baseFrostSlow);
            Assert.AreEqual(3, t.baseFrostStacks);
            Assert.AreEqual(0.8f, t.baseFrostLock);
        }

        // ---- Behaviour ----

        [Test]
        public void Bounce_TheShotComesBack_WithTenPercentLessDamage()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Terrain = Arena("000000w0000000");
            var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOUNCE");

            for (int t = 0; t < 120 && b.Health >= 100f; t++) { world.SetCommand(a.Id, Cast(t)); world.Step(Dt); } // until the first hit: the shot also rebounds off the body (BUILDS.md)

            Assert.AreEqual(100f - 15f * 0.9f, b.Health, Tol, "hit on the way back, -10 % for one rebound");
            Assert.AreEqual(100f, a.Health, "the owner is never hit by its own shot");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.ProjectileImpact), "one ProjectileImpact per rebound");
            Assert.AreEqual(1f, sink.Events.Find(e => e.Kind == GameplayEventKind.ProjectileImpact).Amount);
        }

        [Test]
        public void WithoutBounce_TheSameShotStopsOnTheWall()
        {
            var world = World();
            world.Terrain = Arena("000000w0000000");
            var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));

            Run(world, 120, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(100f, b.Health);
        }

        [Test]
        public void Bounce_IsLimitedByTheNumberOfRebounds()
        {
            // Two walls facing each other, 1 rebound only (never levels up the stat): the shot dies on the second wall.
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Terrain = Arena("w000000w000000");
            var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
            world.AddPlayer(Tuning(), new Vector3(12.5f, 0f, 0.5f));
            Give(a, "AUG_PROJ_BOUNCE");
            a.Stats.SetBase(StatIds.Bounces, -1f); // 2 - 1 = 1 rebound

            Run(world, 200, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(2, sink.Count(GameplayEventKind.ProjectileImpact), "rebound on the first wall, stopped on the second");
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Explode_HurtsTheNeighbours_AtTheImpact()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 0f));
            var c = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 1.5f));
            Give(a, "AUG_PROJ_EXPLODE");

            Run(world, 60, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(100f - 15f - 16f, b.Health, Tol, "direct hit + explosion");
            Assert.AreEqual(100f - 16f, c.Health, Tol, "explosion only (radius 2.4 m + body)");
            Assert.AreEqual(100f, a.Health, "no self damage");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Explosion));
            Assert.AreEqual(2.4f, sink.Events.Find(e => e.Kind == GameplayEventKind.Explosion).Amount, 1e-4f);
        }

        [Test]
        public void Explode_AlsoGoesOffAtTheEndOfTheRange()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var c = world.AddPlayer(Tuning(), new Vector3(10f, 0f, 1.2f));
            Give(a, "AUG_PROJ_EXPLODE");

            Run(world, 100, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(1, sink.Count(GameplayEventKind.Explosion));
            Assert.AreEqual(100f - 16f, c.Health, Tol);
        }

        [Test]
        public void Trail_Projectile_BurnsWhoStandsOnTheRibbon_OncePerTick()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(5f, 0f, 0.8f));
            Give(a, "AUG_PROJ_TRAIL");

            Run(world, 150, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.Less(b.Health, 100f, "the projectile missed (0.8 m aside) but the trail did not");
            Assert.AreEqual(100f, a.Health, "the owner is immune to its own trail");
            Assert.Greater(sink.Count(GameplayEventKind.ZoneStarted), 10, "a segment every 0.5 m");
            int ticks = 0;
            float reported = 0f;
            foreach (var e in sink.Events)
            {
                if (e.Kind != GameplayEventKind.Hit || !e.Tags.HasAll(AugTag.TRAIL)) continue;
                Assert.LessOrEqual(e.Amount, 6f * 0.25f + 1e-3f, "6 damage/s over a 0.25 s event, never doubled by overlapping segments");
                reported += e.Amount;
                ticks++;
            }
            Assert.Greater(ticks, 0);
            Assert.GreaterOrEqual(100f - b.Health, reported - 1e-3f);
            Assert.LessOrEqual(100f - b.Health, reported + 1.5f + 1e-3f, "only the damage since the last grouped event is not reported yet");

            world.ClearProjectiles();
            Assert.AreEqual(0, CountActive(world), "round start clears the zones");
        }

        [Test]
        public void Trail_ZonesExpireAfterTheirDuration()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 30f));
            Give(a, "AUG_PROJ_TRAIL");

            Run(world, 60, (t, id) => ForPlayer(id, a.Id, Cast(t)));
            Assert.Greater(CountActive(world), 0);
            Run(world, 250); // 2 s after the last segment
            Assert.AreEqual(0, CountActive(world));
        }

        [Test]
        public void DashTrail_LaysZonesAlongTheDash_AndBurnsTheOthers()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(2f, 0f, 0.6f));
            Give(a, "AUG_DASH_TRAIL");

            Run(world, 100, (t, id) => ForPlayer(id, a.Id, new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 }));

            Assert.GreaterOrEqual(sink.Count(GameplayEventKind.ZoneStarted), 8, "4 m dash, a segment every 0.5 m");
            int ticks = 0;
            float reported = 0f;
            foreach (var e in sink.Events)
            {
                if (e.Kind != GameplayEventKind.Hit || !e.Tags.HasAll(AugTag.TRAIL | AugTag.DASH)) continue;
                Assert.LessOrEqual(e.Amount, 8f * 0.25f + 1e-3f);
                reported += e.Amount;
                ticks++;
            }
            Assert.Greater(ticks, 0);
            Assert.GreaterOrEqual(100f - b.Health, reported - 1e-3f);
            Assert.LessOrEqual(100f - b.Health, reported + 2f + 1e-3f);
            Assert.AreEqual(100f, a.Health);
        }

        [Test]
        public void Split_ThreeShardsInA60DegreeFan_At40PercentDamage_NotBackIntoTheTarget()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 0f));
            Give(a, "AUG_PROJ_SPLIT");

            int t = 0;
            for (; t < 100 && b.Health >= 100f; t++)
            {
                world.SetCommand(a.Id, Cast(t));
                world.Step(Dt);
            }

            Assert.AreEqual(100f - 15f, b.Health, Tol);
            Assert.AreEqual(5, world.Projectiles.Count, "BUILDS.md: five shots in a ring");
            var angles = new List<float>();
            foreach (var p in world.Projectiles)
            {
                Assert.AreEqual(1, p.Generation);
                Assert.AreEqual(15f * 0.5f, p.Damage, Tol);
                Assert.AreEqual(b.Id, p.IgnoreTargetId);
                angles.Add(Vector3.SignedAngle(Vector3.right, p.Direction, Vector3.up));
            }
            angles.Sort();
            for (int i = 1; i < angles.Count; i++) Assert.AreEqual(72f, angles[i] - angles[i - 1], 0.5f, "evenly spread around the impact");
            Run(world, 10);
            Assert.AreEqual(100f - 15f, b.Health, Tol, "the shards leave from inside the target without hitting it again");
        }

        [Test]
        public void Multi_TwoExtraProjectiles_At15Degrees_70PercentDamage()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 30f));
            Give(a, "AUG_PROJ_MULTI");

            Run(world, 1, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(3, world.Projectiles.Count);
            int centre = 0, fan = 0;
            foreach (var p in world.Projectiles)
            {
                float angle = Mathf.Abs(Vector3.SignedAngle(Vector3.right, p.Direction, Vector3.up));
                if (angle < 0.5f) { centre++; Assert.AreEqual(15f, p.Damage, Tol); Assert.AreEqual(0, p.Generation); }
                else { fan++; Assert.AreEqual(30f, angle, 0.5f); Assert.AreEqual(15f * 0.7f, p.Damage, Tol); Assert.AreEqual(1, p.Generation); }
            }
            Assert.AreEqual(1, centre);
            Assert.AreEqual(2, fan);
        }

        [Test]
        public void Multi_Level2_AddsAThirdExtraProjectile()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 30f));
            Give(a, "AUG_PROJ_MULTI", 2);

            Run(world, 1, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(3, world.Projectiles.Count, "one level only: 1 shot + 2 extra, a second card of the same name adds nothing");
        }

        [Test]
        public void MeleeWave_ThrowsA5mProjectileAtHalfTheStrikeDamage()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(4f, 0f, 0f));
            var far = world.AddPlayer(Tuning(), new Vector3(7f, 0f, 0f));
            Give(a, "AUG_MELEE_WAVE");
            var strike = new PlayerCommand { Aim = new Vector2(1f, 0f) };

            Run(world, 12, (t, id) => ForPlayer(id, a.Id, new PlayerCommand { Strike = t == 0, Aim = strike.Aim }));
            Assert.AreEqual(1, world.Projectiles.Count);
            var wave = world.Projectiles[0];
            Assert.AreEqual(AugTag.MELEE | AugTag.PROJ, wave.Tags);
            Assert.AreEqual(12f * 0.5f, wave.Damage, Tol);

            Run(world, 60);
            Assert.AreEqual(100f - 6f, b.Health, Tol);
            Assert.AreEqual(100f, far.Health, "the wave stops after 5 m");
        }

        [Test]
        public void MeleeWave_Level2_Is65PercentOfTheStrike()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 30f));
            Give(a, "AUG_MELEE_WAVE", 2);

            Run(world, 12, (t, id) => ForPlayer(id, a.Id, new PlayerCommand { Strike = t == 0, Aim = new Vector2(1f, 0f) }));

            Assert.AreEqual(12f * 0.65f, world.Projectiles[0].Damage, Tol);
        }

        [Test]
        public void MeleeBat_MultipliesTheStrikeKnockback()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Give(a, "AUG_MELEE_BAT");
            Assert.AreEqual(7f * 1.6f, a.Stats.Get(StatIds.StrikeKnockback, AugTag.MELEE) * a.Stats.Get(StatIds.Knockback, AugTag.MELEE), Tol);
            Give(a, "AUG_MELEE_BAT");
            Assert.AreEqual(7f * 1.9f, a.Stats.Get(StatIds.StrikeKnockback, AugTag.MELEE) * a.Stats.Get(StatIds.Knockback, AugTag.MELEE), Tol);
            Assert.AreEqual(100f, b.Health);
        }

        [Test]
        public void Fire_BurnsForThreeSeconds_ThenStops()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            Give(a, "AUG_ELEM_FIRE");

            world.ApplyHit(a, b, Hit(a.Id, 10f, 0f, Vector3.right));
            Assert.AreEqual(1, b.Statuses.All.Count);
            Run(world, 100);
            Assert.AreEqual(100f - 10f - 3f, b.Health, 0.1f, "3 damage per second");
            Run(world, 300);
            Assert.AreEqual(100f - 10f - 9f, b.Health, 0.1f, "3 s in total");
            Assert.AreEqual(0, b.Statuses.All.Count);
        }

        [Test]
        public void Fire_AppliesToEveryKindOfDamage_AndBurnCanKill()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 0f));
            Give(a, "AUG_ELEM_FIRE");
            b.ReceiveHit(Hit(a.Id, 96f, 0f, Vector3.right)); // 4 HP left

            Run(world, 60, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(PlayerLifeState.Dead, b.State, "the projectile hit applied the burn, or killed outright");
            Assert.AreEqual(a.Id, sink.Events.Find(e => e.Kind == GameplayEventKind.Death).OtherId);
        }

        [Test]
        public void Fire_Level2_Burns4PerSecond()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            Give(a, "AUG_ELEM_FIRE", 2);

            world.ApplyHit(a, b, Hit(a.Id, 10f, 0f, Vector3.right));
            Run(world, 100);

            Assert.AreEqual(100f - 10f - 4f, b.Health, 0.1f);
        }

        [Test]
        public void Burn_KillCreditGoesToTheSource()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            Give(a, "AUG_ELEM_FIRE");
            world.ApplyHit(a, b, Hit(a.Id, 99f, 0f, Vector3.right)); // 1 HP, burning

            Run(world, 100);

            Assert.AreEqual(PlayerLifeState.Dead, b.State);
            Assert.AreEqual(a.Id, sink.Events.Find(e => e.Kind == GameplayEventKind.Death).OtherId);
        }

        [Test]
        public void Frost_SlowsBy12PercentPerStack_AndFreezesAtThree()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(10f, 0f, 0f));
            Give(a, "AUG_ELEM_FROST");

            world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));
            Assert.AreEqual(0.88f, b.Statuses.SpeedMultiplier, 1e-4f);
            world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));
            Assert.AreEqual(0.76f, b.Statuses.SpeedMultiplier, 1e-4f);
            Assert.IsFalse(b.Statuses.IsLocked);
            world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));
            Assert.IsTrue(b.Statuses.IsLocked, "third stack: frozen");
            Assert.AreEqual(0.8f, b.Statuses.LockRemaining, 1e-4f);
            Assert.AreEqual(1, b.Statuses.All.Count, "stacks reset after the freeze: only the frozen entry is left");
            Assert.AreEqual(StatusSet.FrozenId, b.Statuses.All[0].Id);
        }

        [Test]
        public void Frost_FrozenPlayerCannotMove_ThenMovesAgain()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(10f, 0f, 0f));
            Give(a, "AUG_ELEM_FROST");
            for (int i = 0; i < 3; i++) world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));
            float x = b.Position.x;

            Run(world, 70, (t, id) => ForPlayer(id, b.Id, Move(1f, 0f)));
            Assert.AreEqual(x, b.Position.x, 1e-3f, "frozen for 0.8 s");

            Run(world, 50, (t, id) => ForPlayer(id, b.Id, Move(1f, 0f)));
            Assert.Greater(b.Position.x, x + 0.5f, "free again");
        }

        [Test]
        public void Frost_SlowWearsOffAfterTwoSeconds()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(10f, 0f, 0f));
            Give(a, "AUG_ELEM_FROST");
            world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));

            Run(world, 210);

            Assert.AreEqual(1f, b.Statuses.SpeedMultiplier, 1e-4f);
        }

        [Test]
        public void Statuses_AreClearedOnRespawn()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(10f, 0f, 0f));
            Give(a, "AUG_ELEM_FIRE");
            world.ApplyHit(a, b, Hit(a.Id, 1f, 0f, Vector3.right));

            b.Respawn(Vector3.zero);

            Assert.AreEqual(0, b.Statuses.All.Count);
        }

        // ---- Interactions ----

        [Test]
        public void Interaction_BounceThenSplit_TheShardsInheritTheBounce()
        {
            var world = World();
            world.Terrain = Arena("000000w0000000");
            var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Give(a, "AUG_PROJ_BOUNCE");
            Give(a, "AUG_PROJ_SPLIT");

            int t = 0;
            for (; t < 200 && b.Health >= 100f; t++)
            {
                world.SetCommand(a.Id, Cast(t));
                world.Step(Dt);
            }

            Assert.AreEqual(100f - 13.5f, b.Health, Tol, "rebound first, then the hit");
            // BUILDS.md: the shot rebounds off the body too, so it does not end there: the split fires at its real end.
            Assert.AreEqual(1, world.Projectiles.Count, "one shot flies on, off the body");
            Assert.AreEqual(1, world.Projectiles[0].BouncesLeft, "three rebounds: the wall, the body, one left");
        }

        [Test]
        public void Interaction_SalvoWithExplosion_OneExplosionPerProjectile()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 40f));
            Give(a, "AUG_PROJ_MULTI");
            Give(a, "AUG_PROJ_EXPLODE");

            Run(world, 120, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            Assert.AreEqual(3, sink.Count(GameplayEventKind.Explosion), "base shot + 2 extra");
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Interaction_MeleeWave_InheritsTheBounce()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Terrain = Arena("0000w000000000");
            var a = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 2.5f));
            Give(a, "AUG_MELEE_WAVE");
            Give(a, "AUG_PROJ_BOUNCE");

            for (int t = 0; t < 100 && b.Health >= 100f; t++) { world.SetCommand(a.Id, new PlayerCommand { Strike = t == 0, Aim = new Vector2(1f, 0f) }); world.Step(Dt); }

            Assert.AreEqual(1, sink.Count(GameplayEventKind.ProjectileImpact), "the wave rebounded on the wall");
            Assert.AreEqual(100f - 6f * 0.9f, b.Health, Tol, "hit on the way back with the rebound falloff");
        }

        [Test]
        public void Interaction_SplitShards_DoNotSplitAgain()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), new Vector3(0f, 0f, 40f));
            Give(a, "AUG_PROJ_SPLIT");
            Give(a, "AUG_PROJ_EXPLODE");

            Run(world, 300, (t, id) => ForPlayer(id, a.Id, Cast(t)));

            // The base shot ends at the end of its range and splits in 5 shards (outside the lineage engine: global cards keep the generation rule); each shard explodes, none splits.
            Assert.AreEqual(6, sink.Count(GameplayEventKind.Explosion));
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Determinism_SameScenario_SameResult()
        {
            float Play()
            {
                var world = World();
                world.Terrain = Arena("000000w0000000");
                var a = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 2.5f));
                var b = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
                Give(a, "AUG_PROJ_BOUNCE");
                Give(a, "AUG_PROJ_SPLIT");
                Give(a, "AUG_PROJ_TRAIL");
                Give(a, "AUG_ELEM_FIRE");
                Run(world, 250, (t, id) => ForPlayer(id, a.Id, Cast(t % 40)));
                return b.Health + world.TickCount * 0.001f + world.Projectiles.Count;
            }
            Assert.AreEqual(Play(), Play());
        }
    }
}
