using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>FEEL lots 1 and 2: written times are real times, the dash cancels a strike, the dash curve, the void and the wall.</summary>
    public sealed class FeelTests
    {
        const float Dt = 0.02f;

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

        static PlayerSimulation Add(GameplayWorld world, float x, float z) => world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(x, 0f, z));

        static void Step(GameplayWorld world, int n, PlayerCommand c0 = default, PlayerCommand c1 = default)
        {
            for (int i = 0; i < n; i++)
            {
                world.SetCommand(0, i == 0 ? c0 : default);
                if (world.Players.Count > 1) world.SetCommand(1, i == 0 ? c1 : default);
                world.Step(Dt);
            }
        }

        [Test]
        public void Strike_DamageComesAtTheWrittenTime()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, 0f);
            var b = Add(world, 0f, 1f);
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = new Vector2(0f, 1f) });
            world.Step(Dt); // the step that starts the strike
            int steps = 0;
            while (b.Health >= 100f && steps < 20) { world.Step(Dt); steps++; }
            Assert.AreEqual(2, steps, "0.04 s after the start step");
        }

        [Test]
        public void Dash_PressedDuringALightStrike_StartsWithin120ms()
        {
            for (int press = 0; press < 18; press++)
            {
                var world = GameplayTestFactory.World();
                var a = Add(world, 0f, 0f);
                world.SetCommand(0, new PlayerCommand { Strike = true, Aim = new Vector2(0f, 1f) });
                world.Step(Dt);
                float pressedAt = -1f;
                for (int i = 0; i < 40; i++)
                {
                    if (i == press) { world.SetCommand(0, new PlayerCommand { Dash = true }); pressedAt = i * Dt; }
                    world.Step(Dt);
                    if (a.Action == PlayerAction.Dash) { Assert.LessOrEqual(i * Dt - pressedAt, 0.12f + 1e-4f, "press " + press); break; }
                }
                Assert.AreEqual(PlayerAction.Dash, a.Action == PlayerAction.Dash ? a.Action : a.Action, "press " + press);
            }
        }

        [Test]
        public void Dash_Covers4m_In8Steps_WithTheWrittenSpeeds()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 1.5f, 0f);
            var expected = new[] { 30f, 30f, 30f, 30f, 30f, 24f, 16f, 10f };
            world.SetCommand(0, new PlayerCommand { Dash = true, Move = new Vector2(0f, 1f) });
            float last = 0f;
            for (int i = 0; i < 8; i++)
            {
                world.Step(Dt);
                float speed = (a.Position.z - last) / Dt;
                Assert.AreEqual(expected[i], speed, 0.05f, "step " + i);
                last = a.Position.z;
                world.SetCommand(0, new PlayerCommand { Move = new Vector2(0f, 1f) });
            }
            Assert.AreEqual(4f, a.Position.z, 0.05f);
            Assert.AreNotEqual(PlayerAction.Dash, a.Action);
        }

        [Test]
        public void Dash_CrossesAVoidOf3_ButNotOf5()
        {
            foreach (var (gap, survives) in new[] { (3, true), (5, false) })
            {
                var world = GameplayTestFactory.World();
                world.Terrain = Lane("000" + new string('V', gap) + "00000");
                var a = Add(world, 1.5f, 2.99f);
                Step(world, 1, new PlayerCommand { Dash = true, Move = new Vector2(0f, 1f) });
                Step(world, 60);
                Assert.AreEqual(survives, a.State == PlayerLifeState.Alive, "gap " + gap);
            }
        }

        [Test]
        public void Dash_IntoAWall_StopsAtOnce_AndStillCosts()
        {
            var world = GameplayTestFactory.World();
            world.Terrain = Lane("00CC0000000");
            var a = Add(world, 1.5f, 1.2f);
            Step(world, 1, new PlayerCommand { Dash = true, Move = new Vector2(0f, 1f) });
            Step(world, 5);
            Assert.AreNotEqual(PlayerAction.Dash, a.Action, "stopped before the 8 steps");
            Assert.IsFalse(a.IsInvulnerable);
            Assert.Greater(a.DashCooldownRemaining, 0f, "no refund");
        }

        [Test]
        public void Dash_AlongAWall_DoesNotStop()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 1.5f, 1f);
            Step(world, 1, new PlayerCommand { Dash = true, Move = new Vector2(0f, 1f) });
            Step(world, 2);
            Assert.AreEqual(PlayerAction.Dash, a.Action);
        }

        sealed class Edge : IGroundProbe
        {
            public bool HasGround(Vector3 p) => p.z < 1f;
        }

        [Test]
        public void Fall_EventAtTheFirstStepWithoutGround_DeathAt030s()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(new Edge(), sink);
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, 0.5f));
            float fellAt = -1f, diedAt = -1f;
            for (int i = 0; i < 100 && diedAt < 0f; i++)
            {
                world.SetCommand(0, new PlayerCommand { Move = new Vector2(0f, 1f) });
                world.Step(0.02f);
                foreach (var e in sink.Events)
                {
                    if (e.Kind == GameplayEventKind.Fall && fellAt < 0f) fellAt = world.Clock;
                    if (e.Kind == GameplayEventKind.Death && diedAt < 0f) diedAt = world.Clock;
                }
            }
            Assert.Greater(fellAt, 0f);
            Assert.AreEqual(0.30f, diedAt - fellAt, 0.04f, "death 0.30 s after the ground goes");
            Assert.AreEqual(DeathCause.Fall, a.LastDeathCause);
        }

        [Test]
        public void DashReady_IsSentOnce_AndTenPressesInASecondGiveAtMostTwoTocs()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(null, sink);
            world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            world.SetCommand(0, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(0.02f);
            for (int i = 0; i < 10; i++) world.Step(0.02f); // the dash is over, the cooldown runs
            for (int i = 0; i < 40; i++) // 0.8 s of presses, one every 5 steps (before the cooldown ends)
            {
                world.SetCommand(0, new PlayerCommand { Dash = i % 5 == 0 });
                world.Step(0.02f);
            }
            int refused = sink.Count(GameplayEventKind.PressRefused);
            Assert.GreaterOrEqual(refused, 1);
            Assert.LessOrEqual(refused, 2);
            for (int i = 0; i < 100; i++) world.Step(0.02f);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.DashReady), "ready is sent once");
        }

        [Test]
        public void APressRightBeforeTheDashIsReady_IsBufferedNotRefused()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(null, sink);
            world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            world.SetCommand(0, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(0.02f);
            for (int i = 0; i < 53; i++) world.Step(0.02f); // 1.08 s: 0.12 s of cooldown left, under the 0.16 s buffer
            world.SetCommand(0, new PlayerCommand { Dash = true });
            world.Step(0.02f);
            Assert.AreEqual(0, sink.Count(GameplayEventKind.PressRefused));
        }
    }
}
