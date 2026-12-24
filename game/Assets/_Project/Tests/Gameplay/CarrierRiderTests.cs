using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The general cards on a strike, a dash, a parry or a non-projectile spell (KIT §4): what each one does there.</summary>
    public sealed class CarrierRiderTests
    {
        const float Dt = GameplayTestFactory.Dt;
        static readonly AugmentationRegistry Registry = AugmentationRegistry.Discover();

        static AugmentationDefinition Aug(string id)
        {
            Assert.IsTrue(Registry.TryGet(id, out var def), id);
            return def;
        }

        /// <summary>Hero at the origin facing north with the light weapon; dummies (1000 PV) at the given points. One blow at t = 0.</summary>
        static float[] Strike(string card, float seconds, params Vector2[] dummies)
        {
            var world = GameplayTestFactory.World();
            var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") hero.Kit.SetWeapon(w);
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            var others = new PlayerSimulation[dummies.Length];
            for (int i = 0; i < dummies.Length; i++) others[i] = world.AddPlayer(tough, new Vector3(dummies[i].x, 0f, dummies[i].y));
            if (card != null) Assert.IsTrue(hero.Kit.Place(Aug(card), Carrier.Strike), card);
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = t == 0, Aim = new Vector2(0f, 1f) });
                world.Step(Dt);
            }
            var result = new float[dummies.Length];
            for (int i = 0; i < result.Length; i++) result[i] = others[i].Health;
            return result;
        }

        [Test]
        public void Echo_OnTheStrike_BlowsAgainLater()
        {
            Assert.AreEqual(Strike(null, 0.3f, new Vector2(0f, 1.2f))[0], Strike("AUG_PRISM_ECHO", 0.3f, new Vector2(0f, 1.2f))[0], 1e-3f, "not yet");
            Assert.Less(Strike("AUG_PRISM_ECHO", 0.8f, new Vector2(0f, 1.2f))[0], Strike(null, 0.8f, new Vector2(0f, 1.2f))[0] - 1f, "the second blow");
        }

        [Test]
        public void Boomerang_OnTheStrike_ComesBackToTheThrower()
        {
            var behind = new Vector2(0f, -1.3f);
            Assert.AreEqual(1000f, Strike(null, 1f, new Vector2(0f, 1.2f), behind)[1], 1e-3f);
            Assert.Less(Strike("AUG_PROJ_BOOMERANG", 1f, new Vector2(0f, 1.2f), behind)[1], 1000f, "the blow returns on the thrower's side");
        }

        [Test]
        public void Bounce_OnTheStrike_HitsAnotherNearbyTarget()
        {
            var near = new Vector2(2.5f, 1.2f);
            Assert.AreEqual(1000f, Strike(null, 0.5f, new Vector2(0f, 1.2f), near)[1], 1e-3f);
            Assert.Less(Strike("AUG_PROJ_BOUNCE", 0.5f, new Vector2(0f, 1.2f), near)[1], 1000f);
        }

        [Test]
        public void Pierce_OnTheStrike_HitsWhoStandsBehind()
        {
            var behind = new Vector2(0f, 2.8f);
            Assert.AreEqual(1000f, Strike(null, 0.5f, new Vector2(0f, 1.2f), behind)[1], 1e-3f);
            Assert.Less(Strike("AUG_PROJ_PIERCE", 0.5f, new Vector2(0f, 1.2f), behind)[1], 1000f);
        }

        [Test]
        public void Trail_OnTheStrike_LeavesAZoneThatKeepsHurting()
        {
            float without = Strike(null, 2.5f, new Vector2(0f, 1.2f))[0];
            float with = Strike("AUG_PROJ_TRAIL", 2.5f, new Vector2(0f, 1.2f))[0];
            Assert.Less(with, without - 1f);
        }

        [Test]
        public void Multi_OnTheStrike_FanOfShotsLeavesTheImpact()
        {
            var off = new Vector2(1.5f, 3.8f); // Fourche: 30 degrees
            Assert.AreEqual(1000f, Strike(null, 0.8f, new Vector2(0f, 1.2f), off)[1], 1e-3f);
            Assert.Less(Strike("AUG_PROJ_MULTI", 0.8f, new Vector2(0f, 1.2f), off)[1], 1000f);
        }

        [Test]
        public void Seek_OnTheDash_TurnsTowardTheNearestEnemy()
        {
            float EndX(string card)
            {
                var world = GameplayTestFactory.World();
                var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                var tough = GameplayTestFactory.Tuning();
                tough.maxHealth = 1000f;
                world.AddPlayer(tough, new Vector3(4f, 0f, 6f));
                if (card != null) Assert.IsTrue(hero.Kit.Place(Aug(card), Carrier.Dash), card);
                for (int t = 0; t < 60; t++)
                {
                    world.SetCommand(0, new PlayerCommand { Dash = t == 0, Move = new Vector2(0f, 1f), Aim = new Vector2(0f, 1f) });
                    world.Step(Dt);
                }
                return hero.Position.x;
            }
            Assert.AreEqual(0f, EndX(null), 0.05f);
            Assert.Greater(EndX("AUG_PROJ_SEEK"), 0.5f);
        }

        [Test]
        public void Big_OnTheParry_OpensTheWindowWider()
        {
            float Window(string card)
            {
                var sink = new RecordingGameplaySink();
                var world = GameplayTestFactory.World(null, sink);
                var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                if (card != null) Assert.IsTrue(hero.Kit.Place(Aug(card), Carrier.Parry), card);
                world.SetCommand(0, new PlayerCommand { Parry = true, Aim = new Vector2(0f, 1f) });
                world.Step(Dt);
                foreach (var e in sink.Events) if (e.Kind == GameplayEventKind.ParryStarted) return e.Amount;
                return -1f;
            }
            Assert.Greater(Window("AUG_PROJ_BIG"), Window(null) * 1.4f);
        }

        [Test]
        public void Fire_OnTheDash_BurnsWhoIsOnThePath()
        {
            int Burning(string card)
            {
                var world = GameplayTestFactory.World();
                var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                var tough = GameplayTestFactory.Tuning();
                tough.maxHealth = 1000f;
                var onPath = world.AddPlayer(tough, new Vector3(0.3f, 0f, 2f));
                if (card != null) Assert.IsTrue(hero.Kit.Place(Aug(card), Carrier.Dash), card);
                for (int t = 0; t < 60; t++)
                {
                    world.SetCommand(0, new PlayerCommand { Dash = t == 0, Move = new Vector2(0f, 1f), Aim = new Vector2(0f, 1f) });
                    world.Step(Dt);
                }
                return onPath.Statuses.All.Count;
            }
            Assert.AreEqual(0, Burning(null));
            Assert.Greater(Burning("AUG_ELEM_FIRE"), 0);
        }

        [Test]
        public void Frost_OnTheWell_ChillsWhatItPulls()
        {
            int Chilled(string card)
            {
                var world = GameplayTestFactory.World();
                var hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
                foreach (var sp in KitCatalog.Spells()) if (sp.id == "SPELL_WELL") hero.Kit.SetSpell(0, sp);
                var tough = GameplayTestFactory.Tuning();
                tough.maxHealth = 1000f;
                var other = world.AddPlayer(tough, new Vector3(0f, 0f, 3f));
                if (card != null) Assert.IsTrue(hero.Kit.Place(Aug(card), Carrier.Spell1), card);
                for (int t = 0; t < 120; t++)
                {
                    world.SetCommand(0, new PlayerCommand { Spell = t == 0, Aim = new Vector2(0f, 1f) });
                    world.Step(Dt);
                }
                return other.Statuses.All.Count;
            }
            Assert.AreEqual(0, Chilled(null));
            Assert.Greater(Chilled("AUG_ELEM_FROST"), 0);
        }
    }
}
