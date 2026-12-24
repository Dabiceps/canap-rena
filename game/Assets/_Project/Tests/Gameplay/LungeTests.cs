using CanapRena.Gameplay;
using CanapRena.Core.Augmentations;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The lunge of a blow (Hades: the blow carries the body): its length, its brake, the target, the wall, the void, the dash.</summary>
    public sealed class LungeTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 North = new Vector2(0f, 1f);

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail("missing weapon " + id);
            return null;
        }

        static PlayerSimulation Player(GameplayWorld world, string id, Vector3 at)
        {
            var p = world.AddPlayer(GameplayTestFactory.Tuning(), at);
            p.Kit.SetWeapon(Weapon(id));
            return p;
        }

        static float Blow(GameplayWorld world, PlayerSimulation p, Vector2 move = default, System.Action each = null)
        {
            float from = p.Position.z;
            for (int i = 0; i < 80; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North, Move = move });
                world.Step(Dt);
                each?.Invoke();
                if (i > 1 && !p.IsStriking) break;
            }
            return p.Position.z - from;
        }

        [TestCase("WEAPON_LIGHT", 0.4f)]
        [TestCase("WEAPON_DAGGER", 0.3f)]
        [TestCase("WEAPON_SPEAR", 1.0f)]
        [TestCase("WEAPON_HEAVY", 0.5f)]
        [TestCase("WEAPON_DISC", 0.3f)]
        [TestCase("WEAPON_BOW", 0f)]
        [TestCase("WEAPON_CROSSBOW", 0f)]
        public void CarriesTheWielder_FastThenBraked(string id, float expected)
        {
            var world = GameplayTestFactory.World();
            var p = Player(world, id, Vector3.zero);
            float first = 0f, last = 0f, was = 0f;
            float far = Blow(world, p, default, () => { float step = p.Position.z - was; was = p.Position.z; if (step > 1e-4f) { if (first <= 0f) first = step; last = step; } });
            Assert.AreEqual(expected, far, 0.02f);
            if (expected > 0f) Assert.Greater(first, last * 1.5f, "fast at first");
        }

        [Test]
        public void ThirdBlowOfAChain_GoesFurther()
        {
            var world = GameplayTestFactory.World();
            var p = Player(world, "WEAPON_LIGHT", Vector3.zero);
            Assert.AreEqual(0.4f, Blow(world, p), 0.02f);
            Assert.AreEqual(0.4f, Blow(world, p), 0.02f);
            Assert.AreEqual(0.9f, Blow(world, p), 0.02f);
            Assert.AreEqual(0.4f, Blow(world, p), 0.02f);
        }

        [Test]
        public void StopsAtReachOfTheTarget()
        {
            foreach (string id in new[] { "WEAPON_LIGHT", "WEAPON_SPEAR", "WEAPON_DAGGER", "WEAPON_HEAVY" })
            {
                var world = GameplayTestFactory.World();
                var p = Player(world, id, Vector3.zero);
                var w = Weapon(id);
                var other = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, w.range));
                Blow(world, p);
                Assert.Less(other.Health, 100f, id + ": hit");
                Assert.GreaterOrEqual(other.Position.z - p.Position.z, 0.85f, id + ": not into the target");
                world = GameplayTestFactory.World();
                p = Player(world, id, Vector3.zero);
                world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, 0.85f));
                Assert.Less(Mathf.Abs(Blow(world, p)), 0.05f, id + ": already there, no lunge");
            }
        }

        /// <summary>The 3 m of the spear count from where the blow began, its lunge included; the point is what doubles.</summary>
        [TestCase(1.2f, 9f)]
        [TestCase(2.3f, 18f)]
        [TestCase(3.35f, 18f)]
        [TestCase(3.45f, 0f)]
        public void Spear_ReachCountsFromWhereTheBlowBegan(float meters, float damage)
        {
            var world = GameplayTestFactory.World();
            var p = Player(world, "WEAPON_SPEAR", Vector3.zero);
            var other = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, meters));
            Blow(world, p);
            Assert.AreEqual(100f - damage, other.Health, 0.01f);
        }

        [Test]
        public void Dagger_HeldOnTheRun_KeepsEightyFivePercentOfTheRun()
        {
            var world = GameplayTestFactory.World();
            var p = Player(world, "WEAPON_DAGGER", Vector3.zero);
            float from = 0f;
            for (int i = 0; i < 250; i++)
            {
                if (i == 50) from = p.Position.z;
                world.SetCommand(0, new PlayerCommand { StrikeHeld = true, Strike = i == 0, Aim = North, Move = North });
                world.Step(Dt);
            }
            Assert.AreEqual(0.85f, (p.Position.z - from) / (200 * Dt) / p.Stats.Get(StatIds.MoveSpeed), 0.05f);
        }

        [Test]
        public void NeverFallsIntoTheVoid([Values("WEAPON_LIGHT", "WEAPON_SPEAR", "WEAPON_DAGGER", "WEAPON_HEAVY", "WEAPON_DISC")] string id, [Values(0f, 0.1f, 0.35f, 0.7f)] float edge, [Values(false, true)] bool runs)
        {
            var world = GameplayTestFactory.World();
            world.Ground = new RectGroundProbe(new Vector2(-20f, -20f), new Vector2(20f, edge));
            var p = Player(world, id, new Vector3(0f, 0f, runs ? -3f : 0f));
            if (runs) for (int i = 0; i < 60 && p.Position.z < -0.25f; i++) { world.SetCommand(0, new PlayerCommand { Aim = North, Move = North }); world.Step(Dt); }
            float from = p.Position.z;
            for (int i = 0; i < 60; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North, Move = runs && (i == 0 || p.IsStriking && !p.StrikeReleased) ? North : Vector2.zero });
                world.Step(Dt);
                Assert.AreEqual(PlayerLifeState.Alive, p.State, $"fell at step {i}, from {from:0.00} to {p.Position.z:0.00}, edge {edge}");
                Assert.LessOrEqual(p.Position.z, edge + 1e-3f);
            }
        }

        [Test]
        public void OutOfADash_GoesFurther_AndSlides()
        {
            foreach (string id in new[] { "WEAPON_LIGHT", "WEAPON_SPEAR", "WEAPON_DAGGER", "WEAPON_HEAVY" })
            {
                var world = GameplayTestFactory.World();
                var p = Player(world, id, Vector3.zero);
                float from = 0f; bool began = false, slid = false;
                for (int i = 0; i < 90; i++)
                {
                    world.SetCommand(0, new PlayerCommand { Dash = i == 0, Strike = i == 4, Aim = North, Move = i < 3 ? North : Vector2.zero });
                    float was = p.Position.z;
                    world.Step(Dt);
                    if (p.IsStriking && !began) { began = true; from = was; Assert.IsTrue(p.DashBlow, id); }
                    if (p.Action == PlayerAction.StrikeRecovery && p.Position.z - was > 0.01f) slid = true;
                    if (began && !p.IsStriking) break;
                }
                float far = p.Position.z - from;
                Assert.IsTrue(began, id);
                Assert.Greater(far, Weapon(id).lunge[0] + 0.3f, id);
                Assert.IsTrue(slid, id + ": it slides on after the blow");
            }
        }

        [Test]
        public void StickHasASmallInfluence_ThenTheRunComesBack()
        {
            var world = GameplayTestFactory.World();
            var p = Player(world, "WEAPON_LIGHT", Vector3.zero);
            float inBlow = 0f, after = 0f;
            for (int i = 0; i < 40; i++)
            {
                world.SetCommand(0, new PlayerCommand { Strike = i == 0, Aim = North, Move = new Vector2(1f, 0f) });
                float was = p.Position.x;
                world.Step(Dt);
                float speed = (p.Position.x - was) / Dt;
                if (p.Action == PlayerAction.StrikeActive) inBlow = Mathf.Max(inBlow, speed);
                if (p.Action == PlayerAction.StrikeRecovery) after = Mathf.Max(after, speed);
            }
            Assert.Less(inBlow, 1.6f); Assert.Greater(inBlow, 0.5f);
            Assert.Greater(after, 4f, "the end of the recovery is a run");
        }
    }
}
