using System.Collections.Generic;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The seven weapons of ARMES.md, with the real assets.</summary>
    public sealed class WeaponTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 North = new Vector2(0f, 1f);

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail("missing weapon " + id);
            return null;
        }

        static PlayerSimulation Add(GameplayWorld world, float z, WeaponDefinition weapon = null)
        {
            var p = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, z));
            p.Kit.SetWeapon(weapon);
            return p;
        }

        static void Strike(GameplayWorld world, int steps, bool held = false)
        {
            for (int i = 0; i < steps; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, StrikeHeld = held, Aim = North });
                world.Step(Dt);
            }
        }

        [Test]
        public void Catalog_HasTheWeaponsWithStepMultipleTimes()
        {
            var all = KitCatalog.Weapons();
            Assert.GreaterOrEqual(all.Length, 4);
            foreach (var w in all)
                foreach (float t in new[] { w.startup, w.active, w.recovery })
                    Assert.AreEqual(0f, Mathf.Abs(t / 0.02f - Mathf.Round(t / 0.02f)), 1e-3f, w.id);
        }

        [Test]
        public void Light_ThirdBlowPushesHarder()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, Weapon("WEAPON_LIGHT"));
            var b = Add(world, 1.2f);
            var speeds = new List<float>();
            for (int blow = 0; blow < 3; blow++)
            {
                b.Teleport(new Vector3(0f, 0f, a.Position.z + 1.2f));
                float peak = 0f;
                for (int i = 0; i < 26; i++) // the hit-stop of each blow lengthens it a little
                {
                    world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                    world.Step(Dt);
                    peak = Mathf.Max(peak, b.KnockbackVelocity.magnitude / b.KnockbackMultiplier);
                }
                speeds.Add(peak);
            }
            Assert.AreEqual(4f, speeds[0], 0.5f);
            Assert.AreEqual(4f, speeds[1], 0.5f);
            Assert.AreEqual(9f, speeds[2], 1f);
        }

        [Test]
        public void Heavy_26Damage_NotPushedWhileSwinging()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, Weapon("WEAPON_HEAVY"));
            var b = Add(world, 1.5f);
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = North });
            world.SetCommand(1, new PlayerCommand { Strike = true, Aim = -North });
            world.Step(Dt);
            for (int i = 0; i < 30; i++) world.Step(Dt);
            Assert.AreEqual(74f, b.Health, 0.01f);
            Assert.AreEqual(0f, a.KnockbackVelocity.magnitude, 0.01f, "the heavy wielder is not pushed");
        }

        [Test]
        public void Spear_TipDoublesTheShaft()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_SPEAR"));
            var tip = Add(world, 2.8f);
            Strike(world, 12);
            Assert.AreEqual(82f, tip.Health, 0.01f);
            world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_SPEAR"));
            var shaft = Add(world, 1.2f);
            Strike(world, 12);
            Assert.AreEqual(91f, shaft.Health, 0.01f);
        }

        [Test]
        public void Spear_IsNarrow()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_SPEAR"));
            var side = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(1.2f, 0f, 1.5f));
            Strike(world, 12);
            Assert.AreEqual(100f, side.Health, 0.01f);
        }

        [Test]
        public void Dagger_DoubleInTheBack_AndRepeatsWhileHeld()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_DAGGER"));
            var b = Add(world, 0.9f);
            b.ResetForRound(b.Position, Vector3.forward); // looks away from the attacker: back turned
            Strike(world, 3);
            Assert.AreEqual(90f, b.Health, 0.01f);
            world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_DAGGER"));
            var c = Add(world, 0.9f);
            c.ResetForRound(c.Position, Vector3.back);
            Strike(world, 40, held: true);
            Assert.Less(c.Health, 100f - 5f * 3f);
        }

        [Test]
        public void NoStrike_GoesAboveTheCap()
        {
            var world = GameplayTestFactory.World();
            var big = ScriptableObject.CreateInstance<WeaponDefinition>();
            big.damage = 500f;
            Add(world, 0f, big);
            var b = Add(world, 1f);
            Strike(world, 6);
            Assert.AreEqual(40f, b.Health, 0.01f);
        }

        [Test]
        public void MatchWithKit_ChoosesAWeaponThenPlays()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f);
            Add(world, 3f);
            var round = new RoundController(world, ScriptableObject.CreateInstance<RoundTuning>());
            round.ConfigureKit(KitCatalog.Weapons(), null);
            round.StartMatch(new[] { Vector3.zero, new Vector3(0f, 0f, 3f) }, new[] { 0, 1 });
            Assert.AreEqual(RoundPhase.Countdown, round.Phase);
            Assert.IsNotNull(world.GetPlayer(0).Kit.Weapon);
        }

        static void Hold(GameplayWorld world, int steps, bool press = true, bool held = true)
        {
            for (int i = 0; i < steps; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = press && i == 0, StrikeHeld = held, Aim = North });
                world.Step(Dt);
            }
        }

        [Test]
        public void Crossbow_ThreeBolts_ThenReload_DashReloadsAtOnce()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, Weapon("WEAPON_CROSSBOW"));
            for (int shot = 0; shot < 3; shot++) { Strike(world, 1); Strike(world, 12, false); }
            Assert.AreEqual(0, a.Ammo);
            Strike(world, 1);
            Strike(world, 12, false);
            Assert.AreEqual(0, a.Ammo, "empty: no fourth bolt");
            world.SetCommand(0, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(Dt);
            Assert.AreEqual(3, a.Ammo, "the dash reloaded");
        }

        [Test]
        public void Crossbow_Near10_Far6()
        {
            foreach (var (z, expected) in new[] { (3f, 90f), (6f, 94f) })
            {
                var world = GameplayTestFactory.World();
                Add(world, 0f, Weapon("WEAPON_CROSSBOW"));
                var b = Add(world, z);
                Strike(world, 1);
                Strike(world, 60, false);
                Assert.AreEqual(expected, b.Health, 0.01f, "at " + z + " m");
            }
        }

        [Test]
        public void Bow_FullCharge25_QuickShot7()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_BOW"));
            var b = Add(world, 4f);
            Hold(world, 50, true, true);
            Hold(world, 60, false, false);
            Assert.AreEqual(75f, b.Health, 0.01f);
            world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_BOW"));
            var c = Add(world, 4f);
            Hold(world, 1, true, false);
            Hold(world, 60, false, false);
            Assert.AreEqual(93f, c.Health, 0.01f);
        }

        [Test]
        public void Bow_ReleasedInTheFlash_PiercesEveryone()
        {
            var world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_BOW"));
            var near = Add(world, 3f);
            var far = Add(world, 5f);
            Hold(world, 1 + 5 + 35 + 5, true, true); // 0.10 startup + 0.70 charge, then 0.1 s into the flash
            Hold(world, 60, false, false);
            Assert.Less(near.Health, 100f);
            Assert.Less(far.Health, 100f, "pierced the first");
        }

        [Test]
        public void Disc_ThrownPlantedRecalled_HitsOutAndBack()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, 0f, Weapon("WEAPON_DISC"));
            var b = Add(world, 3f);
            Strike(world, 1);
            for (int i = 0; i < 40; i++) world.Step(Dt);
            Assert.AreEqual(88f, b.Health, 0.01f, "outward 12");
            Assert.AreEqual(DiscPhase.Planted, world.DiscOf(0).Phase);
            b.Teleport(new Vector3(0f, 0f, 4f));
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = North });
            world.Step(Dt);
            Assert.AreEqual(DiscPhase.Returning, world.DiscOf(0).Phase);
            for (int i = 0; i < 40; i++) world.Step(Dt);
            Assert.AreEqual(70f, b.Health, 0.01f, "back 18");
            Assert.IsNull(world.DiscOf(0), "caught");
        }
    }
}
