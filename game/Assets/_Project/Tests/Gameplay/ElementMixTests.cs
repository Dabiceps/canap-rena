using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The elements mixing between spells in the map (KIT §6.2): one test per line of ElementMix.Rules.</summary>
    public sealed class ElementMixTests
    {
        const float Dt = GameplayTestFactory.Dt;

        struct Cast
        {
            public float At;
            public int Player, Slot;
            public Vector2 Aim;
        }

        static Cast At(float at, int player, int slot, float x, float z) => new Cast { At = at, Player = player, Slot = slot, Aim = new Vector2(x, z).normalized };

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail("missing spell " + id);
            return null;
        }

        static GameplayWorld World(out PlayerSimulation[] players, (string[] spells, float x, float z)[] who)
        {
            const int size = 20;
            var kinds = new TerrainCellKind[size * size];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            var world = GameplayTestFactory.World();
            world.Terrain = new GridTerrain(size, size, kinds, new int[size * size]);
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            players = new PlayerSimulation[who.Length];
            for (int i = 0; i < who.Length; i++)
            {
                players[i] = world.AddPlayer(tough, new Vector3(who[i].x, 0f, who[i].z));
                for (int s = 0; s < who[i].spells.Length; s++) if (who[i].spells[s] != null) players[i].Kit.SetSpell(s, Spell(who[i].spells[s]));
            }
            return world;
        }

        static void Play(GameplayWorld world, float seconds, params Cast[] casts)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                for (int p = 0; p < world.Players.Count; p++)
                {
                    var cmd = new PlayerCommand();
                    foreach (var c in casts)
                    {
                        if (c.Player != p || t != Mathf.RoundToInt(c.At / Dt)) continue;
                        cmd.Aim = c.Aim;
                        cmd.Spell = c.Slot == 0; cmd.Spell2 = c.Slot == 1;
                    }
                    if (cmd.Aim == Vector2.zero) cmd.Aim = new Vector2(0f, 1f);
                    world.SetCommand(p, cmd);
                }
                world.Step(Dt);
            }
        }

        static int CountZones(GameplayWorld world, AugTag all, AugTag none = AugTag.None)
        {
            int n = 0;
            foreach (var z in world.Zones) if (z.Active && (z.Tags & all) == all && (z.Tags & none) == AugTag.None) n++;
            return n;
        }

        // Fire zone (embers, range 7) at (9, 8) and a frost circle on the same ground.
        static GameplayWorld SteamWorld(out PlayerSimulation[] p, bool withPole)
        {
            var world = World(out p, new[]
            {
                (new[] { "SPELL_EMBERS" }, 9f, 1f),
                (new[] { "SPELL_COLD_CIRCLE" }, 11f, 8f),
                (new[] { "SPELL_POLE" }, 14f, 2.5f),
                (new string[0], 9f, 8f),
            });
            return world;
        }

        [Test]
        public void FrostOnTheGround_LeavesAPatch()
        {
            var world = World(out _, new[] { (new[] { "SPELL_COLD_CIRCLE" }, 9f, 8f) });
            Play(world, 0.3f, At(0.05f, 0, 0, 0, 1));
            Assert.AreEqual(1, CountZones(world, AugTag.FROST), "the circle freezes the ground under it");
        }

        [Test]
        public void FireAndFrostOnTheGround_MakeSteam()
        {
            var world = SteamWorld(out _, false);
            Play(world, 0.6f, At(0.05f, 0, 0, 0, 1), At(0.2f, 1, 0, 0, 1));
            Assert.GreaterOrEqual(CountZones(world, AugTag.STEAM), 1);
            Assert.AreEqual(0, CountZones(world, AugTag.FIRE), "the fire is gone");
            Assert.AreEqual(0, CountZones(world, AugTag.FROST), "the frost is gone");
        }

        [Test]
        public void Steam_SlowsWhoStandsInIt()
        {
            var world = SteamWorld(out var p, false);
            Play(world, 0.8f, At(0.05f, 0, 0, 0, 1), At(0.2f, 1, 0, 0, 1));
            Assert.IsTrue(p[3].Statuses.HasTag(AugTag.STEAM));
        }

        [Test]
        public void LightningInSteam_ElectrifiesTheWholeZone()
        {
            var world = SteamWorld(out var p, true);
            float before = 0f;
            Play(world, 0.7f, At(0.05f, 0, 0, 0, 1), At(0.2f, 1, 0, 0, 1));
            before = p[3].Health;
            Play(world, 2f, At(0.05f, 2, 0, -5, 5.5f));
            Assert.GreaterOrEqual(CountZones(world, AugTag.STEAM | AugTag.SHOCK), 1, "steam and electric");
            Assert.Less(p[3].Health, before - 1f, "the one standing in it takes it");
        }

        [Test]
        public void LightningOnTheIce_ElectrifiesIt()
        {
            var world = World(out var p, new[]
            {
                (new[] { "SPELL_COLD_CIRCLE" }, 9f, 8f),
                (new[] { "SPELL_POLE" }, 9f, 2.5f),
            });
            Play(world, 0.4f, At(0.05f, 0, 0, 0, 1));
            Play(world, 0.5f, At(0.05f, 1, 0, 0, 1));
            Assert.GreaterOrEqual(CountZones(world, AugTag.FROST | AugTag.SHOCK), 1);
        }

        [Test]
        public void FireOnAFrostWall_MeltsItIntoAPuddle_AndTheShotGoesThrough()
        {
            var world = World(out var p, new[]
            {
                (new[] { "SPELL_FIREBALL" }, 9f, 3f),
                (new[] { "SPELL_FROST_WALL" }, 11.2f, 8f),
                (new string[0], 9f, 13f),
            });
            Play(world, 0.1f, At(0.02f, 1, 0, -1, 0));
            Assert.AreEqual(TemporaryKind.Pillar, world.Terrain.TemporaryAt(9, 8), "the wall stands");
            Play(world, 1.5f, At(0.05f, 0, 0, 0, 1));
            Assert.AreEqual(TemporaryKind.None, world.Terrain.TemporaryAt(9, 7), "the wall melted where the fire passed");
            Assert.GreaterOrEqual(CountZones(world, AugTag.PUDDLE), 1, "a puddle is left");
            Assert.Less(p[2].Health, 1000f, "the shot went through and hit");
        }

        [Test]
        public void LightningNearAFrostWall_ElectrifiesIt()
        {
            var world = World(out _, new[]
            {
                (new[] { "SPELL_FROST_WALL" }, 11.2f, 8f),
                (new[] { "SPELL_POLE" }, 9f, 2.5f),
            });
            Play(world, 0.1f, At(0.02f, 0, 0, -1, 0));
            Play(world, 0.6f, At(0.05f, 1, 0, 0, 1));
            Assert.GreaterOrEqual(CountZones(world, AugTag.FROST | AugTag.SHOCK), 1);
        }

        [Test]
        public void AShotThroughAZone_TakesItsElement()
        {
            var world = World(out var p, new[]
            {
                (new[] { "SPELL_FIREBALL" }, 12f, 2f),
                (new[] { "SPELL_POLE" }, 15f, 2f),
                (new string[0], 12f, 12f),
            });
            Play(world, 1.5f, At(0.05f, 1, 0, -3, 6), At(0.3f, 0, 0, 0, 1));
            Assert.IsTrue(p[2].Statuses.HasTag(AugTag.FIRE), "hit by the fireball");
            Assert.IsTrue(p[2].Statuses.HasTag(AugTag.SHOCK), "and it came out electric");
        }

        [Test]
        public void TheWell_MixesTheElementsOfTheShotsThatCrossIt()
        {
            var world = World(out var p, new[]
            {
                (new[] { "SPELL_FIREBALL", "SPELL_ICE_SPIKE" }, 9f, 1f),
                (new[] { "SPELL_WELL" }, 13f, 2f),
                (new string[0], 9.6f, 12f), // the well bends the shots a little to the east
                (new string[0], 9.7f, 16f),
            });
            Play(world, 0.1f, At(0.02f, 1, 0, -4, 6));
            Play(world, 2.5f, At(0.05f, 0, 0, 0, 1), At(1.0f, 0, 1, 0, 1));
            Assert.IsTrue(p[3].Statuses.HasTag(AugTag.FROST), "the spike's own element");
            Assert.IsTrue(p[3].Statuses.HasTag(AugTag.FIRE), "and the fire the well kept from the fireball");
        }
    }
}
