using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Carriers, four spells, parry, weapon and the draft choices (KIT §1, §2, §4).</summary>
    public sealed class KitTests
    {
        const float Dt = GameplayTestFactory.Dt;
        const float Tol = 1e-2f;

        static PlayerSimulation Add(GameplayWorld world, float x, float z)
            => world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(x, 0f, z));

        static SpellDefinition Spell(string id, AugTag element, float damage)
        {
            var spell = ScriptableObject.CreateInstance<SpellDefinition>();
            spell.id = id;
            spell.element = element;
            spell.damage = damage;
            return spell;
        }

        static AugmentationDefinition Transformation(string stat, float add, CarrierMask accepts = CarrierMask.All)
        {
            var card = ScriptableObject.CreateInstance<AugmentationDefinition>();
            card.id = "TEST_" + stat;
            card.transformation = true;
            card.accepts = accepts;
            var level = new LevelValues();
            level.entries.Add(new NamedValue { key = "v", value = add });
            card.values.Add(level);
            card.effects.Add(new EffectBinding
            {
                trigger = TriggerKind.Passive, effect = new StatModifierEffect { statId = stat, op = StatOp.Add, valueKey = "v" },
            });
            return card;
        }

        [Test]
        public void CarrierCard_ChangesItsCarrierOnly()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            a.Kit.SetSpell(0, Spell("s1", AugTag.None, 15f));
            a.Kit.SetSpell(1, Spell("s2", AugTag.FIRE, 20f));
            Assert.IsTrue(a.Kit.Place(Transformation(StatIds.SpellDamage, 5f), Carrier.Spell2));
            Assert.AreEqual(15f, a.Kit.Stats(Carrier.Spell1).Get(StatIds.SpellDamage, AugTag.PROJ), Tol);
            Assert.AreEqual(25f, a.Kit.Stats(Carrier.Spell2).Get(StatIds.SpellDamage, AugTag.PROJ), Tol);
            Assert.AreEqual(15f, a.Stats.Get(StatIds.SpellDamage, AugTag.PROJ), Tol);
        }

        [Test]
        public void SecondSpell_HasItsOwnCooldownAndCarrier()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            a.Kit.SetSpell(1, Spell("s2", AugTag.FIRE, 20f));
            world.SetCommand(0, new PlayerCommand { Spell2 = true });
            world.Step(Dt);
            Assert.AreEqual(1, world.Projectiles.Count);
            Assert.AreEqual(Carrier.Spell2, world.Projectiles[0].Carrier);
            Assert.AreEqual(20f, world.Projectiles[0].Damage, Tol);
            Assert.Greater(a.SpellCooldown(1), 0f);
            Assert.AreEqual(0f, a.SpellCooldown(0), Tol);
        }

        [Test]
        public void ThreeSpells_AndTheDraftOffersTheOnesOfTheLot()
        {
            Assert.AreEqual(3, Carriers.SpellSlots);
            var kit = Add(GameplayTestFactory.World(), 0f, 0f).Kit;
            var ids = new List<string>();
            foreach (var s in KitCatalog.DraftSpells()) ids.Add(s.id);
            CollectionAssert.AreEquivalent(new[] { "SPELL_FIREBALL", "SPELL_LIGHTNING", "SPELL_SPLIT_SPIKE", "SPELL_WAVE", "SPELL_TORNADO", "SPELL_ZIGZAG", "SPELL_WALL", "SPELL_SHADOW_OPPOSITE", "SPELL_JET", "SPELL_POWDER_TRAIL", "SPELL_ICE_BLOCK", "SPELL_ICE_MIRROR", "SPELL_RECALL", "SPELL_ICE_SNARE", "SPELL_SLIDER", "SPELL_WIND_SHIFT", "SPELL_SHADOW_DOUBLE", "SPELL_MOVE_OUT", "SPELL_SURF", "SPELL_SHADOW_LATE", "SPELL_ROLL" }, ids);
            Assert.Greater(KitCatalog.Spells().Length, ids.Count, "the former spells are kept");
            for (int i = 0; i < 3; i++) kit.SetSpell(i, KitCatalog.DraftSpells()[i]);
            Assert.AreEqual(-1, kit.FreeSpellSlot(), "a fourth one replaces another");
        }

        [Test]
        public void EmptySlot_CastsNothing()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, 0f);
            world.SetCommand(0, new PlayerCommand { Spell3 = true });
            world.Step(Dt);
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Places_NoLimitOnASpell_OneOnTheParry()
        {
            var a = Add(GameplayTestFactory.World(), 0f, 0f);
            for (int i = 0; i < 3; i++) Assert.IsTrue(a.Kit.Place(Transformation(StatIds.SpellDamage + i, 1f), Carrier.Spell1));
            Assert.IsTrue(a.Kit.CanPlace(Transformation("x", 1f), Carrier.Spell1), "BUILDS: no limit on a spell");
            Assert.IsTrue(a.Kit.Place(Transformation("p", 1f), Carrier.Parry));
            Assert.IsFalse(a.Kit.CanPlace(Transformation("q", 1f), Carrier.Parry));
            Assert.IsFalse(a.Kit.CanPlace(Transformation("d", 1f, CarrierMask.Dash), Carrier.Strike));
        }

        [Test]
        public void Parry_SendsTheSpellBack()
        {
            var sink = new RecordingGameplaySink();
            var world = GameplayTestFactory.World(sink: sink);
            var a = Add(world, 0f, 0f);
            var b = Add(world, 0f, 5f);
            world.SetCommand(0, new PlayerCommand { Spell = true, Aim = new Vector2(0f, 1f) });
            world.Step(Dt);
            for (int t = 0; t < 100 && world.Projectiles.Count > 0 && world.Projectiles[0].Position.z < 3.8f; t++) world.Step(Dt);
            world.SetCommand(1, new PlayerCommand { Parry = true });
            for (int t = 0; t < 60; t++) world.Step(Dt);
            Assert.AreEqual(100f, b.Health, Tol, "parried: no damage");
            Assert.AreEqual(85f, a.Health, Tol, "the returned spell hits its caster");
        }

        [Test]
        public void Parry_StrikeDoesNothingAndPushesTheAttacker()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            var b = Add(world, 0f, 1.2f);
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = new Vector2(0f, 1f) });
            world.SetCommand(1, new PlayerCommand { Parry = true });
            for (int t = 0; t < 12; t++) world.Step(Dt);
            Assert.AreEqual(100f, b.Health, Tol);
            Assert.Less(a.Position.z, -0.1f);
        }

        /// <summary>Client, 2026-12-24: who strikes a parry is dazed about 0.6 s. He can act again before anybody can daze him a second time.</summary>
        [Test]
        public void Parry_DazesWhoStruck_ThenLetsHimAct_AndNeverInARow()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            var b = Add(world, 0f, 1.2f);
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = new Vector2(0f, 1f) });
            world.SetCommand(1, new PlayerCommand { Parry = true });
            for (int t = 0; t < 40 && !a.IsStunned; t++) world.Step(Dt);
            Assert.IsTrue(a.IsStunned);
            Assert.IsFalse(b.IsStunned);
            Assert.IsFalse(a.IsStriking);
            Assert.IsFalse(a.Statuses.IsLocked, "a daze is not a freeze");
            float held = 0f;
            while (a.IsStunned && held < 3f)
            {
                world.SetCommand(0, new PlayerCommand { Strike = true, Dash = true, Spell = true, Parry = true, Move = new Vector2(1f, 0f), Aim = new Vector2(0f, 1f) });
                world.Step(Dt); held += Dt;
                if (a.IsStunned) Assert.AreEqual(PlayerAction.None, a.Action);
            }
            Assert.AreEqual(a.Tuning.parryStun, held, 0.05f);
            Assert.IsFalse(a.Stun(1f, 1f), "protected for a moment");
            GameplayTestFactory.Run(world, Mathf.RoundToInt(0.3f / Dt), (t, p) => p == 0 ? GameplayTestFactory.Move(1f, 0f) : default);
            Assert.Greater(a.MoveVelocity.x, 1f, "he walks again");
            GameplayTestFactory.Run(world, Mathf.RoundToInt(a.Tuning.parryStunImmunity / Dt));
            Assert.IsTrue(a.Stun(0.2f, 1f), "and later another parry works");
        }

        [Test]
        public void Parry_OfAShot_DazesNobody()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            var b = Add(world, 0f, 4f);
            world.SetCommand(0, new PlayerCommand { Spell = true, Aim = new Vector2(0f, 1f) });
            for (int t = 0; t < 120; t++)
            {
                if (world.Projectiles.Count > 0 && b.Position.z - world.Projectiles[0].Position.z < 1.2f) world.SetCommand(1, new PlayerCommand { Parry = true });
                world.Step(Dt);
                Assert.IsFalse(a.IsStunned || b.IsStunned);
            }
        }

        [Test]
        public void Parry_Missed_BlocksActionsThenCoolsDown()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            world.SetCommand(0, new PlayerCommand { Parry = true });
            world.Step(Dt);
            Assert.IsTrue(a.IsParrying);
            GameplayTestFactory.Run(world, Mathf.RoundToInt(0.3f / Dt));
            Assert.AreEqual(PlayerAction.ParryRecovery, a.Action);
            GameplayTestFactory.Run(world, Mathf.RoundToInt(0.2f / Dt));
            Assert.AreEqual(PlayerAction.None, a.Action);
            Assert.Greater(a.ParryCooldownRemaining, 0f);
        }

        [Test]
        public void Weapon_ChangesTheStrike()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, 0f);
            var b = Add(world, 0f, 2.5f);
            var spear = ScriptableObject.CreateInstance<WeaponDefinition>();
            spear.damage = 20f;
            spear.range = 3f;
            a.Kit.SetWeapon(spear);
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = new Vector2(0f, 1f) });
            GameplayTestFactory.Run(world, 20);
            Assert.AreEqual(80f, b.Health, Tol);
        }

        [Test]
        public void Draft_WeaponThenSpellThenFirstRound()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, 0f);
            Add(world, 0f, 3f);
            var round = new RoundController(world, ScriptableObject.CreateInstance<RoundTuning>());
            var sword = ScriptableObject.CreateInstance<WeaponDefinition>();
            var spells = new List<SpellDefinition> { Spell("f", AugTag.FIRE, 10f), Spell("i", AugTag.FROST, 10f), Spell("e", AugTag.SHOCK, 10f), Spell("f2", AugTag.FIRE, 10f) };
            round.ConfigureKit(new[] { sword }, spells);
            round.SetDraftManual(0, true);
            round.StartMatch(new[] { Vector3.zero, new Vector3(0f, 0f, 3f) }, new[] { 0, 1 });
            Assert.AreEqual(RoundPhase.Draft, round.Phase);
            var draft = round.GetDraft(0);
            Assert.AreEqual(DraftStep.Weapon, draft.Step);
            Assert.IsTrue(round.ChooseDraftCard(0, 0));
            Assert.AreEqual(DraftStep.Spell, draft.Step);
            Assert.AreEqual(3, draft.Offers.Count);
            var elements = new HashSet<AugTag>();
            foreach (var offer in draft.Offers) elements.Add(offer.Spell.element);
            Assert.AreEqual(3, elements.Count);
            Assert.IsTrue(round.ChooseDraftCard(0, 1));
            round.Step(Dt);
            Assert.AreEqual(RoundPhase.Countdown, round.Phase);
            Assert.AreEqual(1, round.RoundNumber);
            Assert.AreSame(sword, world.GetPlayer(1).Kit.Weapon);
            Assert.IsNotNull(world.GetPlayer(1).Kit.Spell(0));
        }
    }
}
