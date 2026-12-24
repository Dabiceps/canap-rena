using System.Collections.Generic;
using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 3, body augmentations read from the real assets: Vampire, Herisson, Atterrissage, Troisieme temps, Echo, and the
    /// OnHurt / OnDashEnd triggers. Defaults: 100 HP, strike 12 damage / 1.6 m / cycle 0.36 s, dash 4 m in 0.15 s, spell 15 damage, dt 0.01.
    /// </summary>
    public sealed class Passe3BodyTests
    {
        const float Tol = 0.01f;
        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static void Give(PlayerSimulation player, string id, int level = 1)
        {
            var definition = Aug(id);
            for (int i = 0; i < level; i++) player.Loadout.Acquire(definition);
        }

        static void Val(string id, string key, int level, float expected)
        {
            Assert.IsTrue(Aug(id).TryGetValue(key, level, out float v), $"{id}: no value '{key}' at level {level}");
            Assert.AreEqual(expected, v, 1e-4f, $"{id} {key} level {level}");
        }

        static HitInfo HitWith(int attackerId, float damage, AugTag tags, float knockback = 0f)
            => new HitInfo { AttackerId = attackerId, Damage = damage, Knockback = knockback, Direction = Vector3.right, Tags = tags };

        // ---- Vampire ----

        [Test]
        public void Vampire_Values()
        {
            Val("AUG_DEF_VAMP", "fraction", 1, 0.12f);
            Val("AUG_DEF_VAMP", "fraction", 2, 0.17f);
            Val("AUG_DEF_VAMP", "fraction", 3, 0.22f);
        }

        [Test]
        public void Vampire_100DamageHeals12_CappedAtMaxHealth()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(3f, 0f, 0f));
            Give(a, "AUG_DEF_VAMP");
            a.ReceiveHit(HitWith(b.Id, 50f, AugTag.MELEE));
            Assert.AreEqual(50f, a.Health, Tol);
            world.ApplyHit(a, b, HitWith(a.Id, 100f, AugTag.MELEE));
            Assert.AreEqual(62f, a.Health, Tol, "12 % of 100 damage");

            var c = world.AddPlayer(Tuning(), new Vector3(6f, 0f, 0f));
            world.HealSelf(a.Id, 100f);
            a.ReceiveHit(HitWith(c.Id, 5f, AugTag.MELEE));
            Assert.AreEqual(95f, a.Health, Tol);
            world.ApplyHit(a, c, HitWith(a.Id, 100f, AugTag.MELEE));
            Assert.AreEqual(a.MaxHealth, a.Health, Tol, "capped at max health");
        }

        [Test]
        public void Vampire_Level2Heals17Percent()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(3f, 0f, 0f));
            Give(a, "AUG_DEF_VAMP", 2);
            a.ReceiveHit(HitWith(b.Id, 50f, AugTag.MELEE));
            world.ApplyHit(a, b, HitWith(a.Id, 40f, AugTag.PROJ));
            Assert.AreEqual(50f + 6.8f, a.Health, Tol);
        }

        // ---- Herisson (OnHurt) ----

        [Test]
        public void Thorns_Values()
        {
            Val("AUG_DEF_THORNS", "ratio", 1, 0.3f);
        }

        [Test]
        public void Thorns_MeleeHitReflects30Percent_AndPushesTheAttackerBack()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Give(b, "AUG_DEF_THORNS");
            var hurt = Listen(b, TriggerKind.OnHurt);
            world.ApplyHit(a, b, HitWith(a.Id, 30f, AugTag.MELEE));
            Assert.AreEqual(70f, b.Health, Tol);
            Assert.AreEqual(91f, a.Health, Tol, "30 % of 30");
            Assert.Less(a.KnockbackVelocity.x, 0f, "the attacker is pushed away from the defender");
            Assert.AreEqual(1, hurt.Calls.Count);
            Assert.AreEqual(a.Id, hurt.Calls[0].args.TargetId, "OnHurt carries the attacker");
            Assert.AreEqual(30f, hurt.Calls[0].args.Amount, Tol);
        }

        [Test]
        public void Thorns_SpellHitReflectsNothing()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Give(b, "AUG_DEF_THORNS");
            world.ApplyHit(a, b, HitWith(a.Id, 30f, AugTag.PROJ));
            Assert.AreEqual(70f, b.Health, Tol);
            Assert.AreEqual(100f, a.Health, Tol);
        }

        [Test]
        public void Thorns_TwoHedgehogsDoNotLoop()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Give(a, "AUG_DEF_THORNS");
            Give(b, "AUG_DEF_THORNS");
            var hurtA = Listen(a, TriggerKind.OnHurt);
            world.ApplyHit(a, b, HitWith(a.Id, 30f, AugTag.MELEE));
            Assert.AreEqual(70f, b.Health, Tol);
            Assert.AreEqual(91f, a.Health, Tol, "one reflect, no ping-pong");
            Assert.AreEqual(0, hurtA.Calls.Count, "a reflect does not fire OnHurt");
        }

        [Test]
        public void Thorns_AKillingBlowReflectsNothing_NoMutualDeath()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Give(b, "AUG_DEF_THORNS");
            b.ReceiveHit(HitWith(a.Id, 80f, AugTag.MELEE));
            var hurt = Listen(b, TriggerKind.OnHurt);
            world.ApplyHit(a, b, HitWith(a.Id, 30f, AugTag.MELEE));
            Assert.AreEqual(PlayerLifeState.Dead, b.State);
            Assert.AreEqual(100f, a.Health, Tol, "the dead defender throws nothing back");
            Assert.AreEqual(PlayerLifeState.Alive, a.State);
            Assert.AreEqual(0, hurt.Calls.Count, "no OnHurt on a killing blow");
        }

        // ---- Atterrissage (OnDashEnd) ----

        [Test]
        public void DashImpact_Values()
        {
            Val("AUG_DASH_IMPACT", "radius", 1, 2f);
            Val("AUG_DASH_IMPACT", "damage", 1, 10f);
            Val("AUG_DASH_IMPACT", "damage", 2, 14f);
            Val("AUG_DASH_IMPACT", "damage", 3, 18f);
        }

        static PlayerCommand DashRight(int t) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 };

        [Test]
        public void DashImpact_ExplodesAtTheEndOfTheDash_NoSelfDamage()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(5.6f, 0f, 0f));
            Give(a, "AUG_DASH_IMPACT");
            var ended = Listen(a, TriggerKind.OnDashEnd);
            Run(world, 5, (t, id) => id == a.Id ? DashRight(t) : default);
            Assert.AreEqual(100f, b.Health, Tol, "nothing while the dash is still going");
            Assert.AreEqual(0, ended.Calls.Count);
            Run(world, 25, (t, id) => default);
            Assert.AreEqual(90f, b.Health, Tol, "10 damage explosion where the dash ended (x = 4)");
            Assert.AreEqual(100f, a.Health, Tol, "no self damage");
            Assert.AreEqual(1, ended.Calls.Count);
            Assert.AreEqual(4f, ended.Calls[0].args.Position.x, 0.1f);
            Assert.AreEqual(AugTag.DASH, ended.Calls[0].args.SubjectTags);
        }

        [Test]
        public void DashImpact_NothingWhenAFreezeCutsTheDash()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(5.6f, 0f, 0f));
            Give(a, "AUG_DASH_IMPACT");
            var ended = Listen(a, TriggerKind.OnDashEnd);
            Run(world, 3, (t, id) => id == a.Id ? DashRight(t) : default);
            var freeze = new StatusRequest { SourceId = b.Id, TargetId = a.Id, StatusId = "TEST_FROST", Duration = 3f, SlowPerStack = 0.1f, MaxStacks = 2, LockDuration = 1f };
            world.ApplyStatus(in freeze);
            world.ApplyStatus(in freeze);
            Run(world, 40, (t, id) => default);
            Assert.AreEqual(100f, b.Health, Tol);
            Assert.AreEqual(0, ended.Calls.Count, "a cut dash never ends");
        }

        sealed class LedgeGround : IGroundProbe
        {
            public bool HasGround(Vector3 p) => p.x < 2.5f;
        }

        [Test]
        public void DashImpact_NothingWhenTheDashEndsOverTheVoid()
        {
            var world = World(new LedgeGround());
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 1f));
            Give(a, "AUG_DASH_IMPACT");
            var ended = Listen(a, TriggerKind.OnDashEnd);
            Run(world, 30, (t, id) => id == a.Id ? DashRight(t) : default);
            Assert.AreEqual(0, ended.Calls.Count, "a dash that ends in a fall does not land");
            Assert.AreEqual(100f, b.Health, Tol);
        }

        // ---- Troisieme temps ----

        [Test]
        public void Third_Values()
        {
            Val("AUG_MELEE_THIRD", "chainEvery", 1, 3f);
            Val("AUG_MELEE_THIRD", "radius", 1, 2f);
            Val("AUG_MELEE_THIRD", "damage", 1, 10f);
        }

        static PlayerCommand StrikeToward(bool press) => new PlayerCommand { Strike = press, Aim = new Vector2(1f, 0f) };

        [Test]
        public void Third_ThirdStrikeOfAChainReleasesAShockwave_FirstTwoDoNot()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            // 2.3 m away: out of strike reach (1.6 + 0.4), inside the shockwave (2 + 0.4).
            var b = world.AddPlayer(Tuning(), new Vector3(2.3f, 0f, 0f));
            Give(a, "AUG_MELEE_THIRD");
            Run(world, 60, (t, id) => id == a.Id ? StrikeToward(true) : default);
            Assert.AreEqual(2, a.StrikeChain, "two strikes so far");
            Assert.AreEqual(100f, b.Health, Tol, "strikes 1 and 2: no shockwave");
            Run(world, 40, (t, id) => id == a.Id ? StrikeToward(true) : default);
            Assert.AreEqual(3, a.StrikeChain);
            Assert.AreEqual(90f, b.Health, Tol, "strike 3: 10 damage shockwave");
            Assert.AreEqual(100f, a.Health, Tol);
        }

        [Test]
        public void Third_ThirdStrikeAfterA1SecondPauseIsAFreshChain()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(2.3f, 0f, 0f));
            Give(a, "AUG_MELEE_THIRD");
            // Presses at ticks 0, 40 (chain of 2), then 100 ticks (1 s) of silence and a third press.
            Run(world, 60, (t, id) => id == a.Id ? StrikeToward(t == 0 || t == 40) : default);
            Assert.AreEqual(2, a.StrikeChain);
            Run(world, 160, (t, id) => id == a.Id ? StrikeToward(t == 140) : default);
            Assert.AreEqual(1, a.StrikeChain, "the pause broke the chain");
            Assert.AreEqual(100f, b.Health, Tol, "no shockwave");
        }

        // ---- Echo ----

        [Test]
        public void Echo_Values()
        {
            Val("AUG_PRISM_ECHO", "delay", 1, 0.4f);
            Val("AUG_PRISM_ECHO", "damageFactor", 1, 0.6f);
        }

        static string RunEcho(out List<(int tick, float damage, int generation)> echoes)
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            Give(a, "AUG_PRISM_ECHO");
            echoes = new List<(int, float, int)>();
            var seen = new HashSet<int>();
            var log = new StringBuilder();
            for (int t = 0; t < 120; t++)
            {
                world.SetCommand(a.Id, new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });
                world.Step(Dt);
                foreach (var p in world.Projectiles)
                {
                    if (seen.Add(p.Id)) echoes.Add((t, p.Damage, p.Generation));
                    log.Append(t).Append(':').Append(p.Id).Append(':').Append(p.Position.x.ToString("F4")).Append(';');
                }
            }
            return log.ToString();
        }

        [Test]
        public void Echo_SecondSpellAt60PercentDamage_035sLater_AndNoEchoOfTheEcho()
        {
            RunEcho(out var spawned);
            Assert.AreEqual(2, spawned.Count, "the spell and exactly one echo");
            Assert.AreEqual(0, spawned[0].generation);
            Assert.AreEqual(15f, spawned[0].damage, Tol);
            Assert.AreEqual(1, spawned[1].generation, "the echo is generation 1");
            Assert.AreEqual(9f, spawned[1].damage, Tol, "60 % of 15");
            Assert.AreEqual(40, spawned[1].tick - spawned[0].tick, 1, "0.4 s later (BUILDS.md)");
        }

        [Test]
        public void Echo_IsDeterministic()
        {
            string first = RunEcho(out _);
            string second = RunEcho(out _);
            Assert.AreEqual(first, second);
        }

        [Test]
        public void Echo_QueueIsEmptiedWhenTheOwnerDies()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 8f));
            Give(a, "AUG_PRISM_ECHO");
            int echoes = 0;
            var seen = new HashSet<int>();
            for (int t = 0; t < 100; t++)
            {
                world.SetCommand(a.Id, new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });
                if (t == 10) world.ApplyHit(b, a, HitWith(b.Id, 500f, AugTag.PROJ));
                world.Step(Dt);
                foreach (var p in world.Projectiles) if (seen.Add(p.Id) && p.Generation == 1) echoes++;
            }
            Assert.AreEqual(PlayerLifeState.Dead, a.State);
            Assert.AreEqual(0, echoes, "no echo from a dead player");
        }

        [Test]
        public void Echo_QueueIsEmptiedAtRoundEnd()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            Give(a, "AUG_PRISM_ECHO");
            int echoes = 0;
            var seen = new HashSet<int>();
            for (int t = 0; t < 100; t++)
            {
                world.SetCommand(a.Id, new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) });
                if (t == 10) world.ClearProjectiles();
                world.Step(Dt);
                foreach (var p in world.Projectiles) if (seen.Add(p.Id) && p.Generation == 1) echoes++;
            }
            Assert.AreEqual(0, echoes);
        }
    }
}
