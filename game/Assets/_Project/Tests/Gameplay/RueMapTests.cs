using System.Collections.Generic;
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
    /// <summary>The lantern street played by the real simulation: spawns, every way on foot, doors, crates, roofs, bells, sudden death.</summary>
    public sealed class RueMapTests
    {
        const float Body = 1.8f, Step = 0.4f;

        static ArenaMap Map() => ArenaMap.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Maps/RUE.json")));

        internal static bool Stand(GridTerrain t, int x, int z, out float y)
            => t.TryGetGroundHeight(x + 0.5f, z + 0.5f, out y) && t.KindAt(x, z) != TerrainCellKind.Block && !t.IsBlocked(x, z, y + Step, y + Body, out _);

        // Cells next to each other are linked when the ground is (nearly) continuous across their edge.
        static bool Linked(GridTerrain t, Vector2Int a, Vector2Int b)
        {
            if (!Stand(t, a.x, a.y, out _) || !Stand(t, b.x, b.y, out _)) return false;
            Vector2 edge = new Vector2(a.x + b.x + 1, a.y + b.y + 1) * 0.5f, d = (Vector2)(b - a) * 0.01f;
            t.TryGetGroundHeight(edge.x - d.x, edge.y - d.y, out float ya);
            t.TryGetGroundHeight(edge.x + d.x, edge.y + d.y, out float yb);
            return Mathf.Abs(ya - yb) < Step;
        }

        internal static Dictionary<Vector2Int, Vector2Int> Flood(GridTerrain t, Vector2Int from)
        {
            var parent = new Dictionary<Vector2Int, Vector2Int> { { from, from } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    if (parent.ContainsKey(c + d) || !Linked(t, c, c + d)) continue;
                    parent[c + d] = c;
                    queue.Enqueue(c + d);
                }
            }
            return parent;
        }

        internal static void AssertWalks(GridTerrain t, PlayerTuning tuning, Vector2Int from, Vector2Int to)
        {
            var parent = Flood(t, from);
            Assert.IsTrue(parent.ContainsKey(to), $"no way from {from} to {to}");
            var path = new List<Vector2Int>();
            for (var c = to; c != from; c = parent[c]) path.Insert(0, c);
            var world = World();
            world.Terrain = t;
            Stand(t, from.x, from.y, out float y);
            var p = world.AddPlayer(tuning, new Vector3(from.x + 0.5f, y, from.y + 0.5f));
            foreach (var c in path)
            {
                int ticks = 0;
                Vector2 Away() => new Vector2(c.x + 0.5f - p.Position.x, c.y + 0.5f - p.Position.z);
                while (Away().magnitude > 0.12f && ticks++ < 100)
                {
                    var dir = Vector2.ClampMagnitude(Away() * 4f, 1f);
                    if (dir.magnitude < 0.4f) dir = dir.normalized * 0.4f;
                    Run(world, 1, (k, id) => Move(dir.x, dir.y));
                }
                Assert.Less(ticks, 100, $"stuck at {p.Position} on the way to cell {c} ({from} -> {to})");
                Assert.AreEqual(PlayerLifeState.Alive, p.State);
            }
            Stand(t, to.x, to.y, out float end);
            Assert.AreEqual(end, p.Position.y, 0.15f);
        }

        [Test]
        public void EveryCell_IsReachable_FromEverySpawn()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            Assert.AreEqual(4, map.Spawns.Count);
            int walkable = 0;
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                    if (Stand(t, x, z, out _)) walkable++;
            foreach (var s in map.Spawns) Assert.AreEqual(walkable, Flood(t, new Vector2Int(s.X, s.Z)).Count, "spawn " + s.Slot);
        }

        [Test]
        public void APlayer_WalksBetweenAllSpawns_AndIntoEveryHouse()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            var tuning = Tuning();
            var spawns = map.Spawns.Select(s => new Vector2Int(s.X, s.Z)).ToArray();
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    if (i != j) AssertWalks(t, tuning, spawns[i], spawns[j]);
            foreach (var r in map.Roofs)
            {
                var inside = new Vector2Int((r.X0 + r.X1) / 2, (r.Z0 + r.Z1 + 1) / 2);
                AssertWalks(t, tuning, spawns[0], inside);
                AssertWalks(t, tuning, inside, spawns[1]);
            }
        }

        [Test]
        public void Roof_FallsWithItsWall_AndComesBackWithTheRound()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            var r = map.Roofs[0];
            int x = (r.X0 + r.X1) / 2;
            Assert.IsTrue(t.HasRoof(x, r.Z1));
            Assert.IsTrue(t.DestroyBlock(x, r.Z1));
            Assert.IsFalse(t.HasRoof(x, r.Z1), "the slice above the hole falls");
            Assert.IsTrue(t.HasRoof(r.X0, r.Z0), "the rest of the roof holds");
            t.Reset();
            Assert.IsTrue(t.HasRoof(x, r.Z1));
        }

        [Test]
        public void Bells_Bounce_AndNeverBreak()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            int bells = 0;
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    var c = map.GetCell(x, z);
                    if (c.Look != "bell") continue;
                    bells++;
                    Assert.IsTrue(t.IsBlocked(x, z, c.Level + 0.1f, c.Level + 0.9f, out bool bounces));
                    Assert.IsTrue(bounces);
                    Assert.IsFalse(t.DestroyBlock(x, z));
                }
            Assert.Greater(bells, 0);
        }

        [Test]
        public void Objects_AreDrawnOnTheCellsTheyBlock()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            var meshes = new StreetMeshes(map, MapTheme.Get("lanterns"));
            const float over = 0.07f; // the lip of a bell
            int crates = 0;
            foreach (var p in meshes.Props.Where(p => p.Roof < 0))
            {
                var shape = meshes.Objects(p, t).Positions;
                Assert.IsNotEmpty(shape, p.Look);
                foreach (var v in shape)
                    Assert.IsTrue(v.x > p.X0 - over && v.x < p.X1 + 1 + over && v.z > p.Z0 - over && v.z < p.Z1 + 1 + over && v.y > p.Level - over, $"{p.Look} {v}");
                if (p.Look != "crate") continue;
                crates++;
                Assert.AreEqual(p.Level + 1f, shape.Max(v => v.y), 0.1f, "a crate is drawn as high as it stops spells");
                int cell = p.Cells[0], x = cell % map.Width, z = cell / map.Width;
                Assert.IsTrue(t.DestroyBlock(x, z));
                Assert.IsFalse(meshes.Objects(p, t).Positions.Any(v => v.x > x + 0.2f && v.x < x + 0.8f && v.z > z - over && v.z < z + 1 + over), "a broken crate is gone");
                Assert.AreEqual(p.Cells.Count > 1, meshes.Objects(p, t).Positions.Count > 0, "its neighbour stays");
            }
            Assert.Greater(crates, 0);
        }

        [Test]
        public void SuddenDeath_LowerStreetFirst_AlwaysTimeToLeave()
        {
            var map = Map();
            var t = ArenaTerrain.Build(map);
            var speed = Tuning().moveSpeed;
            Assert.AreEqual(4, map.CollapseRings.Take(4).Count(z => z <= 3), "zones 0 to 3 = lower street");
            foreach (int zone in map.CollapseRings)
            {
                // distance in cells from each cell of the zone to the nearest one that stays
                var left = new Queue<(Vector2Int c, int d)>();
                var seen = new HashSet<Vector2Int>();
                for (int z = 0; z < map.Depth; z++)
                    for (int x = 0; x < map.Width; x++)
                        if (map.RingOf(x, z) != zone && Stand(t, x, z, out _)) { left.Enqueue((new Vector2Int(x, z), 0)); seen.Add(new Vector2Int(x, z)); }
                int stay = seen.Count, worst = 0, reached = 0;
                while (left.Count > 0)
                {
                    var (c, d) = left.Dequeue();
                    foreach (var o in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                        if (!seen.Contains(c + o) && Linked(t, c, c + o)) { seen.Add(c + o); left.Enqueue((c + o, d + 1)); worst = Mathf.Max(worst, d + 1); reached++; }
                }
                int inZone = 0;
                for (int z = 0; z < map.Depth; z++)
                    for (int x = 0; x < map.Width; x++) if (map.RingOf(x, z) == zone && Stand(t, x, z, out _)) inZone++;
                Assert.AreEqual(inZone, reached, $"zone {zone}: a cell has no way out");
                Assert.Less(worst / speed, map.CollapseAnnounce + 0.4f, $"zone {zone}: {worst} m to leave"); // right angles: an upper bound
                Assert.Greater(t.CollapseRing(zone), 0);
            }
            Assert.IsTrue(Enumerable.Range(0, map.Width * map.Depth).Any(i => Stand(t, i % map.Width, i / map.Width, out _)), "an island is left");
        }
    }
}
