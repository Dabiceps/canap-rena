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

        [Test]
        public void ABlow_FreezesTheTwo_NotTheThird()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            var c = Add(world, new Vector3(8f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                world.Step(Dt);
            }
            Assert.Greater(a.FreezeRemaining, 0f);
            Assert.Greater(b.FreezeRemaining, 0f);
            Assert.AreEqual(0f, c.FreezeRemaining);
            Assert.LessOrEqual(a.FreezeRemaining, 0.08f + 1e-4f);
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
        public void ABufferedDash_SurvivesTheFreeze()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_LIGHT");
            var b = Add(world, new Vector3(0f, 0f, 1.2f));
            for (int i = 0; i < 4; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North });
                world.Step(Dt);
            }
            Assert.Greater(a.FreezeRemaining, 0f);
            world.SetCommand(0, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f) });
            world.Step(Dt);
            for (int i = 0; i < 10; i++) world.Step(Dt);
            Assert.Greater(Mathf.Abs(a.Position.x) + Mathf.Abs(a.Position.z), 1.5f, "the dash pressed during the stop went off afterwards");
        }
    }
}
