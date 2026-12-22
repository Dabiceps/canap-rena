using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// The simulation reads the arena through ITerrain: ground height, void, walls and covers (slide), ramps and mounds,
    /// destroyed blocks, projectiles and dash. Terrains are drawn as text, rows = z, columns = x.
    /// Legend: . void, 0 floor level 0, 1 floor level 1, w wall h1 (bounces), C cover h1, D destructible cover h1, > ramp rising +x.
    /// Player: radius 0.4, stepHeight 0.4, move speed 6 m/s, dt 0.01.
    /// </summary>
    public sealed class TerrainCollisionTests
    {
        const float Tol = 1e-3f;
        const float Wall = 0.4f; // body radius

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
                        case '1': kinds[i] = TerrainCellKind.Floor; levels[i] = 1; break;
                        case 'w': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; bounces[i] = true; break;
                        case 'C': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; break;
                        case 'D': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; destructible[i] = true; break;
                        case '>': kinds[i] = TerrainCellKind.Ramp; riseX[i] = 1; break;
                        default: kinds[i] = TerrainCellKind.Void; break;
                    }
                }
            }
            return new GridTerrain(w, d, kinds, levels, heights, bounces, destructible, riseX, riseZ);
        }

        static string[] Rows(int depth, string row)
        {
            var rows = new string[depth];
            for (int i = 0; i < depth; i++) rows[i] = row;
            return rows;
        }

        static GameplayWorld WorldOn(ITerrain terrain, RecordingGameplaySink sink = null)
        {
            var world = World(null, sink);
            world.Terrain = terrain;
            return world;
        }

        // ---- Blocking and sliding ----

        [Test]
        public void Wall_StopsThePlayer_AtItsBodyRadius()
        {
            var world = WorldOn(Draw(Rows(5, "000000w0000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));

            Run(world, 200, (t, id) => Move(1f, 0f));

            Assert.AreEqual(6f - Wall, p.Position.x, Tol, "stopped against the wall face, not inside");
            Assert.AreEqual(PlayerLifeState.Alive, p.State);
        }

        [Test]
        public void KnockbackIntoAWall_IsAbsorbed()
        {
            var world = WorldOn(Draw(Rows(5, "000000w0000000")));
            var a = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 0f));
            var p = world.AddPlayer(Tuning(), new Vector3(5.2f, 0f, 2.5f));

            world.ApplyHit(a, p, Hit(a.Id, 5f, 20f, Vector3.right));
            Run(world, 100);

            Assert.AreEqual(6f - Wall, p.Position.x, Tol, "thrown against the wall, not through it");
            Assert.AreEqual(0f, p.KnockbackVelocity.x, Tol);
        }

        [Test]
        public void Cover_BlocksThePlayer()
        {
            var world = WorldOn(Draw(Rows(5, "000000C0000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));

            Run(world, 200, (t, id) => Move(1f, 0f));

            Assert.AreEqual(6f - Wall, p.Position.x, Tol);
        }

        [Test]
        public void DiagonalAgainstAWall_SlidesAlongIt()
        {
            var rows = Rows(8, "00000000000000");
            rows[5] = "wwwwwwwwwwwwww";
            var world = WorldOn(Draw(rows));
            var p = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));

            Run(world, 100, (t, id) => Move(1f, 1f));

            Assert.AreEqual(5f - Wall, p.Position.z, Tol, "held at the wall");
            Assert.Greater(p.Position.x, 6f, "and slid along it instead of stopping dead");
        }

        [Test]
        public void WalkingAlongAWallOfSeveralBlocks_DoesNotSnagOnTheSeams()
        {
            var rows = Rows(8, "00000000000000");
            rows[5] = "wwwwwwwwwwwwww";
            var world = WorldOn(Draw(rows));
            var free = World();
            var p = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 4.55f));
            var reference = free.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 4.55f));

            // Pressed into the wall the whole way.
            Run(world, 100, (t, id) => Move(1f, 0.3f));
            Run(free, 100, (t, id) => Move(1f, 0.3f));

            Assert.AreEqual(reference.Position.x, p.Position.x, 0.02f, "no speed lost along the wall");
            Assert.LessOrEqual(p.Position.z, 5f - Wall + Tol);
        }

        [Test]
        public void RoundingALoneBlockCorner_SlidesPastIt()
        {
            var rows = Rows(5, "00000000000000");
            rows[2] = "000000C0000000";
            var world = WorldOn(Draw(rows));
            var p = world.AddPlayer(Tuning(), new Vector3(3.5f, 0f, 1.7f));   // body overlaps the block row by 0.1

            Run(world, 150, (t, id) => Move(1f, 0f));

            Assert.Greater(p.Position.x, 8f, "past the block");
            Assert.AreEqual(2f - Wall, p.Position.z, Tol, "nudged off the corner, not stuck on it");
        }

        // ---- Ground height ----

        [Test]
        public void Ramp_IsClimbedSmoothly_AndTheMoundRaisesThePlayer()
        {
            var world = WorldOn(Draw(Rows(3, "00>11111111111")));
            var p = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 1.5f));
            float maxJump = 0f;
            float last = p.Position.y;

            for (int i = 0; i < 150; i++)
            {
                Run(world, 1, (t, id) => Move(1f, 0f));
                maxJump = Mathf.Max(maxJump, Mathf.Abs(p.Position.y - last));
                last = p.Position.y;
            }

            Assert.AreEqual(1f, p.Position.y, Tol, "on top of the mound");
            Assert.Greater(p.Position.x, 5f);
            Assert.LessOrEqual(maxJump, 0.1f, "45 degree ramp at 6 m/s = 0.06 m per step: no pop");
        }

        [Test]
        public void Ramp_DescendedStaysGlued_NoFloating()
        {
            var terrain = Draw(Rows(3, "00>11111111111"));
            var world = WorldOn(terrain);
            var p = world.AddPlayer(Tuning(), new Vector3(8.5f, 1f, 1.5f));
            float maxGap = 0f;

            // Stop before the west edge of the grid (x = 0 is the void): 150 steps at 6 m/s would walk 18 m.
            for (int i = 0; i < 150 && p.Position.x > 1f; i++)
            {
                Run(world, 1, (t, id) => Move(-1f, 0f));
                Assert.IsTrue(terrain.TryGetGroundHeight(p.Position.x, p.Position.z, out float ground));
                maxGap = Mathf.Max(maxGap, p.Position.y - ground);
            }

            Assert.Less(p.Position.x, 2f, "went all the way down");
            Assert.AreEqual(0f, p.Position.y, Tol);
            Assert.Less(maxGap, 0.05f, "feet on the slope at every step (45 degrees, 6 m/s)");
        }

        [Test]
        public void StepDown_BelowStepHeight_SticksToTheGround_TallerDropFalls()
        {
            // 0.4 m step is the limit: levels are 1 m here, so use the 1 m mound edge: a drop taller than stepHeight is a fall.
            var terrain = Draw(Rows(3, "11110000000000"));
            var world = WorldOn(terrain);
            var p = world.AddPlayer(Tuning(), new Vector3(3.5f, 1f, 1.5f));

            Run(world, 14, (t, id) => Move(1f, 0f));

            Assert.Greater(p.Position.x, 4f, "off the mound");
            Assert.Greater(p.Position.y, 0.01f, "1 m drop: gravity, not a snap");
        }

        [Test]
        public void MoundWithoutARamp_IsAWall()
        {
            var world = WorldOn(Draw(Rows(3, "00001111000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 1.5f));

            Run(world, 200, (t, id) => Move(1f, 0f));

            Assert.AreEqual(4f - Wall, p.Position.x, Tol);
            Assert.AreEqual(0f, p.Position.y, Tol, "did not climb a 1 m cliff");
        }

        [Test]
        public void StandingOverRaisedGround_SnapsTheFeetToIt()
        {
            var world = WorldOn(Draw(Rows(3, "00001111000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(5.5f, 0f, 1.5f));

            Run(world, 1);

            Assert.AreEqual(1f, p.Position.y, Tol);
        }

        [Test]
        public void WalkingOffTheMound_DropsToTheLowerGround_AndStaysAlive()
        {
            var world = WorldOn(Draw(Rows(3, "00001111000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(6.5f, 1f, 1.5f));
            float last = p.Position.y;
            float maxDrop = 0f;

            for (int i = 0; i < 100; i++)
            {
                Run(world, 1, (t, id) => Move(1f, 0f));
                maxDrop = Mathf.Max(maxDrop, last - p.Position.y);
                last = p.Position.y;
            }

            Assert.AreEqual(0f, p.Position.y, Tol);
            Assert.AreEqual(PlayerLifeState.Alive, p.State);
            Assert.Less(maxDrop, 1f, "falls with gravity instead of teleporting down");
        }

        // ---- Void ----

        [Test]
        public void WalkingOffTheArena_FallsAndDiesOfTheFall()
        {
            var sink = new RecordingGameplaySink();
            var world = WorldOn(Draw(Rows(3, "0000..........")), sink);
            var p = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 1.5f));

            Run(world, 300, (t, id) => Move(1f, 0f));

            Assert.AreEqual(PlayerLifeState.Dead, p.State);
            Assert.AreEqual(DeathCause.Fall, sink.Events.Find(e => e.Kind == GameplayEventKind.Death).Cause);
            Assert.Less(p.Position.y, -1.1f);
        }

        [Test]
        public void CollapsingTheRingUnderThePlayer_MakesItFall()
        {
            var terrain = Draw(Rows(5, "00000000000000"));
            var world = WorldOn(terrain);
            var p = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            Run(world, 5);
            Assert.AreEqual(PlayerLifeState.Alive, p.State);

            terrain.CollapseRing(0);
            Run(world, 300);

            Assert.AreEqual(PlayerLifeState.Dead, p.State);
        }

        [Test]
        public void CollapsingARingElsewhere_DoesNotTouchThePlayer()
        {
            var terrain = Draw(Rows(5, "00000000000000"));
            var world = WorldOn(terrain);
            var p = world.AddPlayer(Tuning(), new Vector3(5.5f, 0f, 2.5f));

            terrain.CollapseRing(0);
            Run(world, 100);

            Assert.AreEqual(PlayerLifeState.Alive, p.State);
        }

        // ---- Destruction ----

        [Test]
        public void DestroyedBlock_LetsThePlayerThrough()
        {
            var terrain = Draw(Rows(5, "0000D000000000"));
            var world = WorldOn(terrain);
            var p = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            Run(world, 100, (t, id) => Move(1f, 0f));
            Assert.AreEqual(4f - Wall, p.Position.x, Tol);

            Assert.IsTrue(terrain.DestroyBlock(4, 2));
            Run(world, 100, (t, id) => Move(1f, 0f));

            Assert.Greater(p.Position.x, 6f);
        }

        // ---- Projectiles ----

        [Test]
        public void Projectile_IsStoppedByACover_AndNeverReachesTheTargetBehind()
        {
            var sink = new RecordingGameplaySink();
            var world = WorldOn(Draw(Rows(5, "0000C000000000")), sink);
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(6.5f, 0f, 2.5f));

            Run(world, 60, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) } : default);

            Assert.AreEqual(100f, b.Health);
            Assert.AreEqual(0, world.Projectiles.Count, "the projectile is gone");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.ProjectileImpact));
            var impact = sink.Events.Find(e => e.Kind == GameplayEventKind.ProjectileImpact);
            Assert.AreEqual(a.Id, impact.PlayerId);
            Assert.LessOrEqual(impact.Position.x, 4f, "stopped in front of the cover");
            Assert.Greater(impact.Position.x, 3f);
            Assert.AreEqual(0f, impact.Amount, "a cover does not bounce");
        }

        [Test]
        public void Projectile_StoppedByABouncingWall_FlagsTheBounce()
        {
            var sink = new RecordingGameplaySink();
            var world = WorldOn(Draw(Rows(5, "0000w000000000")), sink);
            world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));

            Run(world, 60, (t, id) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });

            Assert.AreEqual(1f, sink.Events.Find(e => e.Kind == GameplayEventKind.ProjectileImpact).Amount);
        }

        [Test]
        public void Projectile_WithoutACover_HitsTheSameTarget()
        {
            var sink = new RecordingGameplaySink();
            var world = WorldOn(Draw(Rows(5, "00000000000000")), sink);
            var a = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(6.5f, 0f, 2.5f));

            Run(world, 60, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) } : default);

            Assert.AreEqual(85f, b.Health, "witness: the cover is what saved the target");
            Assert.AreEqual(0, sink.Count(GameplayEventKind.ProjectileImpact));
        }

        [Test]
        public void Projectile_IsStoppedBySideOfAMound()
        {
            var sink = new RecordingGameplaySink();
            var world = WorldOn(Draw(Rows(5, "00001111000000")), sink);
            world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));

            Run(world, 60, (t, id) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });

            Assert.AreEqual(1, sink.Count(GameplayEventKind.ProjectileImpact), "a level 1 mound is a mass for a projectile fired from level 0");
        }

        [Test]
        public void Projectile_FiredFromTheMound_FliesOverALowerCover()
        {
            var sink = new RecordingGameplaySink();
            var terrain = Draw(Rows(5, "11110C00000000"));
            var world = WorldOn(terrain, sink);
            world.AddPlayer(Tuning(), new Vector3(1.5f, 1f, 2.5f));

            Run(world, 60, (t, id) => new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });

            Assert.AreEqual(0, sink.Count(GameplayEventKind.ProjectileImpact), "the cover top is at level 1, under the shot");
        }

        // ---- Dash ----

        [Test]
        public void Dash_IsStoppedByAWall()
        {
            var world = WorldOn(Draw(Rows(5, "000w0000000000")));
            var p = world.AddPlayer(Tuning(), new Vector3(1.5f, 0f, 2.5f));

            Run(world, 30, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 });

            Assert.AreEqual(3f - Wall, p.Position.x, Tol, "a 4 m dash does not cross the wall");
        }

        [Test]
        public void VeryFastDash_DoesNotTunnelThroughAThinWall()
        {
            var tuning = Tuning();
            tuning.dashDistance = 12f;    // 80 m/s: 0.8 m per step
            var world = WorldOn(Draw(Rows(5, "00000w00000000")));
            var p = world.AddPlayer(tuning, new Vector3(1.5f, 0f, 2.5f));

            Run(world, 30, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 });

            Assert.AreEqual(5f - Wall, p.Position.x, Tol);
        }

        [Test]
        public void Dash_ClimbsARamp()
        {
            var world = WorldOn(Draw(Rows(3, "0>111111111111")));
            var p = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 1.5f));

            Run(world, 30, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 });

            Assert.AreEqual(1f, p.Position.y, Tol, "dashed up the ramp onto the mound");
            Assert.Greater(p.Position.x, 3f);
        }

        // ---- Without terrain ----

        [Test]
        public void WithoutATerrain_BehaviourIsUnchanged()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 0f));

            Run(world, 100, (t, id) => Move(1f, 0f));

            Assert.Greater(p.Position.x, 5f);
            Assert.AreEqual(0f, p.Position.y);
        }
    }
}
