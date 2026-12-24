using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The rules the client asked for after playing (PLAN_RETOURS_V6 §2): bow, heavy sword, disc, zigzag. The frost band is in SpellLotTests.Frost.</summary>
    public sealed class PlayFeedbackTests
    {
        const float Dt = 0.02f;
        static readonly Vector2 North = new Vector2(0f, 1f), East = new Vector2(1f, 0f);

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

        static void Step(GameplayWorld world, PlayerCommand command, int steps = 1)
        {
            for (int i = 0; i < steps; i++) { world.SetCommand(0, command); world.Step(Dt); }
        }

        /// <summary>size x size cells of level 0; height 0 = floor, above = a destructible block, below = void.</summary>
        static GridTerrain Ground(int size, System.Func<int, int, float> height)
        {
            var kinds = new TerrainCellKind[size * size];
            var heights = new float[size * size];
            var fragile = new bool[size * size];
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                {
                    int i = z * size + x;
                    float h = height(x, z);
                    kinds[i] = h < 0f ? TerrainCellKind.Void : h > 0f ? TerrainCellKind.Block : TerrainCellKind.Floor;
                    heights[i] = Mathf.Max(0f, h);
                    fragile[i] = h > 0f;
                }
            return new GridTerrain(size, size, kinds, new int[size * size], heights, null, fragile);
        }

        // ---- 1. Bow ----

        [Test]
        public void Bow_TurnsFreelyWhileDrawn_TheArrowLeavesWhereItAims()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_BOW");
            Step(world, new PlayerCommand { Strike = true, StrikeHeld = true, Aim = North });
            for (int i = 0; i <= 30; i++)
            {
                float angle = i * 6f * Mathf.Deg2Rad; // half a turn, during the startup then the charge
                var aim = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                Step(world, new PlayerCommand { StrikeHeld = true, Aim = aim });
                Assert.AreEqual(PlayerAction.StrikeStartup, a.Action);
                Assert.Less(Vector3.Angle(PlayerCommand.ToWorld(aim), a.LookDirection), 0.1f, "the model and the legs follow, step " + i);
            }
            Step(world, new PlayerCommand { StrikeHeld = true, Move = East }, 3); // no aim: where it walks
            Assert.Less(Vector3.Angle(Vector3.right, a.LookDirection), 0.1f);
            Assert.AreEqual(0, world.Projectiles.Count);
            Step(world, new PlayerCommand { Aim = new Vector2(-1f, 0f) }); // let go while already aiming elsewhere
            Assert.AreEqual(1, world.Projectiles.Count);
            Assert.Less(Vector3.Angle(Vector3.left, world.Projectiles[0].Direction), 0.1f, "the aim of the release, not of the press");
            Step(world, new PlayerCommand { Aim = North });
            Assert.Less(Vector3.Angle(Vector3.left, a.LookDirection), 0.1f, "locked once the arrow is gone");
        }

        [Test]
        public void Bow_TheAimAssistIsTheOneOfTheRelease()
        {
            var world = GameplayTestFactory.World();
            Add(world, Vector3.zero, "WEAPON_BOW");
            var b = Add(world, new Vector3(0f, 0f, 6f));
            Step(world, new PlayerCommand { Strike = true, StrikeHeld = true });
            Step(world, new PlayerCommand { StrikeHeld = true }, 20);
            b.Teleport(new Vector3(0.8f, 0f, 6f)); // about 8 degrees aside: still inside the cone
            Step(world, default);
            Assert.Less(Vector3.Angle(new Vector3(0.8f, 0f, 6f), world.Projectiles[0].Direction), 0.1f);
        }

        // ---- 2. Heavy sword ----

        [Test]
        public void Heavy_OnARoof_BreaksNothingUnderItsFeet()
        {
            var world = GameplayTestFactory.World();
            var terrain = Ground(12, (x, z) => 1f);
            world.Terrain = terrain;
            var a = Add(world, new Vector3(5.2f, 1f, 5.3f), "WEAPON_HEAVY");
            int before = terrain.Version;
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            Step(world, new PlayerCommand { Aim = North }, 45);
            Assert.AreEqual(before, terrain.Version, "neither its cell nor the ground around");
            Assert.AreEqual(1f, a.Position.y, 1e-3f);
        }

        [Test]
        public void Heavy_BreaksWhatStandsInFront_NotBehindNorOutOfReach()
        {
            var world = GameplayTestFactory.World();
            // a roof of height 1, higher blocks in front (z 6), far in front (z 9) and behind (z 4)
            var terrain = Ground(12, (x, z) => x == 5 && (z == 6 || z == 9 || z == 4) ? 2f : 1f);
            world.Terrain = terrain;
            Add(world, new Vector3(5.5f, 1f, 5.5f), "WEAPON_HEAVY");
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            Step(world, new PlayerCommand { Aim = North }, 45);
            Assert.AreEqual(TerrainCellKind.Floor, terrain.KindAt(5, 6), "in front");
            int broken = 0;
            for (int i = 0; i < 144; i++) if (terrain.KindAt(i % 12, i / 12) != TerrainCellKind.Block) broken++;
            Assert.AreEqual(1, broken, "nothing else");
        }

        // ---- 3. Disc ----

        // The thrower stands on a block 3 m high (z 0 to 3); the street starts at z 4.
        static GameplayWorld Ledge(System.Func<int, float> street, out PlayerSimulation thrower, out GridTerrain terrain)
        {
            var world = GameplayTestFactory.World();
            world.Terrain = terrain = Ground(20, (x, z) => z < 4 ? 3f : street(z));
            thrower = Add(world, new Vector3(10.5f, 3f, 3.5f), "WEAPON_DISC");
            return world;
        }

        static List<float> Fall(GameplayWorld world)
        {
            var heights = new List<float>();
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            for (int i = 0; i < 100; i++)
            {
                Step(world, new PlayerCommand { Aim = North });
                var disc = world.DiscOf(0);
                if (disc == null || disc.Phase == DiscPhase.Out) continue;
                if (disc.Phase != DiscPhase.Falling) break;
                heights.Add(disc.Position.y);
            }
            return heights;
        }

        [Test]
        public void Disc_ThrownFromAbove_DropsAndPlantsInTheGround()
        {
            var world = Ledge(z => 0f, out var a, out _);
            var under = Add(world, new Vector3(10.5f, 0f, 7f));
            var heights = Fall(world);
            var disc = world.DiscOf(0);
            Assert.AreEqual(DiscPhase.Planted, disc.Phase);
            Assert.AreEqual(0f, disc.Position.y, 1e-3f);
            Assert.AreEqual(a.Position.z + 6.7f, disc.Position.z, 0.05f, "straight down from the end of its reach, counted from where the lunge took him");
            Assert.That(heights.Count * Dt, Is.InRange(0.2f, 0.6f), "a short fall that can be read");
            for (int i = 1; i < heights.Count; i++) Assert.Less(heights[i], heights[i - 1]);
            Assert.AreEqual(100f, under.Health, 0.01f, "it flew 3 m above that head");

            a.Teleport(new Vector3(disc.Position.x, 3f, disc.Position.z));
            Step(world, default);
            Assert.IsNotNull(world.DiscOf(0), "not picked up from 3 m above");
            Step(world, default, 40); // the thrower lands on it
            Assert.IsNull(world.DiscOf(0), "picked up on the ground");
        }

        [Test]
        public void Disc_AgainstABlock_DropsInFrontOfIt_AndComesBackUpToTheHand()
        {
            var world = Ledge(z => z == 8 ? 6f : 0f, out _, out _);
            Fall(world);
            var disc = world.DiscOf(0);
            Assert.AreEqual(DiscPhase.Planted, disc.Phase);
            Assert.AreEqual(0f, disc.Position.y, 1e-3f);
            Assert.That(disc.Position.z, Is.InRange(7.5f, 8f));
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            Assert.AreEqual(DiscPhase.Returning, disc.Phase);
            for (int i = 0; i < 40 && world.DiscOf(0) != null; i++) Step(world, default);
            Assert.IsNull(world.DiscOf(0), "caught");
            Assert.AreEqual(3f, disc.Position.y, 0.5f, "at the height of the hand");
        }

        [Test]
        public void Disc_OverTheVoid_ComesBack_AndDropsAgainWhenItsBlockBreaks()
        {
            var world = Ledge(z => z >= 7 ? -1f : 0f, out _, out _);
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            var seen = DiscPhase.Out;
            for (int i = 0; i < 60 && seen == DiscPhase.Out; i++) { Step(world, default); if (world.DiscOf(0) != null) seen = world.DiscOf(0).Phase; }
            Assert.AreEqual(DiscPhase.Returning, seen, "never planted over the void");

            world = Ledge(z => z >= 9 ? 1f : 0f, out _, out var terrain);
            Fall(world);
            var disc = world.DiscOf(0);
            Assert.AreEqual(1f, disc.Position.y, 1e-3f, "on the low block");
            terrain.DestroyBlock(10, Mathf.FloorToInt(disc.Position.z));
            Step(world, default, 20);
            Assert.AreEqual(DiscPhase.Planted, disc.Phase);
            Assert.AreEqual(0f, disc.Position.y, 1e-3f);
        }

        [Test]
        public void Disc_ThrownWithItsNoseInAWall_DoesNotClimbOnIt()
        {
            var world = GameplayTestFactory.World();
            world.Terrain = Ground(20, (x, z) => z == 6 ? 4f : 0f);
            Add(world, new Vector3(10.5f, 0f, 5.55f), "WEAPON_DISC");
            Step(world, new PlayerCommand { Strike = true, Aim = North });
            for (int i = 0; i < 40; i++)
            {
                Step(world, new PlayerCommand { Aim = North });
                if (world.DiscOf(0) != null) Assert.AreEqual(0f, world.DiscOf(0).Position.y, 1e-3f);
            }
        }

        // ---- 5. Zigzag, seen by the simulation (the real pad is in ZigzagPadTests) ----

        [Test]
        public void Zigzag_TurnsToTheAimOfThePress_ElseToTheMove_AndNoEarlyPressIsLost()
        {
            foreach (int wait in new[] { 0, 1, 5 }) // pressed again from the very next step
                foreach (bool aims in new[] { true, false })
                {
                    var world = GameplayTestFactory.World();
                    var a = Add(world, Vector3.zero);
                    foreach (var s in KitCatalog.Spells()) if (s.id == "SPELL_ZIGZAG") a.Kit.SetSpell(0, s);
                    Step(world, new PlayerCommand { Spell = true, Aim = North });
                    Step(world, new PlayerCommand { Aim = North }, wait);
                    Assert.AreEqual(3, world.Projectiles[0].TurnsLeft);
                    Step(world, new PlayerCommand { Spell = true, Aim = aims ? East : Vector2.zero, Move = new Vector2(-1f, 0f) });
                    Assert.AreEqual(2, world.Projectiles[0].TurnsLeft, "the press is taken, wait " + wait);
                    Assert.Less(Vector3.Angle(aims ? Vector3.right : Vector3.left, world.Projectiles[0].Direction), 0.1f);
                }
        }

        [Test]
        public void Zigzag_TurnsWhileTheCasterStrikes()
        {
            var world = GameplayTestFactory.World();
            var a = Add(world, Vector3.zero, "WEAPON_HEAVY");
            foreach (var s in KitCatalog.Spells()) if (s.id == "SPELL_ZIGZAG") a.Kit.SetSpell(0, s);
            Step(world, new PlayerCommand { Spell = true, Aim = North });
            Step(world, new PlayerCommand { Strike = true, Aim = North }, 3);
            Assert.IsTrue(a.IsStriking);
            Step(world, new PlayerCommand { Spell = true, Aim = East });
            Assert.Less(Vector3.Angle(Vector3.right, world.Projectiles[0].Direction), 0.1f);
        }
    }
}
