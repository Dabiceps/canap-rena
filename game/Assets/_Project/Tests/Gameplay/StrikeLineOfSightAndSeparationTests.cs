using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 7: the strike does not go through walls (line of sight on the terrain), and two living players do not
    /// overlap (soft separation), except while one of them dashes. Terrain legend: 0 floor, w wall h1, C cover h1, . void.
    /// Rows = z, columns = x. Players: radius 0.4, strike range 1.6 (+ target radius), faces +Z by default.
    /// </summary>
    public sealed class StrikeLineOfSightAndSeparationTests
    {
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
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    switch (rows[z][x])
                    {
                        case '0': kinds[i] = TerrainCellKind.Floor; break;
                        case 'w': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; bounces[i] = true; break;
                        case 'C': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; break;
                        default: kinds[i] = TerrainCellKind.Void; break;
                    }
                }
            }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ);
        }

        static GameplayWorld WorldOn(ITerrain terrain)
        {
            var world = World();
            world.Terrain = terrain;
            return world;
        }

        static readonly string[] Open = { "0000000000", "0000000000", "0000000000", "0000000000", "0000000000" };

        // ---- Strike and walls ----

        [Test]
        public void Strike_TargetBehindAWall_IsNotHit()
        {
            var world = WorldOn(Draw("00000", "00w00", "00000", "00000"));
            var a = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 0.5f));
            var behind = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.2f));   // 1.7 m ahead, wall cell between

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);

            Assert.AreEqual(100f, behind.Health, "the wall cuts the strike");
        }

        [Test]
        public void Strike_SameTargetWithoutWall_IsHit()
        {
            var world = WorldOn(Draw("00000", "00000", "00000", "00000"));
            var a = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 0.5f));
            var ahead = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.2f));

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);

            Assert.Less(ahead.Health, 100f);
        }

        // ---- Player vs player ----

        [Test]
        public void TwoPlayersWalkingIntoEachOther_StayAtTwoRadii()
        {
            var world = WorldOn(Draw(Open));
            var a = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(7.5f, 0f, 2.5f));
            float min = float.MaxValue;

            for (int i = 0; i < 300; i++)
            {
                Run(world, 1, (t, id) => Move(id == a.Id ? 1f : -1f, 0f));
                min = Mathf.Min(min, Vector3.Distance(a.Position, b.Position));
            }

            Assert.GreaterOrEqual(min, 0.8f - 1e-3f, "bodies never overlap");
        }

        [Test]
        public void Dash_GoesThroughAPlayer()
        {
            var world = WorldOn(Draw(Open));
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));

            Run(world, 30, (t, id) => id == a.Id ? new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 } : default);

            Assert.Greater(a.Position.x, b.Position.x + 0.8f - 1e-3f, "the dasher ended up past the other player");
        }
    }
}
