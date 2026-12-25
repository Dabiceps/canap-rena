using CanapRena.Core.Augmentations;
using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The twelve base spells of KIT §5 with their real assets, one test each.</summary>
    public sealed class SpellTests
    {
        const float Dt = GameplayTestFactory.Dt;

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail("missing spell " + id);
            return null;
        }

        static PlayerSimulation Caster(GameplayWorld world, string spell, int slot = 0)
        {
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            a.Kit.SetSpell(slot, Spell(spell));
            return a;
        }

        static PlayerSimulation Dummy(GameplayWorld world, float x, float z)
        {
            var tuning = GameplayTestFactory.Tuning();
            tuning.maxHealth = 1000f;
            return world.AddPlayer(tuning, new Vector3(x, 0f, z));
        }

        static void Cast(GameplayWorld world, float seconds, int slot = 0)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                world.SetCommand(0, new PlayerCommand { Spell = t == 0 && slot == 0, Spell2 = t == 0 && slot == 1, Aim = new Vector2(0f, 1f) });
                world.Step(Dt);
            }
        }

        [Test]
        public void Catalog_KeepsEveryFormerSpell_CooldownsFrom07To9()
        {
            var ids = new System.Collections.Generic.List<string>();
            float min = 99f, max = 0f;
            foreach (var s in KitCatalog.Spells())
            {
                ids.Add(s.id);
                min = Mathf.Min(min, s.cooldown); if (s.id != "SPELL_ROLL") max = Mathf.Max(max, s.cooldown); else Assert.AreEqual(11f, s.cooldown, 1e-4f, "Roulis tilts the whole arena: 11 s (SORTS_V3.md)");
                Assert.IsNotNull(s.shape, s.id);
                Assert.AreNotEqual(SpellForm.None, s.form, s.id);
            }
            // the first lot of SORTS_V3 leaves the former spells in the project: nothing is deleted, they only leave the draft
            foreach (string id in new[] { "SPELL_FIREBALL", "SPELL_BREATH", "SPELL_EMBERS", "SPELL_ICE_SPIKE", "SPELL_FROST_WALL", "SPELL_COLD_CIRCLE",
                         "SPELL_LIGHTNING", "SPELL_STORM_ORB", "SPELL_POLE", "SPELL_WAVE", "SPELL_WELL", "SPELL_DOUBLE" })
                CollectionAssert.Contains(ids, id);
            Assert.AreEqual(0.7f, min, 1e-4f);
            Assert.LessOrEqual(max, 9f + 1e-4f);
        }

        [Test]
        public void Fireball_Hits_AndBurns()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_FIREBALL");
            var b = Dummy(world, 0f, 4f);
            Cast(world, 1.0f);
            Assert.Less(b.Health, 1000f - 14f, "the impact and then the burn");
            Assert.IsTrue(b.Statuses.HasTag(AugTag.FIRE));
        }

        [Test]
        public void Breath_ConeInFront_NotBehind()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_BREATH");
            var front = Dummy(world, 0f, 2.5f);
            var behind = Dummy(world, 0f, -2.5f);
            var side = Dummy(world, 2.5f, 0f);
            Cast(world, 0.2f);
            Assert.Less(front.Health, 1000f);
            Assert.AreEqual(1000f, behind.Health);
            Assert.AreEqual(1000f, side.Health);
        }

        [Test]
        public void Embers_ALaidZoneBurnsWhoStandsInIt()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_EMBERS");
            var b = Dummy(world, 0f, 7f);
            Cast(world, 2f);
            Assert.Less(b.Health, 1000f - 6f);
        }

        [Test]
        public void IceSpike_GoesThroughTwo_AndChills()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_ICE_SPIKE");
            var b = Dummy(world, 0f, 3f);
            var c = Dummy(world, 0f, 6f);
            Cast(world, 1f);
            Assert.Less(b.Health, 1000f);
            Assert.Less(c.Health, 1000f);
            Assert.IsTrue(c.Statuses.HasTag(AugTag.FROST));
        }

        [Test]
        public void FrostWall_StopsAShot()
        {
            var world = GameplayTestFactory.World();
            var kinds = new TerrainCellKind[9 * 9];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            world.Terrain = new GridTerrain(9, 9, kinds, new int[kinds.Length], new float[kinds.Length]);
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(4.5f, 0f, 1f));
            a.Kit.SetSpell(0, Spell("SPELL_FROST_WALL"));
            a.Kit.SetSpell(1, Spell("SPELL_ICE_SPIKE")); // not a fireball: fire melts a frost wall (ElementMixTests)
            var tuning = GameplayTestFactory.Tuning();
            tuning.maxHealth = 1000f;
            var b = world.AddPlayer(tuning, new Vector3(4.5f, 0f, 7f));
            for (int t = 0; t < 8; t++)
            {
                world.SetCommand(0, new PlayerCommand { Spell = t == 0, Aim = new Vector2(0f, 1f) });
                world.Step(Dt);
            }
            Cast(world, 1.2f, 1);
            Assert.AreEqual(1000f, b.Health, "the wall took the shot");
        }

        [Test]
        public void ColdCircle_HitsAllAround_AndPushes()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_COLD_CIRCLE");
            var b = Dummy(world, 2f, 0f);
            var c = Dummy(world, -2f, 0f);
            var far = Dummy(world, 0f, 6f);
            Cast(world, 0.5f);
            Assert.Less(b.Health, 1000f);
            Assert.Less(c.Health, 1000f);
            Assert.AreEqual(1000f, far.Health);
            Assert.Greater(b.Position.x, 2.1f, "pushed away");
        }

        [Test]
        public void Lightning_ShowsItsThreadForAQuarterSecond_ThenHits_AtTenMetres()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_LIGHTNING");
            var b = Dummy(world, 0f, 10f);
            Cast(world, 0.2f);
            Assert.AreEqual(1, world.Lines.Count, "the thread");
            Assert.AreEqual(1000f, b.Health);
            for (int i = 0; i < 8; i++) world.Step(Dt);
            Assert.AreEqual(1000f - 16f, b.Health, 0.01f, "then the whole line at once");
        }

        [Test]
        public void Lightning_IsStoppedByABlock_AndCanBeSteppedOutOf()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_LIGHTNING");
            var b = Dummy(world, 0f, 6f);
            Cast(world, 0.1f);
            b.Teleport(new Vector3(1.5f, 0f, 6f));
            for (int i = 0; i < 30; i++) world.Step(Dt);
            Assert.AreEqual(1000f, b.Health, "out of the thread in time");

            const int size = 15;
            var cells = new TerrainCellKind[size * size];
            var heights = new float[size * size];
            for (int i = 0; i < cells.Length; i++) cells[i] = TerrainCellKind.Floor;
            cells[6 * size + 5] = TerrainCellKind.Block;
            heights[6 * size + 5] = 3f;
            world = GameplayTestFactory.World();
            world.Terrain = new GridTerrain(size, size, cells, new int[size * size], heights);
            Caster(world, "SPELL_LIGHTNING").Teleport(new Vector3(5.5f, 0f, 2.5f));
            b = Dummy(world, 5.5f, 9.5f);
            Cast(world, 0.5f);
            Assert.AreEqual(1000f, b.Health, "behind the block");
        }

        [Test]
        public void StormOrb_HitsEveryoneItMeets_Slowly()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_STORM_ORB");
            var b = Dummy(world, 0f, 3f);
            var c = Dummy(world, 0f, 5f);
            Cast(world, 0.5f);
            Assert.AreEqual(996f, c.Health, 0.01f, "still on its way after 0.5 s: only the arc that leaps from the first one (4)");
            Cast(world, 1.5f);
            Assert.Less(b.Health, 1000f);
            Assert.Less(c.Health, 1000f);
        }

        [Test]
        public void Pole_ALaidZoneShocks()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_POLE");
            var b = Dummy(world, 0f, 6f);
            Cast(world, 2f);
            Assert.Less(b.Health, 1000f - 7f);
        }

        [Test]
        public void Wave_PushesHardWithoutHurtingMuch()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_WAVE");
            var b = Dummy(world, 0f, 3f);
            Cast(world, 0.6f);
            Assert.Greater(b.Position.z, 4.5f);
            Assert.Greater(b.Health, 1000f - 12f);
        }

        [Test]
        public void Well_PullsABodyTowardItsCentre()
        {
            var world = GameplayTestFactory.World();
            Caster(world, "SPELL_WELL");
            var b = Dummy(world, 3f, 6f);
            Cast(world, 2f);
            Assert.Less(b.Position.x, 2.7f);
        }

        [Test]
        public void Double_CastsTheBaseSpellInPlaceOfTheCaster()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(null, sink);
            var a = Caster(world, "SPELL_FIREBALL");
            a.Kit.SetSpell(1, Spell("SPELL_DOUBLE"));
            var b = Dummy(world, 3f, 5f);
            Cast(world, 2.0f, 1);
            Assert.Less(b.Health, 1000f, "the double fired at the only enemy");
        }
    }
}
