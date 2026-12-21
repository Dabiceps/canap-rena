using System.IO;
using System.Linq;
using CanapRena.Level;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Level
{
    /// <summary>Level -> Core adapter: L'Îlot read through ITerrain (heights, blocks, ramps, rings).</summary>
    public class ArenaTerrainTests
    {
        static ArenaMap Ilot() => ArenaMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Maps/ILOT.json")));

        [Test]
        public void Ilot_SpawnsStandOnLevelZeroGround_AndTheCentreIsAtOne()
        {
            var map = Ilot();
            var terrain = ArenaTerrain.Build(map);

            Assert.AreEqual(map.Width, terrain.Width);
            Assert.AreEqual(map.Depth, terrain.Depth);
            foreach (var spawn in map.Spawns)
            {
                Vector3 feet = map.SpawnPosition(spawn);
                Assert.IsTrue(terrain.TryGetGroundHeight(feet.x, feet.z, out float y), $"spawn {spawn.Slot} has ground");
                Assert.AreEqual(0f, y, 1e-5f);
                Assert.AreEqual(feet.y, y, 1e-5f, "the spawn height of the map and the terrain agree");
            }
            Assert.IsTrue(terrain.TryGetGroundHeight(7f, 7f, out float centre));
            Assert.AreEqual(1f, centre, 1e-5f);
        }

        [Test]
        public void Ilot_MoundIsAWallWithoutARamp_AndRampsClimbIt()
        {
            var terrain = ArenaTerrain.Build(Ilot());

            // Row 5 has no ramp: level 0 at x = 4.5, level 1 at x = 5.5, a 1 m cliff (> stepHeight 0.4).
            terrain.TryGetGroundHeight(4.5f, 5.5f, out float outside);
            terrain.TryGetGroundHeight(5.5f, 5.5f, out float onMound);
            Assert.AreEqual(0f, outside, 1e-5f);
            Assert.AreEqual(1f, onMound, 1e-5f);
            Assert.Greater(onMound - outside, 0.4f);

            // Row 6 has a ramp at x = 4 rising +x: 0 at its low edge, 1 at the mound.
            terrain.TryGetGroundHeight(4.0f, 6.5f, out float low);
            terrain.TryGetGroundHeight(4.999f, 6.5f, out float high);
            Assert.AreEqual(0f, low, 1e-3f);
            Assert.AreEqual(1f, high, 1e-2f);
        }

        [Test]
        public void Ilot_WallsAndCoversBlock_OnlyDestructibleCoversBreak()
        {
            var terrain = ArenaTerrain.Build(Ilot());

            Assert.IsTrue(terrain.IsBlocked(4, 0, 0.5f, 1.5f, out bool wallBounces), "wall (4,0)");
            Assert.IsTrue(wallBounces);
            Assert.IsTrue(terrain.IsBlocked(6, 2, 0.5f, 1.5f, out bool coverBounces), "cover (6,2)");
            Assert.IsFalse(coverBounces);
            Assert.IsFalse(terrain.IsBlocked(5, 5, 0.5f, 1.5f, out _), "the mound is ground, not a block");
            Assert.IsFalse(terrain.DestroyBlock(4, 0), "a wall is not destructible");
            Assert.IsTrue(terrain.DestroyBlock(6, 2));
            Assert.IsFalse(terrain.IsBlocked(6, 2, 0.5f, 1.5f, out _), "the destroyed cover lets through");
        }

        [Test]
        public void Ilot_CollapseRingZeroEmptiesTheOuterRingOnly_AndResetRestores()
        {
            var map = Ilot();
            var terrain = ArenaTerrain.Build(map);
            Assert.AreEqual(map.CollapseRings[0], 0);
            int before = terrain.Version;

            int changed = terrain.CollapseRing(0);

            Assert.AreEqual(4 * 14 - 4, changed, "ring 0 of a 14 x 14 grid");
            Assert.Greater(terrain.Version, before);
            Assert.IsFalse(terrain.TryGetGroundHeight(0.5f, 0.5f, out _), "corner is void");
            Assert.IsFalse(terrain.TryGetGroundHeight(13.5f, 7.5f, out _), "edge is void");
            Assert.IsFalse(terrain.IsBlocked(4, 0, 0.5f, 1.5f, out _), "walls of the ring are gone");
            Assert.IsTrue(terrain.TryGetGroundHeight(1.5f, 1.5f, out _), "ring 1 is still there");
            Assert.IsTrue(map.Spawns.All(s => terrain.TryGetGroundHeight(map.SpawnPosition(s).x, map.SpawnPosition(s).z, out _)), "spawns are on ring 2");

            terrain.Reset();
            Assert.IsTrue(terrain.TryGetGroundHeight(0.5f, 0.5f, out _));
        }
    }
}
