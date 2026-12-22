using System.Collections.Generic;
using System.IO;
using System.Linq;
using CanapRena.Level;
using CanapRena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.VFX
{
    public class StepGroundTests
    {
        static string Folder => Path.Combine(Application.dataPath, "_Project/Resources/Maps");
        static string[] Ids => Directory.GetFiles(Folder, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();
        static ArenaMap Map(string id) => ArenaMap.Parse(File.ReadAllText(Path.Combine(Folder, id + ".json")));

        [Test]
        public void EveryFloorOfTheEightMaps_IsSorted()
        {
            Assert.AreEqual(8, Ids.Length);
            foreach (string id in Ids)
            {
                var map = Map(id);
                for (int z = 0; z < map.Depth; z++)
                    for (int x = 0; x < map.Width; x++)
                    {
                        var c = map.GetCell(x, z);
                        if (c.Kind == CellKind.Floor || c.Kind == CellKind.Ramp) Assert.IsTrue(StepGround.TryOf(c.Look, out _), $"{id} ({x},{z}): look '{c.Look}' has no steps");
                        if (c.Ground != null) Assert.IsTrue(StepGround.TryOf(c.Ground, out _), $"{id} ({x},{z}): ground '{c.Ground}' has no steps");
                    }
            }
        }

        [Test]
        public void EverySurface_HasItsOwnFiveSteps()
        {
            var seen = new HashSet<string>();
            foreach (StepSurface s in System.Enum.GetValues(typeof(StepSurface)))
            {
                var names = SfxPlayer.StepClips(s);
                Assert.AreEqual(5, names.Length, s.ToString());
                foreach (string n in names)
                {
                    StringAssert.StartsWith("pas_", n);
                    Assert.IsTrue(seen.Add(n), n + " is used twice");
                    Assert.IsNotNull(Resources.Load<AudioClip>("Sfx/" + n), n);
                }
            }
            StringAssert.StartsWith("pas_terre", SfxPlayer.StepClips(StepSurface.Soil)[0]);
            StringAssert.StartsWith("pas_cire", SfxPlayer.StepClips(StepSurface.Wax)[0]);
        }

        [TestCase("DRAGON", CellKind.Floor, "soil", StepSurface.Soil)]
        [TestCase("DRAGON", CellKind.Ramp, "grass", StepSurface.Grass)]
        [TestCase("DRAGON", CellKind.Cover, "earth", StepSurface.Soil)]
        [TestCase("EPAVE", CellKind.Floor, "deck", StepSurface.Wood)]
        [TestCase("EPAVE", CellKind.Ramp, "deck", StepSurface.Wood)]
        [TestCase("EPAVE", CellKind.Floor, "hold", StepSurface.Wood)]
        [TestCase("EPAVE", CellKind.Cover, "crate", StepSurface.Wood)]
        [TestCase("BARRAGE", CellKind.Floor, "brick", StepSurface.Stone)]
        [TestCase("BARRAGE", CellKind.Ramp, "crown", StepSurface.Stone)]
        [TestCase("BARRAGE", CellKind.Floor, "moss", StepSurface.Grass)]
        [TestCase("CARRIERE", CellKind.Ramp, "slate", StepSurface.Stone)]
        [TestCase("MAIN", CellKind.Floor, "clay", StepSurface.Clay)]
        [TestCase("MAIN", CellKind.Ramp, "clay", StepSurface.Clay)]
        [TestCase("RUCHE", CellKind.Floor, "comb", StepSurface.Wax)]
        [TestCase("RUCHE", CellKind.Cover, "wax", StepSurface.Wax)]
        [TestCase("RUE", CellKind.Ramp, null, StepSurface.Stone)]
        [TestCase("RUE", CellKind.Floor, "wood", StepSurface.Wood)]
        [TestCase("RUE", CellKind.Cover, "crate", StepSurface.Stone)]
        [TestCase("ILOT", CellKind.Floor, null, StepSurface.Stone)]
        public void TheCellUnderTheFeet_GivesItsSurface(string id, CellKind kind, string look, StepSurface expected)
        {
            var map = Map(id);
            int found = 0;
            for (int z = 0; z < map.Depth; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    var c = map.GetCell(x, z);
                    if (c.Kind != kind || c.Look != look) continue;
                    if (look != "wood" && map.Roofs.Any(r => x >= r.X0 && x <= r.X1 && z >= r.Z0 && z <= r.Z1)) continue; // planks in the houses
                    found++;
                    Assert.AreEqual(expected, StepGround.At(map, new Vector3(x + 0.02f, c.Level, z + 0.98f)), $"({x},{z})");
                }
            Assert.Greater(found, 0);
        }

        [Test]
        public void NoMap_Outside_OrUnknown_IsStone()
        {
            Assert.AreEqual(StepSurface.Stone, StepGround.At(null, Vector3.zero));
            Assert.AreEqual(StepSurface.Stone, StepGround.At(Map("DRAGON"), new Vector3(-0.5f, 0f, -0.5f)));
            Assert.IsFalse(StepGround.TryOf("lava", out var s));
            Assert.AreEqual(StepSurface.Stone, s);
        }

        [Test]
        public void TheSevenThemes_Load_Stream_AndAreCredited()
        {
            var fights = Resources.LoadAll<AudioClip>(CanapRena.Core.GameOptions.FightMusic);
            Assert.AreEqual(6, fights.Length);
            var menu = Resources.Load<AudioClip>(CanapRena.Core.GameOptions.MenuMusic);
            Assert.IsNotNull(menu);
            string credits = File.ReadAllText(Path.Combine(Application.dataPath, "../../CREDITS.md"));
            foreach (var clip in fights.Append(menu))
            {
                Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType, clip.name);
                Assert.Greater(clip.length, 60f, clip.name);
                Debug.Log($"[Music] {clip.name} {clip.samples} samples at {clip.frequency}");
                StringAssert.Contains(clip.name + ".ogg", credits);
            }
        }

        [Test]
        public void ThemePicker_OnePerRound_NeverTheSameTwiceInARow()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var picker = new ThemePicker(3, seed);
                var heard = new HashSet<int>();
                int before = picker.Current;
                for (int round = 0; round < 60; round++)
                {
                    int now = picker.Next();
                    Assert.That(now, Is.InRange(0, 2));
                    Assert.AreNotEqual(before, now, $"seed {seed}, round {round}");
                    heard.Add(before = now);
                }
                Assert.AreEqual(3, heard.Count, "all of them are heard");
            }
            var alone = new ThemePicker(1, 0);
            Assert.AreEqual(0, alone.Next());
            Assert.AreEqual(0, alone.Next(), "a single theme goes on");
            Assert.AreEqual(-1, new ThemePicker(0, 0).Next(), "no fight theme");
        }
    }
}
