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
                for (int i = 0; i < 17; i++)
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
            b.ResetForRound(b.Position, North); // looks away from the attacker: back turned
            Strike(world, 3);
            Assert.AreEqual(90f, b.Health, 0.01f);
            world = GameplayTestFactory.World();
            Add(world, 0f, Weapon("WEAPON_DAGGER"));
            var c = Add(world, 0.9f);
            c.ResetForRound(c.Position, -North);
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
    }
}
