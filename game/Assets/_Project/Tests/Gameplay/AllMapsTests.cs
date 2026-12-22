using System.IO;
using System.Linq;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.MapArt;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Every map of Resources/Maps: fair spawns on solid ground, linked on foot, a sudden death that leaves an island.</summary>
    public sealed class AllMapsTests
    {
        static string[] Ids => Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Resources/Maps"), "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();
        static ArenaMap Map(string id) => ArenaMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Maps/" + id + ".json")));

        [Test]
        public void Spawns_StandOnSolidGround_AndAreLinkedOnFoot([ValueSource(nameof(Ids))] string id)
        {
            var map = Map(id);
            var t = ArenaTerrain.Build(map);
            Assert.AreEqual(4, map.Spawns.Count);
            var spawns = map.Spawns.Select(s => new Vector2Int(s.X, s.Z)).ToArray();
            for (int i = 0; i < 4; i++)
            {
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++) Assert.IsTrue(RueMapTests.Stand(t, spawns[i].x + dx, spawns[i].y + dz, out _), $"spawn {i}: free ground all around");
                for (int j = 0; j < 4; j++) if (i != j) RueMapTests.AssertWalks(t, Tuning(), spawns[i], spawns[j]);
            }
        }

        [Test]
        public void Spawns_StayLinked_WhenEverythingIsBroken([ValueSource(nameof(Ids))] string id)
        {
            var map = Map(id);
            var t = ArenaTerrain.Build(map);
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++) t.DestroyBlock(x, z);
            var around = RueMapTests.Flood(t, new Vector2Int(map.Spawns[0].X, map.Spawns[0].Z));
            foreach (var s in map.Spawns) Assert.IsTrue(around.ContainsKey(new Vector2Int(s.X, s.Z)), "spawn " + s.Slot);
        }

        [Test]
        public void SuddenDeath_DropsEachZone_AndLeavesAnIsland([ValueSource(nameof(Ids))] string id)
        {
            var map = Map(id);
            var t = ArenaTerrain.Build(map);
            var round = ScriptableObject.CreateInstance<RoundTuning>();
            float end = round.suddenDeathStart + (map.CollapseRings.Count - 1) * (float.IsNaN(map.CollapseInterval) ? round.ringInterval : map.CollapseInterval) + (float.IsNaN(map.CollapseAnnounce) ? round.ringAnnounceLead : map.CollapseAnnounce);
            Assert.Less(end, round.hardCapSeconds, "the last zone falls before the round is cut");
            foreach (int zone in map.CollapseRings) Assert.Greater(t.CollapseRing(zone), 0, "zone " + zone);
            var left = Enumerable.Range(0, map.Width * map.Depth).Select(i => new Vector2Int(i % map.Width, i / map.Width)).Where(c => RueMapTests.Stand(t, c.x, c.y, out _)).ToArray();
            Assert.GreaterOrEqual(left.Length, 16, "an island is left, 4 x 4 m at least");
        }

        [Test]
        public void DrawnMaps_KnowEveryLook([ValueSource(nameof(Ids))] string id)
        {
            var map = Map(id);
            var theme = MapTheme.Get(map.View);
            if (theme == null) Assert.Ignore("plain blocks");
            var objects = new[] { "crate", "jar", "bell", "bollard", "capstan", "cocoon", "crystal", "mast", "hidden", "plaster", "plaster2", "wood" };
            var painted = theme.Rows.Select(r => r.Paint).ToArray();
            foreach (var paint in theme.Ground.Values) CollectionAssert.Contains(painted, paint);
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    var c = map.GetCell(x, z);
                    if (c.Kind == CellKind.Void || c.Look == null) continue;
                    Assert.IsTrue(theme.Ground.ContainsKey(c.Look) || objects.Contains(c.Look), $"{c.Look} in {x}, {z}");
                }
        }
    }
}
