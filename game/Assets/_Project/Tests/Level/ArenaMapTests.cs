using System;
using System.IO;
using System.Linq;
using CanapRena.Level;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.Level
{
    public class ArenaMapTests
    {
        static string IlotJson() => File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Maps/ILOT.json"));

        static int Count(ArenaMap map, Func<CellType, bool> match)
        {
            int n = 0;
            for (int z = 0; z < map.Depth; z++)
            for (int x = 0; x < map.Width; x++)
                if (match(map.GetCell(x, z))) n++;
            return n;
        }

        [Test]
        public void Ilot_ParsesDimensionsSpawnsAndBlocks()
        {
            var map = ArenaMap.Parse(IlotJson());

            Assert.AreEqual("ilot", map.Id);
            Assert.AreEqual(14, map.Width);
            Assert.AreEqual(14, map.Depth);
            Assert.AreEqual(4, map.Spawns.Count);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, map.Spawns.Select(s => s.Slot));
            Assert.IsTrue(map.Spawns.All(s => map.GetCell(s.X, s.Z).Kind == CellKind.Floor && map.GetCell(s.X, s.Z).Level == 0));

            Assert.AreEqual(8, Count(map, c => c.Kind == CellKind.Cover), "4 covers of 2 blocks");
            Assert.AreEqual(8, Count(map, c => c.Kind == CellKind.Cover && c.Destructible));
            Assert.AreEqual(24, Count(map, c => c.Kind == CellKind.Wall && c.Bounces));
            Assert.AreEqual(8, Count(map, c => c.Kind == CellKind.Ramp));
            Assert.AreEqual(16, Count(map, c => c.Kind == CellKind.Floor && c.Level == 1), "4 x 4 mound");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, map.CollapseRings);
            Assert.AreEqual(CellKind.Void, map.GetCell(-1, 0).Kind, "outside the grid = void");
            Assert.AreEqual(new Vector3(2.5f, 0f, 2.5f), map.SpawnPosition(map.Spawns.First(s => s.Slot == 0)));
        }

        [Test]
        public void Ilot_BuildsBlocksAndSpawnPoints()
        {
            var map = ArenaMap.Parse(IlotJson());
            var origin = new Vector3(-7f, 0f, -7f);
            var result = ArenaBuilder.Build(map, origin);
            try
            {
                var blocks = result.Root.GetComponentsInChildren<ArenaBlock>();
                Assert.AreEqual(14 * 14 + 16, blocks.Count(b => b.Kind == CellKind.Floor), "one unit block per cell, two under the mound");
                Assert.AreEqual(8, blocks.Count(b => b.Kind == CellKind.Cover && b.Destructible));
                Assert.AreEqual(24, blocks.Count(b => b.Kind == CellKind.Wall));
                Assert.IsTrue(blocks.All(b => b.GetComponent<Collider>() != null));

                Assert.AreEqual(4, result.SpawnsBySlot.Length);
                Assert.Less(Vector3.Distance(origin + new Vector3(2.5f, 0f, 2.5f), result.SpawnsBySlot[0].position), 1e-4f);
                Assert.Less(Vector3.Distance(origin + new Vector3(11.5f, 0f, 11.5f), result.SpawnsBySlot[2].position), 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(result.Root.gameObject);
            }
        }

        [Test]
        public void Parse_RejectsAnotherFormatVersion()
        {
            var json = IlotJson().Replace("\"formatVersion\": 1", "\"formatVersion\": 3");
            Assert.Throws<FormatException>(() => ArenaMap.Parse(json));
        }

        [Test]
        public void Parse_RejectsACharacterMissingFromTheLegend()
        {
            var json = IlotJson().Replace("\"0000wwwwww0000\"", "\"0000wwXwww0000\"");
            Assert.Throws<FormatException>(() => ArenaMap.Parse(json));
        }
    }
}
