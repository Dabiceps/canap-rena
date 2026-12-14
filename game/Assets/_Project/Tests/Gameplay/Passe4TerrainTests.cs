using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 4, terrain simulation: explosions destroy blocks, temporary pillar and slab cells, Foreuse (DrillBlocks),
    /// expiry on simulation time, collapsed rings stay void, Reset clears. Real GridTerrain and GameplayWorld.
    /// Legend (rows = z, columns = x): . void, 0 floor, C cover h1, D destructible cover h1.
    /// </summary>
    public sealed class Passe4TerrainTests
    {
        const float Tol = 1e-3f;

        static GridTerrain Draw(params string[] rows)
        {
            int d = rows.Length, w = rows[0].Length, n = w * d;
            var kinds = new TerrainCellKind[n];
            var heights = new float[n];
            var destructible = new bool[n];
            for (int z = 0; z < d; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    switch (rows[z][x])
                    {
                        case '0': kinds[i] = TerrainCellKind.Floor; break;
                        case 'C': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; break;
                        case 'D': kinds[i] = TerrainCellKind.Block; heights[i] = 1f; destructible[i] = true; break;
                        default: kinds[i] = TerrainCellKind.Void; break;
                    }
                }
            }
            return new GridTerrain(w, d, kinds, new int[n], heights, null, destructible);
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

        static void Explode(GameplayWorld world, PlayerSimulation owner, Vector3 position, float radius)
        {
            world.Spawn(new SpawnRequest { OwnerId = owner.Id, Kind = OffensiveKind.Explosion, Position = position, Radius = radius });
            world.Step(Dt);
        }

        static int Events(RecordingGameplaySink sink, GameplayEventKind kind, int subject)
        {
            int n = 0;
            foreach (var e in sink.Events) if (e.Kind == kind && e.SubjectId == subject) n++;
            return n;
        }

        // ---- Explosions destroy blocks ----

        [Test]
        public void Explosion_DestroysDestructibleBlock_WithinContactReach_NotAtOneMetre()
        {
            var terrain = Draw(Rows(5, "000000D00000"));
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));

            Explode(world, a, new Vector3(5.0f, 0f, 2.5f), 0.5f); // 1.0 m from the block face
            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(6, 2), "1 m away: intact");

            Explode(world, a, new Vector3(5.8f, 0f, 2.5f), 0.5f); // 0.2 m from the face
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(6, 2), "0.2 m away: destroyed");
            Assert.AreEqual(1, Events(sink, GameplayEventKind.TerrainChanged, 0));
            var e = sink.Events.Find(x => x.Kind == GameplayEventKind.TerrainChanged);
            Assert.AreEqual(a.Id, e.PlayerId);
            Assert.AreEqual(AugTag.TERRAIN, e.Tags);
            Assert.AreEqual(6.5f, e.Position.x, Tol);
            Assert.AreEqual(2.5f, e.Position.z, Tol);
        }

        [Test]
        public void Explosion_LeavesNonDestructibleBlockIntact()
        {
            var terrain = Draw(Rows(5, "000000C00000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));

            Explode(world, a, new Vector3(5.8f, 0f, 2.5f), 2f);

            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(6, 2));
        }

        [Test]
        public void Drill_DestroysEveryBlockOfTheRadius_ButNotBeyond()
        {
            var terrain = Draw(Rows(5, "00000D0D0000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            a.Stats.AddModifier(StatIds.DrillBlocks, new StatModifier(StatOp.Add, 1f));

            // Centre at x = 3.5: block (5) is 1.5 m away, block (7) is 3.5 m away; radius 2.
            Explode(world, a, new Vector3(3.5f, 0f, 2.5f), 2f);

            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(5, 2), "1.5 m inside radius 2: destroyed");
            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(7, 2), "out of radius: intact");
        }

        [Test]
        public void WithoutDrill_SameExplosion_KeepsTheBlockAtOnePointFiveMetres()
        {
            var terrain = Draw(Rows(5, "00000D000000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));

            Explode(world, a, new Vector3(3.5f, 0f, 2.5f), 2f);

            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(5, 2));
        }

        [Test]
        public void PlayerStandingOnADestroyedBlock_FallsToTheFloor()
        {
            var terrain = Draw(Rows(5, "000000D00000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(6.5f, 1f, 2.5f)); // on top of the block

            Run(world, 5);
            Assert.AreEqual(1f, b.Position.y, Tol, "standing on the block");
            Explode(world, a, new Vector3(5.9f, 0f, 2.5f), 0.1f);
            Run(world, 100);

            Assert.AreEqual(PlayerLifeState.Alive, b.State);
            Assert.AreEqual(0f, b.Position.y, Tol, "ground height followed the destroyed block");
        }

        // ---- Pillar ----

        [Test]
        public void Pillar_OnTheImpactCell_IsSolidBouncy_AndBlocksAShot()
        {
            var terrain = Draw(Rows(5, "000000000000"));
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 2.5f));

            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(6.1f, 0f, 2.5f), Vector3.right, TemporaryKind.Pillar, 6f, 3, 0f));
            Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(5, 2), "6.1 - 0.3 = 5.8: cell 5");
            Assert.IsTrue(terrain.IsBlockedAt(5.5f, 2.5f, 0f, 0.5f, out bool bounces));
            Assert.IsTrue(bounces);
            Assert.AreEqual(1, Events(sink, GameplayEventKind.TerrainChanged, 1));

            Run(world, 60, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) } : default);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.ProjectileImpact), "the shot stopped on the pillar");
        }

        [Test]
        public void Pillar_ExpiresAtSixSeconds_NotBefore()
        {
            var terrain = Draw(Rows(5, "000000000000"));
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 2.5f));
            world.PlaceTerrain(a.Id, new Vector3(8.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);

            Run(world, 599);
            Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(8, 2), "5.99 s: still there");
            Run(world, 1);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(8, 2), "6.00 s: gone");
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(8, 2));
            Assert.AreEqual(1, Events(sink, GameplayEventKind.TerrainChanged, 2));
        }

        [Test]
        public void FourthPillar_MakesTheFirstOneDisappear()
        {
            var terrain = Draw(Rows(5, "000000000000"));
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            for (int x = 4; x <= 7; x++)
            {
                world.PlaceTerrain(a.Id, new Vector3(x + 0.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);
                world.Step(Dt);
            }

            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(4, 2), "oldest removed");
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(4, 2));
            for (int x = 5; x <= 7; x++) Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(x, 2));
            Assert.AreEqual(1, Events(sink, GameplayEventKind.TerrainChanged, 2), "the eviction is announced");
        }

        [Test]
        public void Pillar_IsRefusedOnAPlayer_AndOnNonFloorCells()
        {
            var terrain = Draw(Rows(5, "000000C0...."));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(2.5f, 0f, 2.5f));

            Assert.IsFalse(world.PlaceTerrain(9, new Vector3(2.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f), "on the player");
            Assert.IsFalse(world.PlaceTerrain(0, new Vector3(6.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f), "on a block");
            Assert.IsFalse(world.PlaceTerrain(0, new Vector3(9.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f), "on void");
            Assert.IsFalse(world.PlaceTerrain(0, new Vector3(-3f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f), "outside the grid");
            Assert.IsTrue(world.PlaceTerrain(0, new Vector3(4.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f), "free floor, 2 m from the player");
            Assert.AreEqual(PlayerLifeState.Alive, a.State);
        }

        [Test]
        public void ExplosionDestroysAPillar_LikeAnyBlock()
        {
            var terrain = Draw(Rows(5, "000000000000"));
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            world.PlaceTerrain(a.Id, new Vector3(6.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);

            Explode(world, a, new Vector3(6.2f, 0f, 2.5f), 0.5f);

            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(6, 2));
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(6, 2));
            Assert.AreEqual(1, Events(sink, GameplayEventKind.TerrainChanged, 0));
            Run(world, 700);
            Assert.AreEqual(0, Events(sink, GameplayEventKind.TerrainChanged, 2), "no expiry event for a destroyed pillar");
        }

        // ---- Slab ----

        [Test]
        public void Slab_LaidOnVoid_AlongTheLine_ExpiresAtFourSeconds_AndThePlayerOnItFalls()
        {
            var terrain = Draw(Rows(5, "0000......00"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            var b = world.AddPlayer(Tuning(), new Vector3(5.5f, 0f, 2.5f)); // placed over the slab later

            Assert.IsFalse(terrain.TryGetGroundHeight(5.5f, 2.5f, out _));
            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(3.5f, 0f, 2.5f), Vector3.right, TemporaryKind.Slab, 4f, 12, 4f));
            for (int x = 4; x <= 7; x++) Assert.AreEqual(TemporaryKind.Slab, terrain.TemporaryAt(x, 2), "cell " + x);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(3, 2), "floor cell on the line: not a slab");
            Assert.IsTrue(terrain.TryGetGroundHeight(5.5f, 2.5f, out float y));
            Assert.AreEqual(0f, y, Tol);

            Run(world, 399);
            Assert.AreEqual(TemporaryKind.Slab, terrain.TemporaryAt(5, 2), "3.99 s: still there");
            Assert.AreEqual(PlayerLifeState.Alive, b.State);
            Run(world, 1);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(5, 2));
            Assert.AreEqual(TerrainCellKind.Void, terrain.KindAt(5, 2), "back to void");

            Run(world, 300);
            Assert.AreNotEqual(PlayerLifeState.Alive, b.State, "the player on the expired slab falls");
        }

        [Test]
        public void Slab_IsRefusedOnACollapsedRing_AndNeverResurrectsOne()
        {
            var terrain = Draw(
                "000000000", "0.0000000", "000000000", "000000000", "000000000", "000000000", "000000000");
            var sink = new RecordingGameplaySink();
            var world = WorldOn(terrain, sink);
            world.AddPlayer(Tuning(), new Vector3(4.5f, 0f, 3.5f));

            // (1,1) is the initial void of ring 1.
            Assert.IsTrue(world.PlaceTerrain(0, new Vector3(1.5f, 0f, 1.5f), Vector3.zero, TemporaryKind.Slab, 4f, 12, 0f));
            terrain.CollapseRing(1);
            terrain.CollapseRing(0);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(1, 1), "collapse removes the temporary cell");
            Assert.AreEqual(TerrainCellKind.Void, terrain.KindAt(1, 1));

            Run(world, 500);
            Assert.AreEqual(TerrainCellKind.Void, terrain.KindAt(1, 1), "expiry does not bring it back");
            Assert.AreEqual(0, Events(sink, GameplayEventKind.TerrainChanged, 2), "silently forgotten");
            Assert.IsFalse(world.PlaceTerrain(0, new Vector3(1.5f, 0f, 1.5f), Vector3.zero, TemporaryKind.Slab, 4f, 12, 0f), "collapsed: refused");
            Assert.IsFalse(world.PlaceTerrain(0, new Vector3(0.5f, 0f, 3.5f), Vector3.zero, TemporaryKind.Slab, 4f, 12, 0f), "ring 0 collapsed void: refused");
        }

        [Test]
        public void CollapsedRing_UnderAPillar_DropsThePillarToo()
        {
            var terrain = Draw(Rows(7, "000000000"));
            var world = WorldOn(terrain);
            world.AddPlayer(Tuning(), new Vector3(4.5f, 0f, 3.5f));
            world.PlaceTerrain(0, new Vector3(1.5f, 0f, 3.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);

            terrain.CollapseRing(1);
            Run(world, 1);

            Assert.AreEqual(TerrainCellKind.Void, terrain.KindAt(1, 3));
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(1, 3));
        }

        // ---- Reset and determinism ----

        [Test]
        public void Reset_ClearsDestroyedBlocksAndTemporaryCells()
        {
            var terrain = Draw(Rows(5, "000D0000..00"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            terrain.DestroyBlock(3, 2);
            world.PlaceTerrain(a.Id, new Vector3(6.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);
            world.PlaceTerrain(a.Id, new Vector3(8.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Slab, 4f, 12, 0f);
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(3, 2));

            terrain.Reset();
            world.ClearTemporaryTerrain();

            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(3, 2), "destroyed block is back");
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(6, 2));
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(6, 2));
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(8, 2));
            Assert.AreEqual(TerrainCellKind.Void, terrain.KindAt(8, 2));
            Assert.IsTrue(terrain.DestroyBlock(3, 2), "destructible flag restored");
        }

        [Test]
        public void SameSequence_GivesTheSameTerrainAndEvents_InTwoWorlds()
        {
            string Play(out int version)
            {
                var terrain = Draw(Rows(5, "0000..0D0000"));
                var sink = new RecordingGameplaySink();
                var world = WorldOn(terrain, sink);
                var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
                for (int t = 0; t < 900; t++)
                {
                    if (t == 5) world.PlaceTerrain(a.Id, new Vector3(3.5f, 0f, 2.5f), Vector3.right, TemporaryKind.Slab, 4f, 12, 3f);
                    if (t == 10) world.PlaceTerrain(a.Id, new Vector3(9.5f, 0f, 2.5f), Vector3.zero, TemporaryKind.Pillar, 6f, 3, 0f);
                    if (t == 50) world.Spawn(new SpawnRequest { OwnerId = a.Id, Kind = OffensiveKind.Explosion, Position = new Vector3(6.8f, 0f, 2.5f), Radius = 1f });
                    world.Step(Dt);
                }
                version = terrain.Version;
                var sb = new System.Text.StringBuilder();
                for (int z = 0; z < 5; z++) for (int x = 0; x < 12; x++) sb.Append((int)terrain.KindAt(x, z)).Append((int)terrain.TemporaryAt(x, z));
                foreach (var e in sink.Events)
                    if (e.Kind == GameplayEventKind.TerrainChanged) sb.Append('|').Append(e.SubjectId).Append(',').Append(e.Position.x).Append(',').Append(e.Position.z);
                return sb.ToString();
            }

            string first = Play(out int v1), second = Play(out int v2);

            Assert.AreEqual(first, second);
            Assert.AreEqual(v1, v2);
            Assert.IsTrue(first.Contains("|0,"), "the sequence did destroy a block");
            Assert.IsTrue(first.Contains("|2,"), "and expired cells");
        }

        // ---- Review J2-4 fixes ----

        [Test]
        public void Rempart_OnARealShotAgainstAWall_StandsInFrontOfTheWall()
        {
            var terrain = Draw(Rows(5, "000C00000000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 2.5f));
            var registry = AugmentationRegistry.Discover();
            Assert.IsTrue(registry.TryGet("AUG_TERRAIN_PILLAR", out var rempart));
            a.Loadout.Acquire(rempart);

            Run(world, 120, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) } : default);

            Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(2, 2), "pillar on the free cell in front of the wall");
            Assert.AreEqual(TerrainCellKind.Block, terrain.KindAt(3, 2), "the wall is untouched");
        }

        [Test]
        public void Pillar_BouncedImpactDirection_PlacesOnThePlusSide()
        {
            var terrain = Draw(Rows(5, "000C00000000"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            // Wall face at x = 3, bounced direction points back to -x: minus side is inside the wall, plus side is free.
            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(3.02f, 0f, 2.5f), Vector3.left, TemporaryKind.Pillar, 6f, 3, 0f));
            Assert.AreEqual(TemporaryKind.Pillar, terrain.TemporaryAt(2, 2));
        }

        [Test]
        public void SecondDashOnTheSameLine_RefreshesTheSlabExpiry()
        {
            var terrain = Draw(Rows(5, "0000......00"));
            var world = WorldOn(terrain);
            var a = world.AddPlayer(Tuning(), new Vector3(0.5f, 0f, 0.5f));
            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(3.5f, 0f, 2.5f), Vector3.right, TemporaryKind.Slab, 4f, 12, 4f));
            Run(world, 300);
            Assert.IsTrue(world.PlaceTerrain(a.Id, new Vector3(3.5f, 0f, 2.5f), Vector3.right, TemporaryKind.Slab, 4f, 12, 4f), "refresh counts as placed");
            Run(world, 200); // 5 s after the first dash, 2 s after the second
            Assert.AreEqual(TemporaryKind.Slab, terrain.TemporaryAt(5, 2), "kept alive by the second dash");
            Run(world, 201);
            Assert.AreEqual(TemporaryKind.None, terrain.TemporaryAt(5, 2), "expires 4 s after the second dash");
        }

        [Test]
        public void Pillar_OnARaisedFloorCell_StandsOneMetreAboveIt()
        {
            int w = 4, d = 3, n = w * d;
            var kinds = new TerrainCellKind[n];
            var levels = new int[n];
            for (int i = 0; i < n; i++) kinds[i] = TerrainCellKind.Floor;
            levels[1 * w + 1] = 2;
            var terrain = new GridTerrain(w, d, kinds, levels, new float[n]);
            Assert.IsTrue(terrain.PlaceTemporary(1, 1, TemporaryKind.Pillar));
            Assert.IsTrue(terrain.TryGetGroundHeight(1.5f, 1.5f, out float top));
            Assert.AreEqual(3f, top, Tol);
        }
    }
}
