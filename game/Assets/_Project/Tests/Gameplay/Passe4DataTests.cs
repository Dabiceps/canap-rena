using System.IO;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 4, lot données (dev B): Rempart, Foreuse, Pont de glace. Real assets, a StatSheet and a recording terrain world: no simulation.
    /// Per-level durations (+1 s per level) are a choice of dev B: the GDD gives no per-level gain for these three lines.
    /// </summary>
    public sealed class Passe4DataTests
    {
        const float Tol = 1e-3f;

        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static AugmentationLoadout Own(int ownerId, StatSheet stats, RecordingTerrainWorld world, params string[] ids)
        {
            var loadout = new AugmentationLoadout(ownerId, stats, world);
            foreach (var id in ids) loadout.Acquire(Aug(id));
            return loadout;
        }

        static TriggerArgs Args(AugTag tags, Vector3 position, Vector3 direction)
            => new TriggerArgs { SubjectTags = tags, SubjectId = 1, TargetId = -1, Position = position, Direction = direction };

        [Test]
        public void Rempart_OnImpact_PlacesOnePillar_6s_Max3_OneCell()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(2, new StatSheet(), world, "AUG_TERRAIN_PILLAR");
            var at = new Vector3(4.5f, 0f, 3.5f);
            loadout.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, at, Vector3.right));
            Assert.AreEqual(1, world.Placements.Count);
            var p = world.Placements[0];
            Assert.AreEqual(2, p.OwnerId);
            Assert.AreEqual(TemporaryKind.Pillar, p.Kind);
            Assert.AreEqual(6f, p.Seconds, Tol);
            Assert.AreEqual(3, p.MaxPerOwner);
            Assert.AreEqual(0f, p.LineLength, Tol);
            Assert.AreEqual(at, p.Position);
            Assert.AreEqual(Vector3.right, p.Direction);
        }

        [Test]
        public void Rempart_Level2And3_LastOneSecondLongerPerLevel()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(0, new StatSheet(), world, "AUG_TERRAIN_PILLAR", "AUG_TERRAIN_PILLAR");
            loadout.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, Vector3.zero, Vector3.forward));
            Assert.AreEqual(7f, world.Placements[0].Seconds, Tol);
            Assert.AreEqual(3, world.Placements[0].MaxPerOwner, "max does not grow");
            loadout.Acquire(Aug("AUG_TERRAIN_PILLAR"));
            loadout.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, Vector3.zero, Vector3.forward));
            Assert.AreEqual(8f, world.Placements[1].Seconds, Tol);
        }

        [Test]
        public void Rempart_NothingOnOtherTriggers()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(0, new StatSheet(), world, "AUG_TERRAIN_PILLAR");
            var args = Args(AugTag.PROJ | AugTag.DASH, Vector3.zero, Vector3.forward);
            loadout.Dispatch(TriggerKind.OnDash, args);
            loadout.Dispatch(TriggerKind.OnHit, args);
            loadout.Dispatch(TriggerKind.OnKill, args);
            loadout.Dispatch(TriggerKind.OnDashEnd, args);
            Assert.AreEqual(0, world.Placements.Count);
        }

        [Test]
        public void PontDeGlace_OnDash_PlacesSlabs_4s_Line4m()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(1, new StatSheet(), world, "AUG_TERRAIN_ICEBRIDGE");
            var from = new Vector3(2f, 0f, 2f);
            loadout.Dispatch(TriggerKind.OnDash, Args(AugTag.DASH, from, Vector3.forward));
            Assert.AreEqual(1, world.Placements.Count);
            var p = world.Placements[0];
            Assert.AreEqual(1, p.OwnerId);
            Assert.AreEqual(TemporaryKind.Slab, p.Kind);
            Assert.AreEqual(4f, p.Seconds, Tol);
            Assert.AreEqual(4f, p.LineLength, Tol);
            Assert.AreEqual(12, p.MaxPerOwner);
            Assert.AreEqual(from, p.Position);
            Assert.AreEqual(Vector3.forward, p.Direction);
        }

        [Test]
        public void PontDeGlace_OnlyAtTheDash_NotOnImpact()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(1, new StatSheet(), world, "AUG_TERRAIN_ICEBRIDGE");
            loadout.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, Vector3.zero, Vector3.forward));
            loadout.Dispatch(TriggerKind.OnDashEnd, Args(AugTag.DASH, Vector3.zero, Vector3.forward));
            loadout.Dispatch(TriggerKind.OnDash, Args(AugTag.PROJ, Vector3.zero, Vector3.forward));
            Assert.AreEqual(0, world.Placements.Count, "subject filter DASH, trigger OnDash");
        }

        [Test]
        public void PontDeGlace_Level2_5s()
        {
            var world = new RecordingTerrainWorld();
            var loadout = Own(1, new StatSheet(), world, "AUG_TERRAIN_ICEBRIDGE", "AUG_TERRAIN_ICEBRIDGE");
            loadout.Dispatch(TriggerKind.OnDash, Args(AugTag.DASH, Vector3.zero, Vector3.forward));
            Assert.AreEqual(5f, world.Placements[0].Seconds, Tol);
            Assert.AreEqual(4f, world.Placements[0].LineLength, Tol);
        }

        [Test]
        public void Foreuse_DrillBlocksIsOneAfterAcquire_ZeroOtherwise()
        {
            var stats = new StatSheet();
            stats.SetBase(StatIds.DrillBlocks, 0f);
            Assert.AreEqual(0f, stats.Get(StatIds.DrillBlocks), Tol);
            Own(0, stats, null, "AUG_TERRAIN_DRILL");
            Assert.AreEqual(1f, stats.Get(StatIds.DrillBlocks), Tol);
            var other = new StatSheet();
            other.SetBase(StatIds.DrillBlocks, 0f);
            Own(1, other, null, "AUG_TERRAIN_PILLAR");
            Assert.AreEqual(0f, other.Get(StatIds.DrillBlocks), Tol, "another augmentation does not drill");
        }

        [Test]
        public void TwoPlayers_DoNotMixTheirCalls()
        {
            var world = new RecordingTerrainWorld();
            var a = Own(0, new StatSheet(), world, "AUG_TERRAIN_PILLAR");
            var b = Own(3, new StatSheet(), world, "AUG_TERRAIN_ICEBRIDGE");
            a.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, new Vector3(1f, 0f, 1f), Vector3.right));
            b.Dispatch(TriggerKind.OnDash, Args(AugTag.DASH, new Vector3(9f, 0f, 9f), Vector3.back));
            a.Dispatch(TriggerKind.OnDash, Args(AugTag.DASH, Vector3.zero, Vector3.forward));
            Assert.AreEqual(2, world.Placements.Count);
            Assert.AreEqual(0, world.Placements[0].OwnerId);
            Assert.AreEqual(TemporaryKind.Pillar, world.Placements[0].Kind);
            Assert.AreEqual(new Vector3(1f, 0f, 1f), world.Placements[0].Position);
            Assert.AreEqual(3, world.Placements[1].OwnerId);
            Assert.AreEqual(TemporaryKind.Slab, world.Placements[1].Kind);
            Assert.AreEqual(new Vector3(9f, 0f, 9f), world.Placements[1].Position);
        }

        [Test]
        public void Effect_WithoutTerrainWorld_DoesNothing()
        {
            var loadout = new AugmentationLoadout(0, new StatSheet(), null);
            loadout.Acquire(Aug("AUG_TERRAIN_PILLAR"));
            Assert.DoesNotThrow(() => loadout.Dispatch(TriggerKind.OnImpact, Args(AugTag.PROJ, Vector3.zero, Vector3.forward)));
        }

        static readonly (string id, string rarity, AugTag tags)[] Assets =
        {
            ("AUG_TERRAIN_PILLAR", "RAR_GOLD", AugTag.PROJ | AugTag.TERRAIN),
            ("AUG_TERRAIN_DRILL", "RAR_GOLD", AugTag.EXPLO | AugTag.TERRAIN),
            ("AUG_TERRAIN_ICEBRIDGE", "RAR_SILVER", AugTag.DASH | AugTag.TERRAIN | AugTag.FROST),
        };

        [Test]
        public void Assets_LoadWithRarityTagsAndTexts()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Texts/fr.json"));
            foreach (var (id, rarity, tags) in Assets)
            {
                var a = Aug(id);
                Assert.AreEqual(rarity, a.rarity.id, id);
                Assert.IsNotNull(a.family, id);
                Assert.IsNotEmpty(a.effects, id);
                Assert.AreEqual(tags, a.tags, id);
                Assert.IsTrue(a.tags.HasAll(AugTag.TERRAIN), id);
                Assert.AreEqual(id + ".name", a.nameKey);
                Assert.AreEqual(id + ".desc", a.descKey);
                StringAssert.Contains("\"" + a.nameKey + "\"", json, id + " name");
                StringAssert.Contains("\"" + a.descKey + "\"", json, id + " desc");
            }
        }

        [Test]
        public void IceBridgeText_DoesNotPromiseSliding_DrillTextSaysRadius()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Texts/fr.json"));
            int i = json.IndexOf("\"AUG_TERRAIN_ICEBRIDGE.desc\"");
            Assert.GreaterOrEqual(i, 0);
            string line = json.Substring(i, json.IndexOf('\n', i) - i);
            StringAssert.DoesNotContain("gliss", line);
            int j = json.IndexOf("\"AUG_TERRAIN_DRILL.desc\"");
            string drill = json.Substring(j, json.IndexOf('\n', j) - j);
            StringAssert.Contains("rayon", drill);
        }
    }
}
