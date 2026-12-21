using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The eight augmentations and two fusions of the content batch: real assets, real simulation, one value each.</summary>
    public sealed class ContentAugmentationsTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const float Tol = 1e-2f;

        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static PlayerSimulation Add(GameplayWorld world, float x, float z, params string[] ids)
        {
            var player = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(x, 0f, z));
            foreach (var id in ids) player.Loadout.Acquire(Aug(id));
            return player;
        }

        static void Seconds(GameplayWorld world, float seconds, System.Func<int, int, PlayerCommand> command = null)
            => GameplayTestFactory.Run(world, Mathf.RoundToInt(seconds / Dt), command);

        static PlayerCommand Dash(float x, float y) => new PlayerCommand { Move = new Vector2(x, y), Dash = true };

        /// <summary>Player 0 dashes along +Z on the first tick.</summary>
        static void DashOnce(GameplayWorld world)
            => GameplayTestFactory.Run(world, 1, (t, p) => p == 0 ? Dash(0f, 1f) : default);

        static GridTerrain Lane(string row)
        {
            const int width = 3;
            int depth = row.Length;
            var kinds = new TerrainCellKind[width * depth];
            var heights = new float[width * depth];
            for (int z = 0; z < depth; z++)
                for (int x = 0; x < width; x++)
                {
                    int i = z * width + x;
                    kinds[i] = row[z] == 'C' ? TerrainCellKind.Block : row[z] == '0' ? TerrainCellKind.Floor : TerrainCellKind.Void;
                    heights[i] = row[z] == 'C' ? 1f : 0f;
                }
            return new GridTerrain(width, depth, kinds, new int[width * depth], heights);
        }

        [Test]
        public void Satellites_HurtOnContact_6Damage()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            var a = Add(world, 0f, 0f, "AUG_PROJ_ORBIT");
            var b = Add(world, 0f, 1.5f);
            Assert.AreEqual(2, world.OrbCount(a));
            float before = b.Health;
            for (int t = 0; t < 200 && b.Health >= before; t++) world.Step(Dt);
            Assert.AreEqual(before - 6f, b.Health, Tol);
        }

        [Test]
        public void Reflect_StrikeSendsTheProjectileBack()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            var a = Add(world, 0f, 0f, "AUG_MELEE_REFLECT");
            var b = Add(world, 0f, 5f);
            float before = b.Health;
            world.Spawn(new SpawnRequest
            {
                OwnerId = b.Id, Kind = OffensiveKind.Projectile, Tags = AugTag.PROJ, Position = new Vector3(0f, 0f, 3f),
                Direction = Vector3.back, Damage = a.Stats.Get(StatIds.SpellDamage, AugTag.PROJ),
            });
            bool struck = false;
            for (int t = 0; t < 200; t++)
            {
                bool press = !struck && world.Projectiles.Count > 0 && world.Projectiles[0].Position.z < 2.2f;
                struck |= press;
                world.SetCommand(0, new PlayerCommand { Aim = new Vector2(0f, 1f), Strike = press });
                world.Step(Dt);
            }
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Reflect));
            Assert.AreEqual(a.Tuning.maxHealth, a.Health, Tol, "the reflected shot never hits the striker");
            Assert.Less(b.Health, before);
        }

        [Test]
        public void DoubleDash_TwoChargesAtLevel1_ThenWaits()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            var a = Add(world, 0f, 0f, "AUG_DASH_DOUBLE");
            Assert.AreEqual(2, a.DashChargesLeft);
            DashOnce(world);
            Seconds(world, 0.4f);
            Assert.AreEqual(1, a.DashChargesLeft);
            DashOnce(world);
            Seconds(world, 0.4f);
            DashOnce(world);
            Assert.AreEqual(2, sink.Count(GameplayEventKind.Dash));
            Assert.AreEqual(0, a.DashChargesLeft);
        }

        [Test]
        public void Decoy_CastsOneSpellThenVanishes()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f, "AUG_DASH_DECOY");
            var b = Add(world, 6f, 0f);
            float before = b.Health;
            DashOnce(world);
            Assert.AreEqual(1, world.Decoys.Count);
            Assert.AreEqual(0f, world.Decoys[0].Position.z, 0.2f);
            Seconds(world, 1.5f);
            Assert.AreEqual(before - a.Stats.Get(StatIds.SpellDamage, AugTag.PROJ), b.Health, Tol);
            Seconds(world, 0.6f);
            Assert.AreEqual(0, world.Decoys.Count);
        }

        [Test]
        public void Blink_5Metres_CrossesBlocks_NotTheVoid()
        {
            var open = GameplayTestFactory.World();
            var free = Add(open, 0f, 0f, "AUG_DASH_BLINK");
            DashOnce(open);
            Assert.AreEqual(5f, free.Position.z, 0.11f);

            var walled = GameplayTestFactory.World();
            walled.Terrain = Lane("0000CC000000");
            var a = Add(walled, 1.5f, 1.5f, "AUG_DASH_BLINK");
            DashOnce(walled);
            Assert.Greater(a.Position.z, 6f, "beyond the two blocks");

            var cut = GameplayTestFactory.World();
            cut.Terrain = Lane("000.00000000");
            var b = Add(cut, 1.5f, 1.5f, "AUG_DASH_BLINK");
            DashOnce(cut);
            Assert.Less(b.Position.z, 3.05f, "stops before the gap");
        }

        [Test]
        public void Guard_ShieldOf15AfterTheDash_For2Seconds()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f, "AUG_DASH_GUARD");
            var b = Add(world, 10f, 0f);
            DashOnce(world);
            Seconds(world, 0.5f);
            Assert.AreEqual(15f, a.Shield, Tol);
            float before = a.Health;
            world.ApplyHit(b, a, GameplayTestFactory.Hit(b.Id, 20f, 0f, Vector3.forward));
            Assert.AreEqual(before - 5f, a.Health, Tol);
            Assert.AreEqual(0f, a.Shield, Tol);
            Seconds(world, 3f);
            DashOnce(world);
            Seconds(world, 3f);
            Assert.AreEqual(0f, a.Shield, Tol, "expired");
        }

        [Test]
        public void Mine_ArmsThenExplodesUnderAnEnemy_15Damage()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, 0f, "AUG_DASH_MINE");
            var b = Add(world, 3f, 0f);
            float before = b.Health;
            DashOnce(world);
            Assert.AreEqual(1, world.Mines.Count);
            Seconds(world, 1f);
            Assert.AreEqual(before, b.Health, Tol, "nobody close");
            Seconds(world, 1f, (t, p) => p == 1 ? GameplayTestFactory.Move(-1f, 0f) : default);
            Assert.AreEqual(before - 15f, b.Health, Tol);
            Assert.AreEqual(0, world.Mines.Count);
        }

        [Test]
        public void ChainReaction_EachExplosionMakesASmallerOne_StopsAtGeneration2()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            var a = Add(world, 0f, 0f, "AUG_PRISM_CHAIN");
            world.Spawn(new SpawnRequest { OwnerId = a.Id, Kind = OffensiveKind.Explosion, Position = new Vector3(10f, 0f, 0f), Radius = 2f, Damage = 10f });
            Seconds(world, 0.2f);
            var explosions = sink.Events.FindAll(e => e.Kind == GameplayEventKind.Explosion);
            Assert.AreEqual(3, explosions.Count);
            Assert.AreEqual(2f, Vector3.Distance(explosions[0].Position, explosions[1].Position), Tol);
            Assert.AreEqual(1.2f, explosions[1].Amount, Tol);
        }

        [Test]
        public void ThunderStep_BlinkHitsWhatIsOnThePath_12Damage()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            Add(world, 0f, 0f, "AUG_DASH_BLINK", "FUS_THUNDERSTEP");
            var b = Add(world, 0.6f, 2.5f);
            float before = b.Health;
            DashOnce(world);
            Seconds(world, 0.1f);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.LineStrike));
            Assert.AreEqual(before - 12f, b.Health, Tol);
        }

        [Test]
        public void Glacier_PillarFreezesOnContact_ThenBurstsIn3Shards()
        {
            var world = GameplayTestFactory.World();
            world.Terrain = Lane("00000000000000000000");
            var a = Add(world, 1.5f, 0.5f, "FUS_GLACIER");
            var b = Add(world, 1.5f, 5.5f);
            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(1.5f, 0f, 4.5f), Vector3.forward, TemporaryKind.Pillar, 1f, 3, 1f));
            world.Step(Dt);
            world.Step(Dt);
            Assert.AreEqual(0.8f, b.Statuses.LockRemaining, 0.05f);
            Assert.AreEqual(0, world.Projectiles.Count);
            b.Teleport(new Vector3(1.5f, 0f, 18.5f)); // out of the way of the forward shard
            Seconds(world, 1f);
            Assert.AreEqual(3, world.Projectiles.Count);
        }
    }
}
