using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    public sealed class PlayerSimulationTests
    {
        // ---- Movement (GDD §9.1: 6 m/s, 0.08 s to max speed, 0.06 s to stop, dead zone 0.2) ----

        [Test]
        public void Acceleration_ReachesMaxSpeedIn008Seconds()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);

            Run(world, 7, (t, id) => Move(1f, 0f));
            Assert.Less(p.MoveVelocity.magnitude, 6f - 0.5f, "not yet at max speed after 0.07 s");

            Run(world, 1, (t, id) => Move(1f, 0f));
            Assert.AreEqual(6f, p.MoveVelocity.magnitude, 1e-3f, "max speed after 0.08 s");
            Assert.AreEqual(Vector3.right, p.Facing, "rotation is instant toward the stick");
        }

        [Test]
        public void Braking_StopsIn006Seconds()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            Run(world, 20, (t, id) => Move(0f, 1f));
            Assert.AreEqual(6f, p.MoveVelocity.magnitude, 1e-3f);

            Run(world, 5, (t, id) => default);
            Assert.Greater(p.MoveVelocity.magnitude, 0.5f, "still sliding after 0.05 s");

            Run(world, 1, (t, id) => default);
            Assert.AreEqual(0f, p.MoveVelocity.magnitude, 1e-3f, "stopped after 0.06 s");
        }

        [Test]
        public void StickInsideDeadZone_DoesNotMove()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            Run(world, 20, (t, id) => Move(0.15f, 0.1f));
            Assert.AreEqual(Vector3.zero, p.Position);
        }

        // ---- Dash (4 m in 0.16 s, FEEL §3; i-frames 0.12 s from the start) ----

        [Test]
        public void Dash_CoversItsDistanceInItsDuration()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            Run(world, 16, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 });
            Assert.AreEqual(PlayerAction.None, p.Action, "dash over after 0.16 s");
            Assert.AreEqual(4f, p.Position.x, 0.02f);
        }

        [Test]
        public void Dash_IsCutByAFreeze_ActionClearedAndIFramesEnded()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            Run(world, 3, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0 });
            Assert.AreEqual(PlayerAction.Dash, p.Action);
            Assert.IsTrue(p.IsInvulnerable);

            var freeze = new StatusRequest { SourceId = 99, TargetId = p.Id, StatusId = "TEST_FROST", Duration = 3f, SlowPerStack = 0.1f, MaxStacks = 2, LockDuration = 1f };
            world.ApplyStatus(in freeze);
            world.ApplyStatus(in freeze);
            Assert.IsTrue(p.Statuses.IsLocked);

            Run(world, 1, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f) });
            Assert.AreEqual(PlayerAction.None, p.Action, "the dash stops dead");
            Assert.IsFalse(p.IsInvulnerable, "its i-frames end with it");
            float x = p.Position.x;
            Run(world, 10, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = true });
            Assert.AreEqual(x, p.Position.x, 1e-4f, "frozen: no more displacement, no new dash");
            Assert.AreEqual(PlayerAction.None, p.Action);
        }

        [Test]
        public void Dash_IsInvulnerableDuringIFramesOnly()
        {
            var world = World();
            var attacker = world.AddPlayer(Tuning(), new Vector3(0f, 0f, -5f));
            var dasher = world.AddPlayer(Tuning(), Vector3.zero);

            Run(world, 10, (t, id) => id == dasher.Id && t == 0 ? new PlayerCommand { Move = new Vector2(1f, 0f), Dash = true } : default);
            Assert.IsTrue(dasher.IsInvulnerable, "0.10 s into the dash");
            Assert.IsFalse(world.ApplyHit(attacker, dasher, Hit(attacker.Id, 12f, 7f, Vector3.forward)));
            Assert.AreEqual(100f, dasher.Health);

            Run(world, 4);
            Assert.IsFalse(dasher.IsInvulnerable, "0.14 s into the dash");
            Assert.IsTrue(world.ApplyHit(attacker, dasher, Hit(attacker.Id, 12f, 7f, Vector3.forward)));
            Assert.AreEqual(88f, dasher.Health);
        }

        // ---- Input buffer 0.12 s, coyote time 0.1 s ----

        [Test]
        public void InputBuffer_PressDuringCooldownWithin012s_IsExecuted()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.AddPlayer(Tuning(), Vector3.zero);
            // Cast at t=0, press again at t=0.60 (0.10 s of cooldown left, inside the 0.12 s buffer).
            Run(world, 80, (t, id) => new PlayerCommand { Spell = t == 0 || t == 60 });
            Assert.AreEqual(2, sink.Count(GameplayEventKind.Cast));
        }

        [Test]
        public void InputBuffer_PressOlderThan012s_IsDropped()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.AddPlayer(Tuning(), Vector3.zero);
            // Press at t=0.50: 0.20 s of cooldown left, the buffer expires before.
            Run(world, 80, (t, id) => new PlayerCommand { Spell = t == 0 || t == 50 });
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Cast));
        }

        [Test]
        public void InputBuffer_StrikePressedDuringDash_StartsWhenDashEnds()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            // Dash at t=0 (0.15 s), strike pressed at t=0.05: 0.10 s before the dash ends.
            Run(world, 20, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = t == 0, Strike = t == 5 });
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Strike));
            Assert.IsTrue(p.IsStriking);
        }

        [Test]
        public void CoyoteTime_AllowsDashingBackOverTheEdge()
        {
            var ground = new RectGroundProbe(new Vector2(-10f, -10f), new Vector2(0.5f, 10f));
            var world = World(ground);
            var p = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f)); // over the void

            Run(world, 9);
            Assert.AreEqual(PlayerLifeState.Alive, p.State, "0.09 s over the void: still in coyote time");

            Run(world, 6, (t, id) => new PlayerCommand { Move = new Vector2(-1f, 0f), Dash = t == 0 });
            Assert.AreEqual(PlayerLifeState.Alive, p.State);
            Assert.Less(p.Position.x, 0.5f, "back on the ground");
            Assert.AreEqual(0f, p.TimeOffGround);
        }

        [Test]
        public void CoyoteTime_Expired_StartsFalling()
        {
            var ground = new RectGroundProbe(new Vector2(-10f, -10f), new Vector2(0.5f, 10f));
            var world = World(ground);
            var p = world.AddPlayer(Tuning(), new Vector3(1f, 0f, 0f));
            Run(world, 12);
            Assert.AreEqual(PlayerLifeState.Falling, p.State);
        }

        // ---- Death by falling ----

        [Test]
        public void Falling_KillsThePlayer_AndEmitsFallThenDeath()
        {
            var sink = new RecordingGameplaySink();
            var ground = new RectGroundProbe(new Vector2(-1f, -1f), new Vector2(1f, 1f));
            var world = World(ground, sink);
            var p = world.AddPlayer(Tuning(), Vector3.zero);

            Run(world, 200, (t, id) => Move(1f, 0f)); // walks off the edge
            Assert.AreEqual(PlayerLifeState.Dead, p.State);
            Assert.Less(p.Position.y, -4.9f);
            int fall = sink.Events.FindIndex(e => e.Kind == GameplayEventKind.Fall);
            int death = sink.Events.FindIndex(e => e.Kind == GameplayEventKind.Death);
            Assert.GreaterOrEqual(fall, 0);
            Assert.Greater(death, fall);
            Assert.AreEqual(DeathCause.Fall, sink.Events[death].Cause);
        }

        [Test]
        public void ZeroHealth_KillsThePlayer()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            world.ApplyHit(a, b, Hit(a.Id, 100f, 7f, Vector3.right));
            Assert.AreEqual(PlayerLifeState.Dead, b.State);
            Assert.AreEqual(DeathCause.Health, sink.Events.Find(e => e.Kind == GameplayEventKind.Death).Cause);
        }

        // ---- Growing knockback (GDD §2.3: x (1 + lost / 100 x 1.2)) ----

        [Test]
        public void Knockback_GrowsWithHealthLost()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);

            world.ApplyHit(a, b, Hit(a.Id, 0f, 7f, Vector3.right));
            Assert.AreEqual(7f, b.KnockbackVelocity.magnitude, 1e-4f, "full health: x1");

            world.ApplyHit(a, b, Hit(a.Id, 50f, 7f, Vector3.right));
            Assert.AreEqual(1.6f, b.KnockbackMultiplier, 1e-5f);
            Assert.AreEqual(7f * 1.6f, b.KnockbackVelocity.magnitude, 1e-4f, "50 lost: x1.6");

            world.ApplyHit(a, b, Hit(a.Id, 30f, 7f, Vector3.right));
            Assert.AreEqual(7f * 1.96f, b.KnockbackVelocity.magnitude, 1e-4f, "80 lost (20 HP): x1.96");
            Assert.Greater(b.KnockbackVelocity.x, 0f, "pushed along the hit direction");
        }

        [Test]
        public void Strike_HitsTargetInFront_WithBaseDamageAndKnockback()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);           // faces +Z by default
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 1.2f));

            Run(world, 1, (t, id) => id == a.Id ? new PlayerCommand { Strike = true } : default);
            Assert.AreEqual(100f, b.Health, "startup 0.06 s: no hit yet");

            Run(world, 10);
            Assert.AreEqual(88f, b.Health);
            Assert.Greater(b.Position.z, 1.2f, "knocked back away from the attacker");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit), "one hit per strike");
        }

        // ---- Determinism ----

        [Test]
        public void SameCommands_GiveTheSameState()
        {
            var w1 = World();
            var w2 = World();
            foreach (var w in new[] { w1, w2 })
            {
                w.AddPlayer(Tuning(), Vector3.zero);
                w.AddPlayer(Tuning(), new Vector3(3f, 0f, 2f));
            }

            PlayerCommand Script(int t, int id) => new PlayerCommand
            {
                Move = new Vector2(Mathf.Sin(t * 0.05f + id), Mathf.Cos(t * 0.031f * (id + 1))),
                Aim = id == 1 && t % 90 < 30 ? new Vector2(-1f, 0.3f) : Vector2.zero,
                Strike = (t + id * 7) % 37 == 0,
                Spell = (t + id * 3) % 23 == 0,
                Dash = (t + id * 11) % 61 == 0,
            };
            Run(w1, 400, Script);
            Run(w2, 400, Script);

            for (int i = 0; i < 2; i++)
            {
                var p1 = w1.Players[i];
                var p2 = w2.Players[i];
                Assert.AreEqual(p1.Position, p2.Position);
                Assert.AreEqual(p1.Position.x, p2.Position.x, 0f);
                Assert.AreEqual(p1.Position.z, p2.Position.z, 0f);
                Assert.AreEqual(p1.Health, p2.Health, 0f);
                Assert.AreEqual(p1.KnockbackVelocity.x, p2.KnockbackVelocity.x, 0f);
                Assert.AreEqual(p1.Action, p2.Action);
            }
            Assert.AreEqual(w1.Projectiles.Count, w2.Projectiles.Count);
        }

        // ---- Augmentation triggers ----

        [Test]
        public void CastingTheSpell_FiresOnCastEffectsOfTheLoadout()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            var effect = new GameplayRecordingTestEffect();
            var def = ScriptableObject.CreateInstance<AugmentationDefinition>();
            def.id = "AUG_TEST_ONCAST";
            def.effects.Add(new EffectBinding { trigger = TriggerKind.OnCast, subjectFilter = AugTag.PROJ, effect = effect });
            p.Loadout.Acquire(def);

            Run(world, 1, (t, id) => new PlayerCommand { Spell = true });

            Assert.AreEqual(1, effect.Calls.Count);
            var call = effect.Calls[0];
            Assert.AreEqual(p.Id, call.ownerId);
            Assert.AreEqual(TriggerKind.OnCast, call.trigger);
            Assert.IsTrue(call.args.SubjectTags.HasAll(AugTag.PROJ));
            Assert.AreEqual(0, call.args.Generation);
            Assert.AreEqual(1, world.Projectiles.Count);
            Assert.AreEqual(world.Projectiles[0].Id, call.args.SubjectId);
        }

        [Test]
        public void StatModifiers_FromAugmentations_ChangeTheSimulation()
        {
            // AUG_MELEE_BAT-like: Knockback x1.6 scoped MELEE, read by the strike, not by the spell.
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            a.Stats.AddModifier(StatIds.Knockback, new StatModifier(StatOp.Multiply, 1.6f, AugTag.MELEE));
            Assert.AreEqual(1.6f, a.Stats.Get(StatIds.Knockback, AugTag.MELEE), 1e-5f);
            Assert.AreEqual(1f, a.Stats.Get(StatIds.Knockback, AugTag.PROJ), 1e-5f);

            // ...and the simulation really uses it: same strike, knockback measured on the tick of the hit.
            float baseline = KnockbackOnStrikeHit(null);
            float boosted = KnockbackOnStrikeHit(new StatModifier(StatOp.Multiply, 1.6f, AugTag.MELEE));
            Assert.AreEqual(7f * 1.144f, baseline, 1e-3f, "base strike knockback x growth after 12 damage");
            Assert.AreEqual(baseline * 1.6f, boosted, 1e-3f);

            // A MELEE-scoped modifier must not touch the spell.
            Assert.AreEqual(3f * 1.18f, SpellKnockbackOnHit(new StatModifier(StatOp.Multiply, 1.6f, AugTag.MELEE)), 1e-3f);
        }

        static float KnockbackOnStrikeHit(StatModifier? modifier)
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 1.2f));
            if (modifier.HasValue) a.Stats.AddModifier(StatIds.Knockback, modifier.Value);
            for (int t = 0; t < 30 && sink.Count(GameplayEventKind.Hit) == 0; t++)
            {
                world.SetCommand(a.Id, new PlayerCommand { Strike = t == 0 });
                world.Step(Dt);
            }
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit), "the strike connected");
            return b.KnockbackVelocity.magnitude;
        }

        static float SpellKnockbackOnHit(StatModifier modifier)
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 3f));
            a.Stats.AddModifier(StatIds.Knockback, modifier);
            for (int t = 0; t < 60 && sink.Count(GameplayEventKind.Hit) == 0; t++)
            {
                world.SetCommand(a.Id, new PlayerCommand { Spell = t == 0 });
                world.Step(Dt);
            }
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit), "the spell connected");
            return b.KnockbackVelocity.magnitude;
        }
    }
}
