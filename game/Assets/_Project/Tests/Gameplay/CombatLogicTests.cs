using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Combat logic: triggers, strike geometry, projectiles, aim assist, respawn, removal (REVIEWS.md n°6, 7, 12, 13).</summary>
    public sealed class CombatLogicTests
    {
        static Vector3 Dir(float degrees) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));

        // ---- Triggers ----

        [Test]
        public void OnHit_IsDispatchedToTheAttacker()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            var onHit = Listen(a, TriggerKind.OnHit);
            var victimOnHit = Listen(b, TriggerKind.OnHit);

            Assert.IsTrue(world.ApplyHit(a, b, Hit(a.Id, 10f, 7f, Vector3.right)));

            Assert.AreEqual(1, onHit.Calls.Count);
            Assert.AreEqual(a.Id, onHit.Calls[0].ownerId);
            Assert.AreEqual(TriggerKind.OnHit, onHit.Calls[0].trigger);
            Assert.AreEqual(b.Id, onHit.Calls[0].args.TargetId);
            Assert.AreEqual(0, victimOnHit.Calls.Count, "the victim does not fire OnHit");
        }

        [Test]
        public void OnHit_IsNotDispatchedWhenTheHitIsIgnored()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            var onHit = Listen(a, TriggerKind.OnHit);
            world.ApplyHit(a, b, Hit(a.Id, 100f, 7f, Vector3.right)); // b dies
            onHit.Calls.Clear();

            Assert.IsFalse(world.ApplyHit(a, b, Hit(a.Id, 10f, 7f, Vector3.right)), "a dead player cannot be hit");
            Assert.AreEqual(0, onHit.Calls.Count);
        }

        [Test]
        public void OnKill_GoesToTheKiller_OnDeath_ToTheVictim()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            var onKill = Listen(a, TriggerKind.OnKill);
            var onDeath = Listen(b, TriggerKind.OnDeath);
            var killerOnDeath = Listen(a, TriggerKind.OnDeath);

            world.ApplyHit(a, b, Hit(a.Id, 100f, 7f, Vector3.right));

            Assert.AreEqual(1, onKill.Calls.Count);
            Assert.AreEqual(a.Id, onKill.Calls[0].ownerId);
            Assert.AreEqual(b.Id, onKill.Calls[0].args.SubjectId, "the subject of OnKill is the dead player");
            Assert.AreEqual(1, onDeath.Calls.Count);
            Assert.AreEqual(b.Id, onDeath.Calls[0].ownerId);
            Assert.AreEqual(0, killerOnDeath.Calls.Count, "the killer does not die");
        }

        [Test]
        public void OnDeath_FiresOnceWhenFallingIntoTheVoid_AndCreditsTheLastAttacker()
        {
            var sink = new RecordingGameplaySink();
            var ground = new RectGroundProbe(new Vector2(-1f, -1f), new Vector2(1f, 1f));
            var world = World(ground, sink);
            var a = world.AddPlayer(Tuning(), new Vector3(0f, 0f, -0.5f));
            var b = world.AddPlayer(Tuning(), Vector3.zero);
            var onKill = Listen(a, TriggerKind.OnKill);
            var onDeath = Listen(b, TriggerKind.OnDeath);
            world.ApplyHit(a, b, Hit(a.Id, 5f, 0f, Vector3.right)); // a is now the last attacker

            Run(world, 200, (t, id) => id == b.Id ? Move(1f, 0f) : default);

            Assert.AreEqual(PlayerLifeState.Dead, b.State);
            Assert.AreEqual(1, onDeath.Calls.Count);
            Assert.AreEqual(1, onKill.Calls.Count);
            Assert.AreEqual(DeathCause.Fall, sink.Events.Find(e => e.Kind == GameplayEventKind.Death).Cause);
        }

        [Test]
        public void OnDash_IsDispatchedWithTheDashTag()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);
            var onDash = Listen(p, TriggerKind.OnDash);

            Run(world, 1, (t, id) => new PlayerCommand { Move = new Vector2(1f, 0f), Dash = true });

            Assert.AreEqual(1, onDash.Calls.Count);
            Assert.AreEqual(TriggerKind.OnDash, onDash.Calls[0].trigger);
            Assert.IsTrue(onDash.Calls[0].args.SubjectTags.HasAll(AugTag.DASH));
            Assert.AreEqual(1f, onDash.Calls[0].args.Direction.x, 1e-4f, "dash direction = the stick");
        }

        // ---- Strike geometry (arc 120 deg, range 1.6 m + body radius 0.4 m) ----

        [Test]
        public void Strike_OutsideTheArc_DoesNotHit()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);                       // faces +Z
            var behind = world.AddPlayer(Tuning(), new Vector3(0f, 0f, -1.2f));    // 180 deg
            var side = world.AddPlayer(Tuning(), new Vector3(1.2f, 0f, 0f));       // 90 deg > half arc (60)

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);

            Assert.AreEqual(100f, behind.Health);
            Assert.AreEqual(100f, side.Health);
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Hit));
        }

        [Test]
        public void Strike_InsideTheArcEdge_Hits()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var edge = world.AddPlayer(Tuning(), Dir(50f) * 1.2f);                 // 50 deg < 60

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);

            Assert.AreEqual(88f, edge.Health);
        }

        [Test]
        public void Strike_OutOfRange_DoesNotHit()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var far = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 2.3f));        // > 1.6 + 0.4

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);

            Assert.AreEqual(100f, far.Health);
        }

        // ---- Projectiles ----

        [Test]
        public void Projectile_HitsTheTarget_AndDisappears()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 5f));

            Run(world, 60, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0 } : default);

            Assert.AreEqual(85f, b.Health, "spell damage 15");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit));
            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Projectile_PassesThroughADasherInItsIFrames()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 3f));

            // b dashes toward a while the projectile flies toward b: they cross at about t = 0.05 s (i-frames until 0.12 s).
            Run(world, 12, (t, id) => id == a.Id
                ? new PlayerCommand { Spell = t == 0 }
                : new PlayerCommand { Move = new Vector2(0f, -1f), Dash = t == 0 });

            Assert.AreEqual(100f, b.Health, "no damage during the i-frames");
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Hit));
            Assert.AreEqual(1, world.Projectiles.Count, "the projectile flew on");
        }

        [Test]
        public void Projectile_HitsTheSameTargetWhenItDoesNotDash()
        {
            // Witness of the test above (REVIEWS.md revue 2 n°2): same layout, b stands still. It is hit for 15, so the
            // i-frames are what saved the dasher and the projectile does cross b's path.
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 3f));

            Run(world, 25, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0 } : default);   // contact at ~17 steps

            Assert.AreEqual(85f, b.Health, "spell damage 15");
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit));
        }

        [Test]
        public void Projectile_FastEnoughToSkipAStep_StillHitsTheNearestTargetOnItsPath()
        {
            var tuning = Tuning();
            tuning.spellSpeed = 200f;     // 2 m per step: a point test at the end of the step would miss both targets
            tuning.spellRange = 20f;
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(tuning, Vector3.zero);
            var far = world.AddPlayer(tuning, new Vector3(0f, 0f, 2.3f));   // listed first (lowest id) but further along the path
            var near = world.AddPlayer(tuning, new Vector3(0f, 0f, 1f));

            Run(world, 1, (t, id) => id == a.Id ? new PlayerCommand { Spell = true } : default);

            Assert.AreEqual(85f, near.Health, "hit on the path, nearest first");
            Assert.AreEqual(100f, far.Health);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Hit));
        }

        // ---- Aim assist (GDD §2.1: 12 deg cone, nearest enemy, tie to the lowest id) ----

        [Test]
        public void AimAssist_BendsTowardAnEnemyInsideTheCone()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);                  // faces +Z
            world.AddPlayer(Tuning(), Dir(10f) * 5f);

            Run(world, 1);

            Assert.AreEqual(0f, Vector3.Angle(a.Aim, Dir(10f)), 0.01f);
        }

        [Test]
        public void AimAssist_IgnoresAnEnemyOutsideTheConeOrTheRange()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), Dir(15f) * 5f);                         // 15 deg > 12
            world.AddPlayer(Tuning(), Dir(5f) * 12f);                         // inside the cone but beyond the 10 m range

            Run(world, 1);

            Assert.AreEqual(0f, Vector3.Angle(a.Aim, Vector3.forward), 0.01f);
        }

        [Test]
        public void AimAssist_PicksTheNearestEnemy()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), Dir(5f) * 8f);
            world.AddPlayer(Tuning(), Dir(-8f) * 4f);

            Run(world, 1);

            Assert.AreEqual(0f, Vector3.Angle(a.Aim, Dir(-8f)), 0.01f);
        }

        [Test]
        public void AimAssist_EqualDistance_PicksTheLowestId()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), Dir(5f) * 6f);    // id 1
            world.AddPlayer(Tuning(), Dir(-5f) * 6f);   // id 2, same distance

            Run(world, 1);

            Assert.AreEqual(0f, Vector3.Angle(a.Aim, Dir(5f)), 0.01f);
        }

        [Test]
        public void ManualAim_WinsOverTheAssist_AndDrivesTheLookDirection()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            world.AddPlayer(Tuning(), Dir(5f) * 5f);

            Run(world, 1, (t, id) => id == a.Id ? new PlayerCommand { Move = new Vector2(0f, 1f), Aim = new Vector2(-1f, 0f) } : default);

            Assert.IsTrue(a.AimActive);
            Assert.AreEqual(-1f, a.Aim.x, 1e-4f, "free aim, no assist");
            Assert.AreEqual(-1f, a.LookDirection.x, 1e-4f, "the model looks where it aims");
            Assert.AreEqual(1f, a.Facing.z, 1e-4f, "the movement facing is separate");

            Run(world, 1, (t, id) => id == a.Id ? Move(0f, 1f) : default);
            Assert.IsFalse(a.AimActive);
            Assert.AreEqual(1f, a.LookDirection.z, 1e-4f, "no aim: the model looks where it walks");
        }

        [Test]
        public void Strike_LooksInTheStrikeDirection_EvenIfTheAimIsReleased()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);

            Run(world, 1, (t, id) => new PlayerCommand { Strike = true, Aim = new Vector2(1f, 0f) });
            Assert.IsTrue(a.IsStriking);
            Run(world, 2, (t, id) => Move(0f, 1f));                          // aim released, walking +Z

            Assert.IsTrue(a.IsStriking);
            Assert.AreEqual(1f, a.LookDirection.x, 1e-4f, "locked on the strike direction");
        }

        // ---- Interpolation data ----

        [Test]
        public void PreviousPosition_IsTheStateBeforeTheLastStep_AndFollowsTeleportAndRespawn()
        {
            var world = World();
            var p = world.AddPlayer(Tuning(), Vector3.zero);

            Run(world, 10, (t, id) => Move(1f, 0f));
            Vector3 before = p.Position;
            Run(world, 1, (t, id) => Move(1f, 0f));
            Assert.AreEqual(before, p.PreviousPosition, "previous = position before this step");
            Assert.Greater(p.Position.x, p.PreviousPosition.x);

            p.Teleport(new Vector3(9f, 0f, 9f));
            Assert.AreEqual(p.Position, p.PreviousPosition, "no interpolated slide after a Teleport");

            Run(world, 3, (t, id) => Move(1f, 0f));
            p.Respawn(new Vector3(-4f, 0f, 2f));
            Assert.AreEqual(new Vector3(-4f, 0f, 2f), p.Position);
            Assert.AreEqual(p.Position, p.PreviousPosition, "no interpolated slide after a Respawn");
        }

        // ---- Respawn ----

        [Test]
        public void Respawn_AfterDamageAndActions_ResetsTheWholeState()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 8f));

            // b walks, casts, dashes and is then hit by a.
            Run(world, 20, (t, id) => id == b.Id ? new PlayerCommand { Move = new Vector2(1f, 0f), Spell = t == 0, Dash = t == 1 } : default);
            Assert.Greater(b.DashCooldownRemaining, 0f);
            Assert.Greater(b.SpellCooldownRemaining, 0f);
            world.ApplyHit(a, b, Hit(a.Id, 30f, 7f, Vector3.right));
            Assert.AreEqual(70f, b.Health);
            Assert.AreEqual(a.Id, b.LastAttackerId);

            Assert.IsTrue(b.Respawn(new Vector3(3f, 0f, 3f)));

            AssertPristine(b, new Vector3(3f, 0f, 3f));
        }

        [Test]
        public void Respawn_ABrokenPlayerComesBackToLife()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Vector3.right);
            world.ApplyHit(a, b, Hit(a.Id, 100f, 7f, Vector3.right));
            Assert.AreEqual(PlayerLifeState.Dead, b.State);

            b.Respawn(new Vector3(0f, 0f, 4f));

            AssertPristine(b, new Vector3(0f, 0f, 4f));
            // Hittable again, and its death is a new death.
            Assert.IsTrue(world.ApplyHit(a, b, Hit(a.Id, 10f, 7f, Vector3.right)));
            Assert.AreEqual(90f, b.Health);
            world.ApplyHit(a, b, Hit(a.Id, 100f, 7f, Vector3.right));
            Assert.AreEqual(2, sink.Count(GameplayEventKind.Death));
        }

        [Test]
        public void Respawn_AFallingPlayerStopsFalling()
        {
            var ground = new RectGroundProbe(new Vector2(-1f, -1f), new Vector2(1f, 1f));
            var world = World(ground);
            var p = world.AddPlayer(Tuning(), new Vector3(3f, 0f, 0f));  // over the void
            Run(world, 30);
            Assert.AreEqual(PlayerLifeState.Falling, p.State);

            p.ResetForRound(Vector3.zero);
            Run(world, 100);

            Assert.AreEqual(PlayerLifeState.Alive, p.State);
            Assert.AreEqual(0f, p.Position.y, 1e-4f);
        }

        static void AssertPristine(PlayerSimulation p, Vector3 position)
        {
            Assert.AreEqual(PlayerLifeState.Alive, p.State);
            Assert.AreEqual(p.MaxHealth, p.Health);
            Assert.AreEqual(position, p.Position);
            Assert.AreEqual(PlayerAction.None, p.Action);
            Assert.AreEqual(0f, p.SpellCooldownRemaining);
            Assert.AreEqual(0f, p.DashCooldownRemaining);
            Assert.IsFalse(p.IsInvulnerable);
            Assert.AreEqual(Vector3.zero, p.MoveVelocity);
            Assert.AreEqual(Vector3.zero, p.KnockbackVelocity);
            Assert.AreEqual(-1, p.LastAttackerId);
            Assert.AreEqual(0f, p.TimeOffGround);
            Assert.AreEqual(position, p.PreviousPosition);
        }

        // ---- RemovePlayer ----

        [Test]
        public void RemovePlayer_IsIgnoredByStrikesAndNeverReusesItsId()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 1.2f));

            Assert.IsTrue(world.RemovePlayer(b.Id));
            Assert.IsFalse(world.RemovePlayer(b.Id), "already removed");
            Assert.IsTrue(b.IsRemoved);
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Death), "removal is not a death");

            Run(world, 40, (t, id) => id == a.Id ? new PlayerCommand { Strike = t == 0 } : default);
            Assert.AreEqual(100f, b.Health);
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Hit));

            var c = world.AddPlayer(Tuning(), Vector3.zero);
            Assert.AreEqual(2, c.Id, "the removed id 1 is not reused");
            Assert.AreSame(b, world.GetPlayer(1), "ids held elsewhere (LastAttackerId, events) stay valid");
        }

        [Test]
        public void RemovePlayer_IsIgnoredByProjectilesAndAimAssist_AndCannotRespawnOrBeHit()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), Dir(5f) * 4f);
            world.RemovePlayer(b.Id);

            Run(world, 60, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0 } : default);

            Assert.AreEqual(0f, Vector3.Angle(a.Aim, Vector3.forward), 0.01f, "no aim assist on a removed player");
            Assert.AreEqual(100f, b.Health);
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Hit));
            Assert.IsFalse(b.Respawn(Vector3.zero));
            Assert.AreEqual(PlayerLifeState.Dead, b.State);
            Assert.IsFalse(world.ApplyHit(a, b, Hit(a.Id, 10f, 7f, Vector3.right)));
        }

        [Test]
        public void ClearProjectiles_RemovesFlyingAndPendingProjectiles()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 9f));
            Run(world, 5, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0 } : default);
            Assert.AreEqual(1, world.Projectiles.Count);

            world.ClearProjectiles();
            Assert.AreEqual(0, world.Projectiles.Count);
            Run(world, 100);

            Assert.AreEqual(100f, b.Health, "the cleared projectile never lands");
        }

        [Test]
        public void RemovePlayer_TakesItsProjectilesWithIt()
        {
            var world = World();
            var a = world.AddPlayer(Tuning(), Vector3.zero);
            var b = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 9f));
            Run(world, 5, (t, id) => id == a.Id ? new PlayerCommand { Spell = t == 0 } : default);
            Assert.AreEqual(1, world.Projectiles.Count);

            world.RemovePlayer(a.Id);
            Run(world, 1);

            Assert.AreEqual(0, world.Projectiles.Count);
            Assert.AreEqual(100f, b.Health);
        }
    }
}
