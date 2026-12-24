using CanapRena.Core.Augmentations;
using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Géant, Arme vivante, Autel and the law Flipper (ROGUELITE.md): each one changes what the player does, in a measurable way.</summary>
    public sealed class MorphGroup1Tests
    {
        const float Dt = GameplayTestFactory.Dt;

        static GameplayWorld Arena(out PlayerSimulation hero, out PlayerSimulation other, float otherZ, MorphKind morph = MorphKind.None, bool walls = false)
        {
            var world = GameplayTestFactory.World();
            if (walls)
            {
                const int size = 25;
                var cells = new TerrainCellKind[size * size];
                for (int i = 0; i < cells.Length; i++) cells[i] = TerrainCellKind.Floor;
                var heights = new float[size * size];
                for (int x = 0; x < size; x++) { cells[16 * size + x] = TerrainCellKind.Block; heights[16 * size + x] = 3f; }
                world.Terrain = new GridTerrain(size, size, cells, new int[size * size], heights, new bool[size * size]);
            }
            var tuning = GameplayTestFactory.Tuning();
            tuning.maxHealth = 1000f;
            hero = world.AddPlayer(tuning, new Vector3(12.5f, 0f, 8.5f));
            other = world.AddPlayer(tuning, new Vector3(12.5f, 0f, 8.5f + otherZ));
            if (morph != MorphKind.None) hero.Kit.SetMorph(MorphCatalog.Get(morph));
            return world;
        }

        static void Run(GameplayWorld world, int ticks, PlayerCommand heroCommand, PlayerCommand? otherCommand = null)
        {
            for (int t = 0; t < ticks; t++)
            {
                world.SetCommand(0, heroCommand);
                if (otherCommand.HasValue) world.SetCommand(1, otherCommand.Value);
                world.Step(Dt);
            }
        }

        [Test]
        public void Giant_IsBigger_Slower_AndItsDashLandingCrushes()
        {
            var normal = Arena(out var a, out _, 10f);
            var giant = Arena(out var g, out var victim, 1.9f, MorphKind.Giant);
            Assert.AreEqual(a.HitRadius * PlayerSimulation.GiantScale, g.HitRadius, 1e-3f);
            Run(normal, 60, new PlayerCommand { Move = new Vector2(0f, 1f) });
            Run(giant, 1, default);
            var g2 = Arena(out var g3, out _, 10f, MorphKind.Giant);
            Run(g2, 60, new PlayerCommand { Move = new Vector2(0f, 1f) });
            Assert.Less(g3.Position.z - 8.5f, a.Position.z - 8.5f, "slower");
            // the landing of the dash: somebody 1.9 m ahead is hit, who would not be by a plain dash that ends 2 m short
            var plain = Arena(out var h, out var v2, 1.9f);
            var cmd = new PlayerCommand { Move = new Vector2(0f, 1f), Aim = new Vector2(0f, 1f) };
            Run(plain, 5, cmd);
            var dash = cmd; dash.Dash = true;
            Run(plain, 1, dash);
            Run(plain, 60, default);
            Run(giant, 5, cmd);
            Run(giant, 1, dash);
            Run(giant, 60, default);
            Assert.Less(victim.Health, 1000f, "slam hit");
            Assert.LessOrEqual(1000f - victim.Health, GameplayWorld.MaxHit + 1e-3f);
            Assert.GreaterOrEqual(victim.Health, 1000f - GameplayWorld.MaxHit);
            Assert.AreEqual(1000f, v2.Health, 1e-3f, "a plain dash does not hurt");
        }

        [Test]
        public void LivingWeapon_NoBlowFromTheHand_TheBladeFliesWhereTheStickSends()
        {
            var world = Arena(out var hero, out var target, 5f, MorphKind.LivingWeapon);
            Run(world, 40, new PlayerCommand { Strike = true, Aim = Vector2.zero });
            Assert.AreEqual(1000f, target.Health, 1e-3f, "the hand strikes nothing");
            var aim = new PlayerCommand { Aim = new Vector2(0f, 1f) };
            Run(world, 90, aim);
            Assert.Less(target.Health, 1000f, "the blade reached the target 5 m away");
            Assert.IsNotNull(world.BladeOf(hero.Id));
            var blade = world.BladeOf(hero.Id);
            Run(world, 90, default);
            Assert.Less(Vector3.Distance(blade.Position, hero.Position), 2f, "no stick: it comes back");
            Assert.LessOrEqual(1000f - target.Health, 200f);
        }

        [Test]
        public void LivingWeapon_TheCardsOfTheStrikeStillApply()
        {
            var plain = Arena(out var h1, out var t1, 5f, MorphKind.LivingWeapon);
            var boosted = Arena(out var h2, out var t2, 5f, MorphKind.LivingWeapon);
            h2.Kit.Stats(Carrier.Strike).SetBase(StatIds.StrikeDamage, 60f);
            var aim = new PlayerCommand { Aim = new Vector2(0f, 1f) };
            Run(plain, 90, aim);
            Run(boosted, 90, aim);
            Assert.Less(t2.Health, t1.Health, "a stronger strike sheet hurts more");
        }

        [Test]
        public void Altar_TheButtonPutsAStatueDown_ItCastsForYou_AndABlowBreaksIt()
        {
            var world = Arena(out var hero, out var enemy, 6f, MorphKind.Altar);
            Run(world, 5, new PlayerCommand { Spell = true });
            var altar = world.AltarOf(hero.Id);
            Assert.IsNotNull(altar, "L1 puts the statue down");
            Assert.AreEqual(0, hero.SpellsCast, "the player did not cast");
            Run(world, 60, default);
            Assert.AreEqual(1000f, enemy.Health, 1e-3f, "the statue waits its period");
            Run(world, 600, default);
            Assert.Less(enemy.Health, 1000f, "the statue cast at the enemy");
            // a blow breaks it
            var world2 = Arena(out var hero2, out var enemy2, 3f, MorphKind.Altar);
            Run(world2, 5, new PlayerCommand { Spell = true });
            Assert.IsNotNull(world2.AltarOf(hero2.Id));
            var spot = world2.AltarOf(hero2.Id).Position;
            enemy2.Teleport(spot + new Vector3(0f, 0f, 1f));
            var strike = new PlayerCommand { Strike = true, Aim = new Vector2(0f, -1f) };
            for (int i = 0; i < 4 && world2.AltarOf(hero2.Id) != null; i++) Run(world2, 40, strike, strike);
            Assert.IsNull(world2.AltarOf(hero2.Id), "broken");
        }

        [Test]
        public void Flipper_AProjectedPlayerBouncesOnTheWall_AndPaysFour()
        {
            float Bounce(bool flipper)
            {
                var world = Arena(out var hero, out var other, 3f, MorphKind.None, true);
                var rules = MatchRules.Open.WithLaw(flipper ? LawKind.Flipper : LawKind.None);
                world.Rules = rules;
                hero.Teleport(new Vector3(12.5f, 0f, 14.5f));
                other.Teleport(new Vector3(2.5f, 0f, 2.5f));
                world.ApplyHit(other, hero, new HitInfo { AttackerId = other.Id, Damage = 0f, Direction = Vector3.forward, Knockback = 14f });
                float before = hero.Health;
                Run(world, 120, default);
                Assert.AreEqual(flipper ? 1 : 0, hero.Bounces, flipper ? "one bounce" : "no bounce without the law");
                return before - hero.Health;
            }
            Assert.AreEqual(0f, Bounce(false), 1e-3f);
            Assert.AreEqual(PlayerSimulation.BounceDamage, Bounce(true), 1e-3f);
        }

        [Test]
        public void Flipper_BounceSendsHimBackFurtherThanWithoutTheLaw()
        {
            float Back(bool flipper)
            {
                var world = Arena(out var hero, out var other, 3f, MorphKind.None, true);
                world.Rules = MatchRules.Open.WithLaw(flipper ? LawKind.Flipper : LawKind.None);
                hero.Teleport(new Vector3(12.5f, 0f, 14.5f));
                other.Teleport(new Vector3(2.5f, 0f, 2.5f));
                world.ApplyHit(other, hero, new HitInfo { AttackerId = other.Id, Damage = 0f, Direction = Vector3.forward, Knockback = 14f });
                Run(world, 150, default);
                return hero.Position.z;
            }
            Assert.Less(Back(true), Back(false) - 0.3f);
        }
    }
}
