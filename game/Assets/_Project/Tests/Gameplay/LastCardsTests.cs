using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Trio, Mèche and Aimant à sorts (KIT §7, ARMES §7): what each does, and the risky combos.</summary>
    public sealed class LastCardsTests
    {
        const float Dt = GameplayTestFactory.Dt;
        static readonly AugmentationRegistry Registry = AugmentationRegistry.Discover();
        static readonly Vector2 North = new Vector2(0f, 1f);

        static AugmentationDefinition Aug(string id)
        {
            Assert.IsTrue(Registry.TryGet(id, out var def), id);
            return def;
        }

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail(id);
            return null;
        }

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail(id);
            return null;
        }

        static PlayerSimulation[] Setup(out GameplayWorld world, out PlayerSimulation hero, string weapon, params Vector2[] dummies)
        {
            world = GameplayTestFactory.World();
            hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            hero.Kit.SetWeapon(Weapon(weapon));
            hero.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            hero.Kit.SetSpell(1, Spell("SPELL_ICE_SPIKE"));
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            var others = new PlayerSimulation[dummies.Length];
            for (int i = 0; i < dummies.Length; i++) others[i] = world.AddPlayer(tough, new Vector3(dummies[i].x, 0f, dummies[i].y));
            return others;
        }

        static void Run(GameplayWorld world, float seconds, float strikeAt = -1f, float spell1At = -1f, float spell2At = -1f)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                world.SetCommand(0, new PlayerCommand
                {
                    Strike = strikeAt >= 0f && t == Mathf.RoundToInt(strikeAt / Dt),
                    Spell = spell1At >= 0f && t == Mathf.RoundToInt(spell1At / Dt),
                    Spell2 = spell2At >= 0f && t == Mathf.RoundToInt(spell2At / Dt),
                    Aim = North,
                });
                world.Step(Dt);
            }
        }

        // ---- Mèche ----

        [Test]
        public void Fuse_TheBlowGoesOff1SecondLater_For60PercentMore()
        {
            var plain = Setup(out var w0, out _, "WEAPON_LIGHT", new Vector2(0f, 1.2f));
            Run(w0, 2f, 0f);
            float plainDamage = 1000f - plain[0].Health;
            Assert.Greater(plainDamage, 1f);

            var b = Setup(out var w1, out var h1, "WEAPON_LIGHT", new Vector2(0f, 1.2f));
            h1.Kit.Place(Aug("AUG_FUSE"), Carrier.Strike);
            Run(w1, 0.8f, 0f);
            Assert.AreEqual(1000f, b[0].Health, 1e-3f, "nothing yet: the blow is held");
            Run(w1, 1.5f);
            Assert.AreEqual(plainDamage * 1.6f, 1000f - b[0].Health, 0.05f, "+60 %");
        }

        [Test]
        public void Fuse_NeverGoesPastTheCapOf60()
        {
            var b = Setup(out var w, out var h, "WEAPON_HEAVY", new Vector2(0f, 1.5f));
            h.Kit.Place(Aug("AUG_FUSE"), Carrier.Strike);
            Run(w, 2.5f, 0f);
            Assert.LessOrEqual(1000f - b[0].Health, h.Tuning.maxHitDamage + 1e-3f);
        }

        [Test]
        public void Fuse_CanBeDodged_TheCircleStaysWhereItLanded()
        {
            var b = Setup(out var w, out var h, "WEAPON_LIGHT", new Vector2(0f, 1.2f));
            h.Kit.Place(Aug("AUG_FUSE"), Carrier.Strike);
            Run(w, 0.4f, 0f);
            b[0].Teleport(b[0].Position + new Vector3(6f, 0f, 0f)); // walks away
            Run(w, 1.5f);
            Assert.AreEqual(1000f, b[0].Health, 1e-3f);
        }

        [Test]
        public void Fuse_OnlyOnAStrikeOrASpellThatHits()
        {
            var b = Setup(out _, out var h, "WEAPON_LIGHT");
            var fuse = Aug("AUG_FUSE");
            Assert.IsTrue(h.Kit.CanPlace(fuse, Carrier.Strike));
            Assert.IsTrue(h.Kit.CanPlace(fuse, Carrier.Spell1));
            Assert.IsFalse(h.Kit.CanPlace(fuse, Carrier.Dash));
            Assert.IsFalse(h.Kit.CanPlace(fuse, Carrier.Parry));
            Assert.IsNotEmpty(fuse.refusalNote);
        }

        [Test]
        public void Fuse_WithRelayAndDouble_EndsWithoutLoopingAndWithinTheLimits()
        {
            var b = Setup(out var w, out var h, "WEAPON_LIGHT", new Vector2(0f, 1.2f), new Vector2(3f, 1.2f));
            h.Kit.Place(Aug("AUG_FUSE"), Carrier.Strike);
            h.Kit.Place(Aug("AUG_RELAY"), Carrier.Strike);
            h.Kit.Place(Aug("AUG_FUSE"), Carrier.Spell1);
            h.Loadout.Acquire(Aug("AUG_GLOBAL_DOUBLE"));
            for (int i = 0; i < 6; i++) Run(w, 1f, 0f, 0.2f, 0.5f);
            Assert.LessOrEqual(w.Projectiles.Count, 60);
            Assert.Greater(1000f - b[0].Health, 0f);
        }

        // ---- Aimant à sorts ----

        [Test]
        public void SpellMagnet_MergesTheOtherProjectilesOfTheOwner_IntoOne()
        {
            var b = Setup(out var w, out var h, "WEAPON_LIGHT", new Vector2(0f, 12f));
            h.Kit.Place(Aug("AUG_SPELL_MAGNET"), Carrier.Spell1);
            Run(w, 0.6f, -1f, 0.2f, 0f); // an ice spike, then the fireball with the magnet
            int alive = 0;
            foreach (var p in w.Projectiles) if (p.Alive) alive++;
            Assert.AreEqual(1, alive, "the spike was pulled into the fireball");
            Run(w, 2f);
            Assert.Less(b[0].Health, 1000f);
        }

        [Test]
        public void SpellMagnet_DoesNotMergeWithoutTheCard_AndNeverAnotherMagnet()
        {
            Setup(out var w, out var h, "WEAPON_LIGHT", new Vector2(0f, 12f));
            Run(w, 0.26f, -1f, 0.2f, 0f);
            int alive = 0;
            foreach (var p in w.Projectiles) if (p.Alive) alive++;
            Assert.AreEqual(2, alive, "no card: two projectiles");

            Setup(out var w2, out var h2, "WEAPON_LIGHT", new Vector2(0f, 12f));
            h2.Kit.Place(Aug("AUG_SPELL_MAGNET"), Carrier.Spell1);
            h2.Kit.Place(Aug("AUG_SPELL_MAGNET"), Carrier.Spell2);
            Run(w2, 0.26f, -1f, 0.2f, 0f);
            alive = 0;
            foreach (var p in w2.Projectiles) if (p.Alive) alive++;
            Assert.AreEqual(2, alive, "two magnets do not eat each other");
        }

        [Test]
        public void SpellMagnet_WithBoomerangAndDouble_NeverBreaksTheLimitsOrLoops()
        {
            var b = Setup(out var w, out var h, "WEAPON_LIGHT", new Vector2(0f, 8f));
            h.Kit.Place(Aug("AUG_SPELL_MAGNET"), Carrier.Spell1);
            h.Kit.Place(Aug("AUG_PROJ_BOOMERANG"), Carrier.Spell1);
            h.Loadout.Acquire(Aug("AUG_GLOBAL_DOUBLE"));
            for (int i = 0; i < 10; i++)
            {
                Run(w, 1f, -1f, 0f, 0.1f);
                Assert.LessOrEqual(w.Projectiles.Count, 60);
            }
            Assert.LessOrEqual(1000f - b[0].Health, 1000f);
        }

        [Test]
        public void SpellMagnet_OnlyOnASpellThatThrowsSomething()
        {
            Setup(out _, out var h, "WEAPON_LIGHT");
            var magnet = Aug("AUG_SPELL_MAGNET");
            Assert.IsTrue(h.Kit.CanPlace(magnet, Carrier.Spell1));
            Assert.IsFalse(h.Kit.CanPlace(magnet, Carrier.Strike));
            Assert.IsFalse(h.Kit.CanPlace(magnet, Carrier.Dash));
            Assert.IsNotEmpty(magnet.refusalNote);
        }

        // ---- Trio on the other weapons ----

        [Test]
        public void Trio_BowAndCrossbow_ThreeShotsInAFan()
        {
            foreach (var id in new[] { "WEAPON_BOW", "WEAPON_CROSSBOW" })
            {
                Setup(out var w, out var h, id, new Vector2(0f, 30f));
                h.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
                int shots = 0;
                for (int i = 0; i < 100; i++)
                {
                    Run(w, Dt, i == 0 ? 0f : -1f);
                    int now = 0;
                    foreach (var p in w.Projectiles) if (p.Alive && p.OwnerId == h.Id) now++;
                    shots = Mathf.Max(shots, now);
                }
                Assert.AreEqual(3, shots, id);
                foreach (var p in w.Projectiles) Assert.LessOrEqual(p.Damage, h.Tuning.maxHitDamage + 1e-3f);
            }
        }

        [TestCase("WEAPON_DAGGER", 50f, 0.9f)]
        [TestCase("WEAPON_SPEAR", 30f, 2.2f)]
        public void Trio_Melee_TheBlowAlsoLeavesAtPlusMinus30_AndHitsWhatTheNormalBlowMisses(string id, float degrees, float meters)
        {
            var spot = new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad) * meters, Mathf.Cos(degrees * Mathf.Deg2Rad) * meters);
            var plain = Setup(out var w0, out _, id, spot);
            Run(w0, 0.8f, 0f);
            Assert.AreEqual(1000f, plain[0].Health, 1e-3f, "the normal blow misses a target at " + degrees + " degrees");
            var b = Setup(out var w1, out var h1, id, spot);
            h1.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
            Run(w1, 0.8f, 0f);
            float lost = 1000f - b[0].Health;
            Assert.Greater(lost, 0f, "the side blow hits it");
            var front = Setup(out var w2, out var h2, id, new Vector2(0f, meters));
            h2.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
            Run(w2, 0.8f, 0f);
            Assert.Less(lost, 1000f - front[0].Health, "weaker than the front blow");
        }

        [Test]
        public void Trio_StaysWhenTheWeaponChanges()
        {
            Setup(out _, out var h, "WEAPON_DISC");
            h.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
            var card = Aug("AUG_WEAPON_SWAP_BOW");
            h.Kit.SwapWeapon(Weapon(card.grantsWeaponId), Aug(card.bonusCardId), Registry.All);
            Assert.IsTrue(h.Loadout.Owns(Aug("AUG_WEAPON_DISC_TRIO")));
        }

        // ---- Trio ----

        [Test]
        public void Trio_ThreeDiscs_TheFourthPressRecallsThemAll()
        {
            var b = Setup(out var w, out var h, "WEAPON_DISC", new Vector2(0f, 30f));
            h.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
            Assert.AreEqual(3, w.MaxDiscs(h.Id));
            for (int i = 0; i < 3; i++) Run(w, 0.7f, 0f); // each press throws one; they fly out and plant
            Assert.AreEqual(3, w.DiscCount(h.Id));
            Run(w, 1f);
            foreach (var d in w.Discs) Assert.AreEqual(DiscPhase.Planted, d.Phase);
            Run(w, 0.1f, 0f); // the 4th press
            int returning = 0;
            foreach (var d in w.Discs) if (d.Phase == DiscPhase.Returning) returning++;
            Assert.AreEqual(3, returning, "all together");
        }

        [Test]
        public void Trio_WithoutTheCard_StillOneDisc()
        {
            Setup(out var w, out var h, "WEAPON_DISC", new Vector2(0f, 30f));
            Assert.AreEqual(1, w.MaxDiscs(h.Id));
            Run(w, 1.5f, 0f);
            Run(w, 1.5f, 0f);
            Assert.LessOrEqual(w.DiscCount(h.Id), 1);
        }

        [Test]
        public void Trio_OfferedWithEveryWeapon_AndEachHitStaysUnderTheCap()
        {
            foreach (var id in new[] { "WEAPON_LIGHT", "WEAPON_HEAVY", "WEAPON_DAGGER", "WEAPON_SPEAR", "WEAPON_BOW", "WEAPON_CROSSBOW", "WEAPON_DISC" })
            {
                Setup(out _, out var h, id);
                Assert.IsTrue(h.Kit.IsOfferable(Aug("AUG_WEAPON_DISC_TRIO"), 6), "Trio is offered with " + id);
                Assert.IsFalse(h.Kit.IsOfferable(Aug("AUG_WEAPON_DISC_TRIO"), 3), "not before round 4");
            }
            var b = Setup(out var w, out var h2, "WEAPON_DISC", new Vector2(0f, 3f));
            h2.Loadout.Acquire(Aug("AUG_WEAPON_DISC_TRIO"));
            Assert.IsTrue(h2.Kit.IsOfferable(Aug("AUG_WEAPON_DISC_TRIO"), 6) || h2.Loadout.Owns(Aug("AUG_WEAPON_DISC_TRIO")));
            for (int i = 0; i < 3; i++) Run(w, 0.6f, 0f);
            Run(w, 2f);
            Assert.Less(b[0].Health, 1000f);
        }
    }
}
