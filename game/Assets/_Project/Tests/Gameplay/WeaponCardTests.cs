using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Weapon cards (ARMES §7): swapping the weapon, and a prismatic variant per weapon.</summary>
    public sealed class WeaponCardTests
    {
        const float Dt = GameplayTestFactory.Dt;
        static readonly AugmentationRegistry Registry = AugmentationRegistry.Discover();

        static AugmentationDefinition Aug(string id)
        {
            Assert.IsTrue(Registry.TryGet(id, out var def), id);
            return def;
        }

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail(id);
            return null;
        }

        static readonly Vector2 North = new Vector2(0f, 1f);

        static void Run(GameplayWorld world, float seconds, params float[] blowTimes)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                bool strike = false;
                foreach (var b in blowTimes) strike |= t == Mathf.RoundToInt(b / Dt);
                world.SetCommand(0, new PlayerCommand { Strike = strike, Aim = North });
                world.Step(Dt);
            }
        }

        static void RunDash(GameplayWorld world, float seconds)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                world.SetCommand(0, new PlayerCommand { Dash = t == 0, Aim = North });
                world.Step(Dt);
            }
        }

        static PlayerSimulation[] Setup(out GameplayWorld world, out PlayerSimulation hero, string weaponId, string variant, params Vector2[] dummies)
        {
            world = GameplayTestFactory.World();
            hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            hero.Kit.SetWeapon(Weapon(weaponId));
            if (variant != null) hero.Loadout.Acquire(Aug(variant));
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            var others = new PlayerSimulation[dummies.Length];
            for (int i = 0; i < dummies.Length; i++) others[i] = world.AddPlayer(tough, new Vector3(dummies[i].x, 0f, dummies[i].y));
            return others;
        }

        [Test]
        public void Swap_ChangesTheWeapon_KeepsTheCards_GivesTheBonus_KeepsTheVariant()
        {
            Setup(out _, out var hero, "WEAPON_LIGHT", "AUG_WEAPON_LIGHT_THROUGH");
            Assert.IsTrue(hero.Kit.Place(Aug("AUG_MELEE_ARC"), Carrier.Strike));
            var card = Aug("AUG_WEAPON_SWAP_HEAVY");
            hero.Kit.SwapWeapon(Weapon(card.grantsWeaponId), Aug(card.bonusCardId), Registry.All);
            Assert.AreEqual("WEAPON_HEAVY", hero.Kit.Weapon.id);
            Assert.IsTrue(hero.Kit.Loadout(Carrier.Strike).Owns(Aug("AUG_MELEE_ARC")), "the posed card stays");
            Assert.IsTrue(hero.Kit.Loadout(Carrier.Strike).Owns(Aug(card.bonusCardId)), "the bonus is posed");
            Assert.IsTrue(hero.Loadout.Owns(Aug("AUG_WEAPON_LIGHT_THROUGH")), "the variant stays (client rule: no card is lost with a weapon)");
        }

        [Test]
        public void Swap_WithThreeCardsPosed_AddsTheBonusCard_NoPlaceLimit()
        {
            Setup(out _, out var hero, "WEAPON_LIGHT", null);
            hero.Kit.Place(Aug("AUG_MELEE_ARC"), Carrier.Strike);
            hero.Kit.Place(Aug("AUG_MELEE_BAT"), Carrier.Strike);
            hero.Kit.Place(Aug("AUG_PROJ_PIERCE"), Carrier.Strike);
            var card = Aug("AUG_WEAPON_SWAP_BOW");
            hero.Kit.SwapWeapon(Weapon(card.grantsWeaponId), Aug(card.bonusCardId), Registry.All);
            var strike = hero.Kit.Loadout(Carrier.Strike);
            Assert.AreEqual(4, strike.Instances.Count, "no place limit on the weapon (BUILDS.md)");
            int levels = 0;
            foreach (var i in strike.Instances) levels += i.Level;
            Assert.AreEqual(4, levels, "four cards of level 1");
        }

        [Test]
        public void Offer_SwapCardNeverForTheWeaponInHand_NorBeforeRound2_VariantOnlyForItsWeaponFromRound4()
        {
            Setup(out _, out var hero, "WEAPON_LIGHT", null);
            Assert.IsFalse(hero.Kit.IsOfferable(Aug("AUG_WEAPON_SWAP_LIGHT"), 5), "the weapon in hand");
            Assert.IsFalse(hero.Kit.IsOfferable(Aug("AUG_WEAPON_SWAP_HEAVY"), 1), "round 1");
            Assert.IsTrue(hero.Kit.IsOfferable(Aug("AUG_WEAPON_SWAP_HEAVY"), 2));
            Assert.IsFalse(hero.Kit.IsOfferable(Aug("AUG_WEAPON_LIGHT_THROUGH"), 3), "round 3");
            Assert.IsTrue(hero.Kit.IsOfferable(Aug("AUG_WEAPON_LIGHT_THROUGH"), 4));
            Assert.IsTrue(hero.Kit.IsOfferable(Aug("AUG_WEAPON_HEAVY_QUAKE"), 6), "client rule: a variant that works with every weapon is offered whatever the weapon");
        }

        [Test]
        public void Through_TheThirdBlowCarriesTheWielderAndCutsThePath()
        {
            var behind = new Vector2(0f, 3f);
            var a = Setup(out var w0, out var h0, "WEAPON_LIGHT", null, behind);
            Run(w0, 1.6f, 0f, 0.35f, 0.7f);
            var b = Setup(out var w1, out var h1, "WEAPON_LIGHT", "AUG_WEAPON_LIGHT_THROUGH", behind);
            Run(w1, 1.6f, 0f, 0.35f, 0.7f);
            Assert.Greater(h1.Position.z, h0.Position.z + 1f, "carried further");
            Assert.Less(b[0].Health, a[0].Health, "the one on the path is cut");
        }

        [Test]
        public void Shadow_TheTargetTakesTheBlowAgainLater()
        {
            var a = Setup(out var w0, out _, "WEAPON_DAGGER", null, new Vector2(0f, 0.9f));
            Run(w0, 3f, 0f);
            var b = Setup(out var w1, out _, "WEAPON_DAGGER", "AUG_WEAPON_DAGGER_SHADOW", new Vector2(0f, 0.9f));
            Run(w1, 1.5f, 0f);
            float early = b[0].Health;
            Run(w1, 1.5f);
            Assert.Less(b[0].Health, early - 1f, "the shadow's hit lands after 2 s");
            Assert.Less(b[0].Health, a[0].Health);
        }

        [Test]
        public void Skewer_TheTargetIsThrownFurther()
        {
            var a = Setup(out var w0, out _, "WEAPON_SPEAR", null, new Vector2(0f, 1.5f));
            Run(w0, 2f, 0f);
            var b = Setup(out var w1, out _, "WEAPON_SPEAR", "AUG_WEAPON_SPEAR_SKEWER", new Vector2(0f, 1.5f));
            Run(w1, 2f, 0f);
            Assert.Greater(b[0].Position.z, a[0].Position.z + 2f);
        }

        static TerrainCellKind[] Floors(int size)
        {
            var kinds = new TerrainCellKind[size * size];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = TerrainCellKind.Floor;
            return kinds;
        }

        [Test]
        public void Quake_TheBlowRaisesARowOfBlocks()
        {
            const int size = 16;
            var world = GameplayTestFactory.World();
            world.Terrain = new GridTerrain(size, size, Floors(size), new int[size * size]);
            var hero = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(8.5f, 0f, 2.5f));
            hero.Kit.SetWeapon(Weapon("WEAPON_HEAVY"));
            hero.Loadout.Acquire(Aug("AUG_WEAPON_HEAVY_QUAKE"));
            Run(world, 0.6f, 0f);
            int raised = 0;
            for (int z = 0; z < size; z++) for (int x = 0; x < size; x++) if (world.Terrain.TemporaryAt(x, z) != TemporaryKind.None) raised++;
            Assert.GreaterOrEqual(raised, 3);
        }

        [Test]
        public void Tightrope_TheArrowLeavesAZoneThatKeepsHurting()
        {
            var far = new Vector2(0f, 5f);
            var a = Setup(out var w0, out _, "WEAPON_BOW", null, far);
            Run(w0, 3f, 0f);
            var b = Setup(out var w1, out _, "WEAPON_BOW", "AUG_WEAPON_BOW_TIGHTROPE", far);
            Run(w1, 3f, 0f);
            Assert.Less(b[0].Health, a[0].Health - 1f);
        }

        [Test]
        public void Spin_TheDashFiresACrownOfBolts()
        {
            var side = new Vector2(2.6f, 1.5f); // 60 degrees from the dash: one of the six bolts
            var a = Setup(out var w0, out var h0, "WEAPON_CROSSBOW", null, side);
            RunDash(w0, 1f);
            var b = Setup(out var w1, out var h1, "WEAPON_CROSSBOW", "AUG_WEAPON_CROSSBOW_SPIN", side);
            RunDash(w1, 1f);
            Assert.AreEqual(1000f, a[0].Health, 1e-3f);
            Assert.Less(b[0].Health, 1000f);
        }
    }
}
