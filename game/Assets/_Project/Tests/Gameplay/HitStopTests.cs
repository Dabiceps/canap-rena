using System.Collections.Generic;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>FEEL §3: the two players of a blow wait, nobody else; a player never takes more than 80 ms in 300 ms.</summary>
    public sealed class HitStopTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 North = new Vector2(0f, 1f);

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail("missing weapon " + id);
            return null;
        }

        static PlayerSimulation Add(GameplayWorld world, Vector3 at, string weapon = null)
        {
            var p = world.AddPlayer(GameplayTestFactory.Tuning(), at);
            if (weapon != null) p.Kit.SetWeapon(Weapon(weapon));
            return p;
        }

        static void StrikeSteps(GameplayWorld world, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                world.Step(Dt);
            }
        }

        [Test]
        public void ABlow_StopsTheTarget_NotTheAttackerNorTheThird()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            var c = Add(world, new Vector3(8f, 0f, 0f));
            StrikeSteps(world, 4);
            Assert.Greater(b.FreezeRemaining, 0f);
            Assert.AreEqual(0f, a.FreezeRemaining);
            Assert.AreEqual(0f, c.FreezeRemaining);
        }

        [Test]
        public void Durations_Dagger20_Light40_Heavy80()
        {
            foreach (var (weapon, expected) in new[] { ("WEAPON_DAGGER", 0.02f), ("WEAPON_LIGHT", 0.04f), ("WEAPON_HEAVY", 0.08f) })
            {
                var world = GameplayTestFactory.World();
                Add(world, Vector3.zero, weapon);
                var b = Add(world, new Vector3(0f, 0f, 0.9f));
                b.ResetForRound(b.Position, Vector3.back); // facing the attacker: no back bonus
                float peak = 0f;
                for (int i = 0; i < 40; i++)
                {
                    world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                    world.Step(Dt);
                    peak = Mathf.Max(peak, b.FreezeRemaining);
                }
                Assert.AreEqual(expected, peak, 0.011f, weapon);
            }
        }

        [Test]
        public void TheTargetStaysPut_ThenTheKnockbackCoversTheSameDistance()
        {
            float Final(bool stop)
            {
                var tuning = GameplayTestFactory.Tuning();
                if (!stop) tuning.hitStopMin = tuning.hitStopMax = 0f;
                var world = GameplayTestFactory.World();
                Add(world, Vector3.zero, "WEAPON_LIGHT");
                var b = world.AddPlayer(tuning, new Vector3(0f, 0f, 1.2f));
                float held = -1f, first = b.Position.z;
                for (int i = 0; i < 60; i++)
                {
                    world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                    world.Step(Dt);
                    if (b.FreezeRemaining > 0f) held = b.Position.z;
                }
                if (stop) Assert.Greater(held, 0f, "it froze");
                return b.Position.z;
            }
            Assert.AreEqual(Final(false), Final(true), 0.001f);
        }

        [Test]
        public void ProtectedOrDashingTargets_AreNotStopped()
        {
            var world = GameplayTestFactory.World();
            Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            world.SetCommand(1, new PlayerCommand { Dash = true, Move = new Vector2(0f, -1f) });
            world.Step(Dt);
            Assert.AreEqual(PlayerAction.Dash, b.Action);
            Assert.AreEqual(0f, b.Freeze(0.08f, world.Clock), "no stop in the middle of a dash");
        }

        [Test]
        public void HeavySword_IsNeverStoppedWhileSwinging()
        {
            var world = GameplayTestFactory.World();
            var heavy = Add(world, Vector3.zero, "WEAPON_HEAVY");
            var b = Add(world, new Vector3(0f, 0f, 1.5f));
            world.SetCommand(0, new PlayerCommand { Strike = true, Aim = North });
            world.Step(Dt);
            Assert.AreEqual(0f, heavy.Freeze(0.08f, world.Clock));
        }

        [Test]
        public void ATimerKeepsRunningDuringTheStop()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            world.SetCommand(1, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(Dt);
            for (int i = 0; i < 12; i++) world.Step(Dt);
            Assert.AreNotEqual(PlayerAction.Dash, b.Action);
            float cooldown = b.DashCooldownRemaining;
            Assert.Greater(cooldown, 0f);
            Assert.Greater(b.Freeze(0.08f, world.Clock), 0f);
            world.Step(Dt);
            Assert.Greater(b.FreezeRemaining, 0f, "still stopped");
            Assert.Less(b.DashCooldownRemaining, cooldown, "recharge goes on");
        }

        [Test]
        public void SelfDamage_AndHitsWithoutAttacker_DoNotFreeze()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero);
            var b = Add(world, new Vector3(0f, 0f, 3f));
            world.ApplyHit(null, b, new HitInfo { AttackerId = -1, Damage = 10f });
            world.ApplyHit(a, a, new HitInfo { AttackerId = 0, Damage = 10f });
            Assert.AreEqual(0f, a.FreezeRemaining);
            Assert.AreEqual(0f, b.FreezeRemaining);
        }

        [Test]
        public void ThreeAttackersAndADagger_NeverMoreThan80msPer300ms()
        {
            var world = GameplayTestFactory.World();
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 100000f;
            var target = world.AddPlayer(tough, Vector3.zero);
            var a = Add(world, new Vector3(0f, 0f, -0.8f), "WEAPON_DAGGER");
            var b = Add(world, new Vector3(0.8f, 0f, 0f), "WEAPON_LIGHT");
            var c = Add(world, new Vector3(-0.8f, 0f, 0f), "WEAPON_LIGHT");
            var frozen = new List<bool>();
            for (int i = 0; i < 150; i++)
            {
                frozen.Add(target.FreezeRemaining > 0f);
                world.SetCommand(1, new PlayerCommand { Strike = i % 5 == 0, StrikeHeld = true, Aim = North });
                world.SetCommand(2, new PlayerCommand { Strike = i % 5 == 0, Aim = new Vector2(-1f, 0f) });
                world.SetCommand(3, new PlayerCommand { Strike = i % 5 == 0, Aim = new Vector2(1f, 0f) });
                world.Step(Dt);
            }
            int window = Mathf.RoundToInt(0.3f / Dt), worst = 0;
            for (int i = 0; i + window <= frozen.Count; i++)
            {
                int n = 0;
                for (int j = 0; j < window; j++) if (frozen[i + j]) n++;
                worst = Mathf.Max(worst, n);
            }
            Assert.Greater(worst, 0, "the test did freeze something");
            Assert.LessOrEqual(worst * Dt, 0.08f + Dt + 1e-4f, "80 ms per 300 ms (one step of rounding)");
        }

        [Test]
        public void ADashThatIsReady_FreesTheTargetAtTheSameStep()
        {
            var world = GameplayTestFactory.World();
            Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            b.Freeze(0.08f, world.Clock);
            world.SetCommand(1, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(Dt);
            Assert.AreEqual(PlayerAction.Dash, b.Action);
            Assert.AreEqual(0f, b.FreezeRemaining);
        }
    }
}
