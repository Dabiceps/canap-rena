using System.Linq;
using CanapRena.Core;
using CanapRena.Level;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Level
{
    /// <summary>Pool of temporary blocks (pillar, slab) driven by a real GridTerrain.</summary>
    public class Passe4LevelTests
    {
        const int W = 6, D = 4;
        GameObject _root;
        TemporaryBlockPool _pool;
        GridTerrain _terrain;

        [SetUp]
        public void SetUp()
        {
            var kinds = Enumerable.Repeat(TerrainCellKind.Floor, W * D).ToArray();
            var destructible = new bool[W * D];
            kinds[1 * W + 4] = TerrainCellKind.Void;  // (4,1) void: slab target
            kinds[2 * W + 1] = TerrainCellKind.Block; // (1,2) destructible cover
            destructible[2 * W + 1] = true;
            var heights = new float[W * D];
            heights[2 * W + 1] = 1f;
            _terrain = new GridTerrain(W, D, kinds, new int[W * D], heights, destructible: destructible);
            _root = new GameObject("TestArena");
            _pool = TemporaryBlockPool.Create(_root.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        ArenaBlock[] Pooled() => _root.GetComponentsInChildren<ArenaBlock>(true);
        ArenaBlock[] Active() => Pooled().Where(b => b.gameObject.activeSelf).ToArray();

        [Test]
        public void Pool_StartsInactive_WithTheDocumentedSize()
        {
            Assert.AreEqual(64, Pooled().Length);
            Assert.AreEqual(64, _pool.TotalObjects);
            Assert.AreEqual(0, Active().Length);
            Assert.IsTrue(Pooled().All(b => b.Temporary));
        }

        [Test]
        public void Pillar_ActivatesExactlyOneObjectAtItsCell_AndRemovalHidesIt()
        {
            Assert.IsTrue(_terrain.PlaceTemporary(2, 1, TemporaryKind.Pillar));
            _pool.Sync(_terrain);

            var active = Active();
            Assert.AreEqual(1, active.Length);
            Assert.AreEqual(2, active[0].X);
            Assert.AreEqual(1, active[0].Z);
            Assert.AreEqual(CellKind.Cover, active[0].Kind);
            Assert.AreEqual(new Vector3(2.5f, 0.5f, 1.5f), active[0].transform.localPosition);

            Assert.IsTrue(_terrain.RemoveTemporary(2, 1));
            _pool.Sync(_terrain);
            Assert.AreEqual(0, Active().Length);
        }

        [Test]
        public void Slab_OnVoid_ActivatesAtLevelZero_AndExpiryHidesIt()
        {
            Assert.IsTrue(_terrain.PlaceTemporary(4, 1, TemporaryKind.Slab));
            _pool.Sync(_terrain);

            var active = Active();
            Assert.AreEqual(1, active.Length);
            Assert.AreEqual(4, active[0].X);
            Assert.AreEqual(1, active[0].Z);
            Assert.AreEqual(CellKind.Floor, active[0].Kind);
            Assert.AreEqual(-0.5f, active[0].transform.localPosition.y, 1e-4f); // block from y -1 to 0: top at level 0

            _terrain.RemoveTemporary(4, 1);
            _pool.Sync(_terrain);
            Assert.AreEqual(0, Active().Length);
        }

        [Test]
        public void DestroyedBlock_IsHiddenByTheArenaSync_AndItsCellStaysFloor()
        {
            // Arena built from a small map: the destructible cover at (1,2) must hide, its floor must stay.
            var map = ArenaMap.Parse(@"{""formatVersion"":1,""id"":""t"",""name"":""t"",""width"":3,""depth"":3,""cameraYawDegrees"":45,""cameraPitchDegrees"":50,
              ""legend"":{""0"":{""kind"":""floor"",""level"":0},""D"":{""kind"":""cover"",""level"":0,""height"":1,""bounces"":false,""destructible"":true}},
              ""grid"":[""000"",""0D0"",""000""],""spawns"":[{""slot"":0,""x"":0,""z"":0,""yawDegrees"":0}]}");
            var terrain = ArenaTerrain.Build(map);
            var arena = ArenaBuilder.Build(map, Vector3.zero).Root;
            try
            {
                var blocks = ArenaBuilder.CollectBlocks(arena.transform);
                ArenaBuilder.Sync(blocks, terrain);
                var cover = blocks.Single(b => b.Kind == CellKind.Cover);
                Assert.IsTrue(cover.gameObject.activeSelf);

                Assert.IsTrue(terrain.DestroyBlock(1, 1));
                ArenaBuilder.Sync(blocks, terrain);

                Assert.IsFalse(cover.gameObject.activeSelf);
                var floor = blocks.Single(b => b.Kind == CellKind.Floor && b.X == 1 && b.Z == 1);
                Assert.IsTrue(floor.gameObject.activeSelf);
                Assert.IsTrue(terrain.TryGetGroundHeight(1.5f, 1.5f, out _));
            }
            finally { Object.DestroyImmediate(arena.gameObject); }
        }

        [Test]
        public void CollectBlocks_IgnoresThePooledTemporaryBlocks()
        {
            var collected = ArenaBuilder.CollectBlocks(_root.transform);
            Assert.AreEqual(0, collected.Length);
        }

        [Test]
        public void Pool_DoesNotGrow_After100Placements()
        {
            for (int i = 0; i < 100; i++)
            {
                int x = i % W, z = (i / W) % D;
                var kind = _terrain.TemporaryAt(x, z) == TemporaryKind.None ? TemporaryKind.Pillar : TemporaryKind.None;
                if (kind != TemporaryKind.None) _terrain.PlaceTemporary(x, z, kind); else _terrain.RemoveTemporary(x, z);
                _pool.Sync(_terrain);
            }
            Assert.AreEqual(64, Pooled().Length);
            Assert.LessOrEqual(Active().Length, 16);
        }

        [Test]
        public void MoreCellsThanThePool_DoNotThrow_AndCapAtCapacity()
        {
            for (int z = 0; z < D; z++)
            for (int x = 0; x < W; x++)
                _terrain.PlaceTemporary(x, z, TemporaryKind.Pillar); // some refused (void, block): ignored
            Assert.DoesNotThrow(() => _pool.Sync(_terrain));
            Assert.LessOrEqual(Active().Length, _pool.PillarCapacity);
        }

        [Test]
        public void DestroyedCover_ThenPillarOnItsCell_StaysHiddenInTheArenaSync()
        {
            var map = ArenaMap.Parse(@"{""formatVersion"":1,""id"":""t"",""name"":""t"",""width"":3,""depth"":3,""cameraYawDegrees"":45,""cameraPitchDegrees"":50,
              ""legend"":{""0"":{""kind"":""floor"",""level"":0},""D"":{""kind"":""cover"",""level"":0,""height"":1,""bounces"":false,""destructible"":true}},
              ""grid"":[""000"",""0D0"",""000""],""spawns"":[{""slot"":0,""x"":0,""z"":0,""yawDegrees"":0}]}");
            var terrain = ArenaTerrain.Build(map);
            var arena = ArenaBuilder.Build(map, Vector3.zero).Root;
            try
            {
                var blocks = ArenaBuilder.CollectBlocks(arena.transform);
                var cover = blocks.Single(b => b.Kind == CellKind.Cover);
                Assert.IsTrue(terrain.DestroyBlock(1, 1));
                Assert.IsTrue(terrain.PlaceTemporary(1, 1, TemporaryKind.Pillar));
                ArenaBuilder.Sync(blocks, terrain);
                Assert.IsFalse(cover.gameObject.activeSelf, "the pillar is drawn by the pool, not by the old cover");
            }
            finally { Object.DestroyImmediate(arena.gameObject); }
        }

        [Test]
        public void Pool_DrawsTheTwelveSlabsOfFourPlayers()
        {
            Assert.GreaterOrEqual(_pool.SlabCapacity, 48);
        }
    }
}
