using System;
using System.Collections;
using System.IO;
using System.Linq;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Level;
using CanapRena.MapArt;
using CanapRena.Match;
using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// Every map of Resources/Maps, picked by MatchSettings.MapId in the same scene: four players start apart, everybody is in view,
    /// and the sudden death ends the round. MAP_CAPTURE = folder: one wide and one close picture per map. MAP_PERF: see Perf.
    /// </summary>
    public class MapMatchTests : MatchTestBase
    {
        const string ScenePath = "Assets/_Project/Scenes/Dev/RueTest.unity";

        static string[] Maps => Resources.LoadAll<TextAsset>("Maps").Select(t => t.name).OrderBy(n => n).ToArray();
        static string[] DrawnMaps => Maps.Where(n => n != "ILOT").ToArray();

        string _map;
        protected override string CaptureFolder
        {
            get
            {
                string root = Environment.GetEnvironmentVariable("MAP_CAPTURE");
                return string.IsNullOrEmpty(root) ? null : Path.Combine(root, _map.ToLowerInvariant());
            }
        }

        [TearDown]
        public void ForgetTheChoice()
        {
            MatchSettings.Reset();
            Time.timeScale = 1f;
        }

        /// <summary>Running on earth, wood or wax: the steps are those of the cell under the feet. Silent: the listener is at zero.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator Steps_SoundLikeTheFloor([Values("DRAGON", "EPAVE", "RUCHE")] string id)
        {
            _map = id;
            MatchSettings.MapId = id;
            AudioListener.volume = 0f;
            foreach (var old in Object.FindObjectsByType<SfxPlayer>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            var pads = new Gamepad[3];
            yield return StartMatch(ScenePath, pads);
            var player = new GameObject("SfxPlayer (test)").AddComponent<SfxPlayer>();
            var map = ArenaMap.Parse(Resources.Load<TextAsset>("Maps/" + id).text);
            var sim = GameplayWorldHost.Instance.World.Players[1];
            int right = 0;
            string wrong = null;
            void OnSound(string clip, float volume, float delay)
            {
                if (!clip.StartsWith("pas_")) return;
                if (SfxPlayer.StepClips(StepGround.At(map, sim.Position)).Contains(clip)) right++;
                else wrong = $"{clip} at {sim.Position}";
            }
            SfxPlayer.Started += OnSound;
            try
            {
                yield return new WaitForSeconds(1f);
                for (int i = 0; i < 8 && right < 4; i++)
                {
                    Set(pads[0].leftStick, i % 2 == 0 ? Vector2.right : Vector2.left);
                    yield return new WaitForSeconds(0.7f);
                }
                Set(pads[0].leftStick, Vector2.zero);
                Assert.IsNull(wrong);
                Assert.GreaterOrEqual(right, 4, "steps are heard");
                Assert.AreNotEqual(StepSurface.Stone, StepGround.At(map, sim.Position));
            }
            finally
            {
                SfxPlayer.Started -= OnSound;
                Object.Destroy(player.gameObject);
            }
            yield return Unload();
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Round_FromTheSpawns_ToTheEndOfTheSuddenDeath([ValueSource(nameof(Maps))] string id)
        {
            _map = id;
            MatchSettings.MapId = id;
            var map = ArenaMap.Parse(Resources.Load<TextAsset>("Maps/" + id).text);
            Assert.IsNotEmpty(map.Name);
            yield return StartMatch(ScenePath, new Gamepad[3]);
            var host = Object.FindFirstObjectByType<MatchHost>();
            var world = GameplayWorldHost.Instance.World;
            Assert.AreEqual(map.Width, host.Terrain.Width, "the picked map is the one played");
            Assert.AreEqual(map.Depth, host.Terrain.Depth);
            Assert.AreEqual(4, world.Players.Count);
            var homes = world.Players.Select(p => p.Position).ToArray();
            foreach (var p in world.Players)
                Assert.IsTrue(map.Spawns.Any(s => Vector3.Distance(map.SpawnPosition(s), p.Position) < 0.3f), $"player {p.Id} stands on a spawn, not at {p.Position}");
            Assert.AreEqual(4, homes.Select(Vector3Int.FloorToInt).Distinct().Count());

            yield return new WaitForSeconds(1.5f);
            foreach (var p in world.Players)
            {
                var v = Camera.main.WorldToViewportPoint(p.Position + Vector3.up);
                Assert.That(v.x, Is.InRange(0.01f, 0.99f), $"player {p.Id} in view");
                Assert.That(v.y, Is.InRange(0.01f, 0.99f), $"player {p.Id} in view");
            }
            if (!string.IsNullOrEmpty(CaptureFolder)) yield return Pictures(host, world, map, homes);

            float old = Time.timeScale;
            Time.timeScale = 8f;
            yield return Until(() => host.Round.Phase == RoundPhase.SuddenDeath, 60f);
            Assert.AreEqual(RoundPhase.SuddenDeath, host.Round.Phase);
            Assert.AreEqual(4, world.Players.Count(p => p.State == PlayerLifeState.Alive), "nobody falls before the sudden death");
            // everybody on the cell that falls last: the whole sudden death has to run
            var last = Enumerable.Range(0, map.Width * map.Depth).Select(i => new Vector2Int(i % map.Width, i / map.Width))
                .Where(c => map.GetCell(c.x, c.y).Kind == CellKind.Floor && !map.CollapseRings.Contains(map.RingOf(c.x, c.y))).ToArray();
            Assert.IsNotEmpty(last, "an island is left");
            foreach (var p in world.Players)
            {
                var c = last[(p.Id * 7) % last.Length];
                p.Teleport(new Vector3(c.x + 0.5f, map.GetCell(c.x, c.y).Level, c.y + 0.5f));
            }
            yield return Until(() => host.Round.RingsCollapsed == map.CollapseRings.Count, 60f);
            Assert.AreEqual(map.CollapseRings.Count, host.Round.RingsCollapsed, "every zone falls");
            Assert.AreEqual(4, world.Players.Count(p => p.State == PlayerLifeState.Alive), "the last island holds");
            if (!string.IsNullOrEmpty(CaptureFolder))
            {
                Time.timeScale = 1f;
                yield return new WaitForSeconds(3f);
                yield return Shot("4-derniere-zone");
                Time.timeScale = 8f;
            }
            foreach (var p in world.Players) if (p.Id != world.Players[0].Id) p.Teleport(new Vector3(-3f, 2f, -3f));
            yield return Until(() => host.Round.Phase == RoundPhase.RoundEnd, 20f);
            Assert.AreEqual(RoundPhase.RoundEnd, host.Round.Phase, "the round ends");
            yield return Until(() => host.Round.RoundNumber == 2 && host.Round.Phase == RoundPhase.Active, 60f);
            Assert.AreEqual(RoundPhase.Active, host.Round.Phase, "the next round starts on the whole map");
            Time.timeScale = old;
            yield return null;
            Assert.IsFalse(Enumerable.Range(0, map.Width * map.Depth).Any(i => ((GridTerrain)host.Terrain).IsCollapsed(i % map.Width, i / map.Width)));
            var view = Object.FindFirstObjectByType<StreetView>();
            if (view != null)
                foreach (Transform t in view.transform)
                    if (t.name.StartsWith("Zone")) Assert.IsTrue(t.gameObject.activeSelf && t.localPosition.magnitude < 0.001f, t.name);
            yield return Unload();
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator UnknownMap_KeepsTheOneOfTheScene()
        {
            _map = "RUE";
            MatchSettings.MapId = "NOWHERE";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown map"));
            yield return StartMatch(ScenePath, new Gamepad[3]);
            Assert.AreEqual(37, Object.FindFirstObjectByType<MatchHost>().Terrain.Width);
            yield return Unload();
        }

        IEnumerator Pictures(MatchHost host, GameplayWorld world, ArenaMap map, Vector3[] homes)
        {
            // wide: one player at each end of the map
            var ends = Enumerable.Range(0, map.Width * map.Depth).Select(i => new Vector2Int(i % map.Width, i / map.Width)).Where(c => map.GetCell(c.x, c.y).Kind == CellKind.Floor).ToArray();
            var far = new[] { ends.OrderBy(c => c.x).First(), ends.OrderBy(c => c.x).Last(), ends.OrderBy(c => c.y).First(), ends.OrderBy(c => c.y).Last() };
            for (int i = 0; i < 4; i++) world.Players[i].Teleport(new Vector3(far[i].x + 0.5f, map.GetCell(far[i].x, far[i].y).Level, far[i].y + 0.5f));
            yield return new WaitForSeconds(1.6f);
            yield return Shot("1-large");
            world.Players[0].Teleport(homes[0]);
            // close: everybody around the first spawn
            var t = (GridTerrain)host.Terrain;
            var near = Enumerable.Range(0, map.Width * map.Depth).Select(i => new Vector2Int(i % map.Width, i / map.Width))
                .Where(c => map.GetCell(c.x, c.y).Kind == CellKind.Floor)
                .OrderBy(c => Mathf.Abs((new Vector2(c.x + 0.5f, c.y + 0.5f) - new Vector2(homes[0].x, homes[0].z)).magnitude - 2.5f)).ToArray();
            for (int i = 1; i < 4; i++) world.Players[i].Teleport(new Vector3(near[i * 3].x + 0.5f, map.GetCell(near[i * 3].x, near[i * 3].y).Level, near[i * 3].y + 0.5f));
            yield return new WaitForSeconds(1.6f);
            yield return Shot("2-proche");
            for (int i = 1; i < 4; i++) world.Players[i].Teleport(homes[i]);
            // what breaks, breaks: one explosion on a cell out of seven, then the map is whole again at the next round
            for (int i = 0; i < map.Width * map.Depth; i++)
            {
                int x = i % map.Width, z = i / map.Width;
                if ((x * 5 + z * 11) % 29 != 0 || t.KindAt(x, z) != TerrainCellKind.Block) continue;
                if (homes.Any(h => Vector2.Distance(new Vector2(h.x, h.z), new Vector2(x, z)) < 5f)) continue; // nobody is hurt
                world.Spawn(new CanapRena.Core.Augmentations.SpawnRequest { OwnerId = world.Players[0].Id, Kind = CanapRena.Core.Augmentations.OffensiveKind.Explosion, Position = new Vector3(x + 0.5f, 0f, z + 0.5f), Radius = 1.6f });
                yield return null;
            }
            yield return new WaitForSeconds(1.6f);
            yield return Shot("3-casse");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Perf_Map([ValueSource(nameof(DrawnMaps))] string id)
        {
            _map = id;
            MatchSettings.MapId = id;
            yield return Perf(ScenePath, id);
        }
    }
}
