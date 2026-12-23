using System.Collections.Generic;
using System.Text;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// Passe 5, elemental reactions in the simulation: a table of data lines (tags, not ids), credit to the player who
    /// applies the second status, the "frozen" status entry, the seeded Roll. Real GameplayWorld, table built in code.
    /// </summary>
    public sealed class Passe5ReactionTests
    {
        const AugTag Fire = AugTag.FIRE;
        const AugTag Frost = AugTag.FROST;
        const AugTag Shock = AugTag.SHOCK;

        // ---- fixtures ----

        /// <summary>The three lines of the GDD (§4.3 rule 4), same values as Resources/ReactionTable.asset.</summary>
        static ReactionTable Table()
        {
            var t = ScriptableObject.CreateInstance<ReactionTable>();
            t.reactions.Add(new ReactionDefinition
            {
                id = "TEST_THERMAL", tagA = Fire, tagB = Frost, consumeA = true, consumeB = true,
                directDamage = 10f, outputTags = Fire | Frost,
            });
            t.reactions.Add(new ReactionDefinition
            {
                id = "TEST_SHATTER", tagA = Frost, tagB = Shock, requireLock = true, consumeA = true, consumeB = true,
                projectileCount = 3, projectileDamage = 5f, projectileRange = 6f, outputTags = Frost | Shock,
            });
            t.reactions.Add(new ReactionDefinition
            {
                id = "TEST_OVERLOAD", tagA = Fire, tagB = Shock, consumeA = true, consumeB = true,
                explosionDamage = 10f, explosionRadius = 1.5f, outputTags = Fire | Shock | AugTag.EXPLO,
            });
            return t;
        }

        static StatusRequest Burn(int source, int target) => new StatusRequest { SourceId = source, TargetId = target, StatusId = "burn", Tags = Fire, Duration = 5f, MaxStacks = 1 };
        static StatusRequest Chill(int source, int target) => new StatusRequest { SourceId = source, TargetId = target, StatusId = "frost", Tags = Frost, Duration = 5f, SlowPerStack = 0.1f, MaxStacks = 3, LockDuration = 0.8f };
        static StatusRequest Zap(int source, int target) => new StatusRequest { SourceId = source, TargetId = target, StatusId = "shock", Tags = Shock, Duration = 3f, MaxStacks = 1 };

        static void Apply(GameplayWorld world, StatusRequest r) => world.ApplyStatus(in r);

        static void Freeze(GameplayWorld world, int source, int target)
        {
            for (int i = 0; i < 3; i++) Apply(world, Chill(source, target));
        }

        sealed class Duel
        {
            public GameplayWorld World;
            public RecordingGameplaySink Sink;
            public PlayerSimulation A, B, Victim;
        }

        /// <summary>A and B far on each side of the victim, so nothing but the reaction touches anybody.</summary>
        static Duel MakeDuel(ReactionTable table = null, PlayerTuning victimTuning = null)
        {
            var d = new Duel { Sink = new RecordingGameplaySink() };
            d.World = World(null, d.Sink);
            d.World.Reactions = table ?? Table();
            d.A = d.World.AddPlayer(Tuning(), new Vector3(-8f, 0f, 0f));
            d.B = d.World.AddPlayer(Tuning(), new Vector3(8f, 0f, 0f));
            d.Victim = d.World.AddPlayer(victimTuning ?? Tuning(), Vector3.zero);
            return d;
        }

        static GameplayEvent? Last(RecordingGameplaySink sink, GameplayEventKind kind)
        {
            for (int i = sink.Events.Count - 1; i >= 0; i--) if (sink.Events[i].Kind == kind) return sink.Events[i];
            return null;
        }

        // ---- the three reactions ----

        [Test]
        public void ThermalShock_FireThenFrost_HitsForTenAndConsumesBoth()
        {
            var d = MakeDuel();
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.B.Id, d.Victim.Id));

            Assert.AreEqual(90f, d.Victim.Health, 1e-3f);
            Assert.AreEqual(0, d.Victim.Statuses.All.Count, "both statuses consumed");
            var e = Last(d.Sink, GameplayEventKind.ElementalReaction);
            Assert.IsTrue(e.HasValue);
            Assert.AreEqual(d.B.Id, e.Value.PlayerId, "credited to the player who applied the second status");
            Assert.AreEqual(d.Victim.Id, e.Value.SubjectId);
            Assert.AreEqual(0f, e.Value.Amount, "index of the line");
            Assert.AreEqual(Fire | Frost, e.Value.Tags);
            Assert.AreEqual(d.Victim.Position, e.Value.Position);
        }

        [Test]
        public void ThermalShock_FrostThenFire_SameReaction()
        {
            var d = MakeDuel();
            Apply(d.World, Chill(d.A.Id, d.Victim.Id));
            Apply(d.World, Burn(d.B.Id, d.Victim.Id));
            Assert.AreEqual(90f, d.Victim.Health, 1e-3f);
            Assert.AreEqual(1, d.Sink.Count(GameplayEventKind.ElementalReaction));
        }

        [Test]
        public void ThermalShock_AlsoOnAFrozenTarget_AndThawsIt()
        {
            var d = MakeDuel();
            Freeze(d.World, d.A.Id, d.Victim.Id);
            Assert.IsTrue(d.Victim.Statuses.IsLocked);
            Apply(d.World, Burn(d.B.Id, d.Victim.Id));

            Assert.AreEqual(90f, d.Victim.Health, 1e-3f, "frozen carries the FROST tag");
            Assert.IsFalse(d.Victim.Statuses.IsLocked, "consuming the frozen entry releases the lock");
            Assert.AreEqual(0, d.Victim.Statuses.All.Count);
        }

        [Test]
        public void Shatter_RefusedWithoutFreeze_AcceptedOnAFrozenTarget()
        {
            var d = MakeDuel();
            Apply(d.World, Chill(d.A.Id, d.Victim.Id)); // chilled, not frozen
            Apply(d.World, Zap(d.B.Id, d.Victim.Id));
            d.World.Step(Dt);
            Assert.AreEqual(0, d.Sink.Count(GameplayEventKind.ElementalReaction), "frost + shock without a lock does nothing");
            Assert.AreEqual(0, d.World.Projectiles.Count);
            Assert.AreEqual(2, d.Victim.Statuses.All.Count);

            var f = MakeDuel();
            Freeze(f.World, f.A.Id, f.Victim.Id);
            Apply(f.World, Zap(f.B.Id, f.Victim.Id));
            f.World.Step(Dt);
            Assert.AreEqual(1, f.Sink.Count(GameplayEventKind.ElementalReaction));
            Assert.AreEqual(3, f.World.Projectiles.Count);
            Assert.IsFalse(f.Victim.Statuses.IsLocked, "the freeze is consumed");
            Assert.AreEqual(0, f.Victim.Statuses.All.Count);
        }

        [Test]
        public void Shatter_ThreeShardsOneGenerationDeeper_SpreadEvery120Degrees()
        {
            var d = MakeDuel();
            Freeze(d.World, d.A.Id, d.Victim.Id);
            Apply(d.World, Zap(d.B.Id, d.Victim.Id));
            d.World.Step(Dt);

            Assert.AreEqual(3, d.World.Projectiles.Count);
            foreach (var p in d.World.Projectiles)
            {
                Assert.AreEqual(d.B.Id, p.OwnerId, "credited player owns the shards");
                Assert.AreEqual(1, p.Generation);
                Assert.AreEqual(5f, p.Damage, 1e-3f);
                Assert.IsTrue(p.Tags.HasAll(AugTag.PROJ | Frost));
            }
            var ps = d.World.Projectiles;
            Assert.AreEqual(-0.5f, Vector3.Dot(ps[0].Direction, ps[1].Direction), 1e-3f);
            Assert.AreEqual(-0.5f, Vector3.Dot(ps[1].Direction, ps[2].Direction), 1e-3f);
            Assert.AreEqual(-0.5f, Vector3.Dot(ps[0].Direction, ps[2].Direction), 1e-3f);
        }

        [Test]
        public void Overload_HurtsInsideTheRadius_NotOutside_NeverTheCredited()
        {
            var world = World();
            world.Reactions = Table();
            var credited = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 1f));
            var victim = world.AddPlayer(Tuning(), Vector3.zero);
            float hitRadius = victim.HitRadius;
            var near = world.AddPlayer(Tuning(), new Vector3(1.5f + hitRadius - 0.1f, 0f, 0f));
            var far = world.AddPlayer(Tuning(), new Vector3(0f, 0f, -(1.5f + hitRadius + 0.1f)));
            var other = world.AddPlayer(Tuning(), new Vector3(-30f, 0f, 0f));

            Apply(world, Burn(other.Id, victim.Id));
            Apply(world, Zap(credited.Id, victim.Id));
            world.Step(Dt);

            Assert.AreEqual(90f, victim.Health, 1e-3f, "at the centre");
            Assert.AreEqual(90f, near.Health, 1e-3f, "just inside the 1.5 m radius (plus body)");
            Assert.AreEqual(100f, far.Health, 1e-3f, "just outside");
            Assert.AreEqual(100f, credited.Health, 1e-3f, "no self damage, even inside the radius");
            Assert.AreEqual(0, victim.Statuses.All.Count);
        }

        // ---- credit, consumption, selection ----

        [Test]
        public void Credit_GoesToTheSecondStatusOwner_WhoeverOwnedTheFirst()
        {
            var d = MakeDuel();
            var recA = Listen(d.A, TriggerKind.OnKill);
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.B.Id, d.Victim.Id));
            var hit = Last(d.Sink, GameplayEventKind.Hit);
            Assert.IsTrue(hit.HasValue);
            Assert.AreEqual(d.B.Id, hit.Value.PlayerId);
            Assert.AreEqual(d.Victim.Id, hit.Value.OtherId);
            Assert.AreEqual(10f, hit.Value.Amount, 1e-3f);
            Assert.AreEqual(d.B.Id, d.Victim.LastAttackerId);
            Assert.AreEqual(0, recA.Calls.Count);
        }

        [Test]
        public void ReactionDamage_DispatchesNeitherOnHitNorOnHurt_AndCanKill()
        {
            var weak = Tuning();
            weak.maxHealth = 8f;
            var d = MakeDuel(null, weak);
            var onHit = Listen(d.B, TriggerKind.OnHit);
            var onHurt = Listen(d.Victim, TriggerKind.OnHurt);
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.B.Id, d.Victim.Id));

            Assert.AreEqual(0, onHit.Calls.Count);
            Assert.AreEqual(0, onHurt.Calls.Count);
            Assert.AreEqual(PlayerLifeState.Dead, d.Victim.State);
            var death = Last(d.Sink, GameplayEventKind.Death);
            Assert.IsTrue(death.HasValue);
            Assert.AreEqual(d.B.Id, death.Value.OtherId, "the credited player gets the kill");
        }

        [Test]
        public void NoReaction_ForOtherTagsSameTagOrASingleStatus()
        {
            var d = MakeDuel();
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, new StatusRequest { SourceId = d.B.Id, TargetId = d.Victim.Id, StatusId = "other", Tags = AugTag.TRAIL, Duration = 3f, MaxStacks = 1 });
            Apply(d.World, Burn(d.B.Id, d.Victim.Id)); // refresh, same status
            Assert.AreEqual(0, d.Sink.Count(GameplayEventKind.ElementalReaction));
            Assert.AreEqual(2, d.Victim.Statuses.All.Count);

            var s = MakeDuel();
            Apply(s.World, new StatusRequest { SourceId = s.A.Id, TargetId = s.Victim.Id, StatusId = "both", Tags = Fire | Frost, Duration = 3f, MaxStacks = 1 });
            Assert.AreEqual(0, s.Sink.Count(GameplayEventKind.ElementalReaction), "one status with both tags is not two statuses");
            Assert.AreEqual(100f, s.Victim.Health, 1e-3f);
        }

        [Test]
        public void NullOrEmptyTable_NoEffect()
        {
            var d = MakeDuel();
            d.World.Reactions = null;
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.B.Id, d.Victim.Id));
            Assert.AreEqual(100f, d.Victim.Health, 1e-3f);
            Assert.AreEqual(2, d.Victim.Statuses.All.Count);

            d.World.Reactions = ScriptableObject.CreateInstance<ReactionTable>();
            Apply(d.World, Burn(d.B.Id, d.Victim.Id));
            Assert.AreEqual(100f, d.Victim.Health, 1e-3f);
            Assert.AreEqual(0, d.Sink.Count(GameplayEventKind.ElementalReaction));
        }

        [Test]
        public void OneApplication_FiresOneReaction_TheRestWaits()
        {
            var d = MakeDuel();
            d.World.Reactions = null; // pile the three statuses up without reacting
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.A.Id, d.Victim.Id));
            Apply(d.World, Zap(d.A.Id, d.Victim.Id));
            d.World.Reactions = Table();

            Apply(d.World, Burn(d.B.Id, d.Victim.Id));

            Assert.AreEqual(1, d.Sink.Count(GameplayEventKind.ElementalReaction));
            Assert.AreEqual(1, d.Victim.Statuses.All.Count, "thermal shock took burn and frost, shock stays");
            Assert.AreEqual("shock", d.Victim.Statuses.All[0].Id);
        }

        [Test]
        public void Catalyst_PowerAndRadiusStats_ScaleTheReactions()
        {
            var d = MakeDuel();
            d.B.Stats.SetBase(StatIds.ReactionPower, 1.5f);
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Chill(d.B.Id, d.Victim.Id));
            Assert.AreEqual(85f, d.Victim.Health, 1e-3f, "10 x 1.5");

            // Overload: the far player is out of 1.5 m but inside 1.5 x 1.3
            for (int pass = 0; pass < 2; pass++)
            {
                var world = World();
                world.Reactions = Table();
                var credited = world.AddPlayer(Tuning(), new Vector3(0f, 0f, 1f));
                var victim = world.AddPlayer(Tuning(), Vector3.zero);
                var far = world.AddPlayer(Tuning(), new Vector3(0f, 0f, -(1.5f + victim.HitRadius + 0.2f)));
                var other = world.AddPlayer(Tuning(), new Vector3(-30f, 0f, 0f));
                if (pass == 1)
                {
                    credited.Stats.SetBase(StatIds.ReactionRadius, 1.3f);
                    credited.Stats.SetBase(StatIds.ReactionPower, 1.5f);
                }
                Apply(world, Burn(other.Id, victim.Id));
                Apply(world, Zap(credited.Id, victim.Id));
                world.Step(Dt);
                if (pass == 0) Assert.AreEqual(100f, far.Health, 1e-3f, "base radius: out");
                else Assert.AreEqual(85f, far.Health, 1e-3f, "radius x 1.3 reaches it, damage x 1.5");
            }
        }

        // ---- the frozen status entry ----

        [Test]
        public void Frozen_AppearsWithTheFreeze_AndExpiresWithIt()
        {
            var d = MakeDuel(ScriptableObject.CreateInstance<ReactionTable>());
            Freeze(d.World, d.A.Id, d.Victim.Id);

            var s = d.Victim.Statuses;
            Assert.IsTrue(s.IsLocked);
            Assert.AreEqual(0.8f, s.LockRemaining, 1e-4f, "lock duration unchanged");
            Assert.AreEqual(1, s.All.Count, "the stacks reset, the frozen entry takes their place");
            Assert.AreEqual(StatusSet.FrozenId, s.All[0].Id);
            Assert.IsTrue(s.All[0].Tags.HasAll(Frost));
            Assert.AreEqual(0f, s.All[0].DamagePerSecond);
            Assert.AreEqual(0f, s.All[0].SlowPerStack);
            Assert.AreEqual(0.8f, s.All[0].Remaining, 1e-4f);
            Assert.IsTrue(s.HasTag(Frost));

            Run(d.World, 70);
            Assert.IsTrue(s.IsLocked);
            Assert.AreEqual(1, s.All.Count);
            Run(d.World, 20);
            Assert.IsFalse(s.IsLocked);
            Assert.AreEqual(0, s.All.Count, "the entry expires with the lock");
        }

        [Test]
        public void StatusSet_TagReads_AndRemovingFrozenReleasesTheLock()
        {
            var set = new StatusSet();
            var burn = Burn(0, 1);
            set.Apply(in burn, out _);
            var chill = Chill(0, 1);
            for (int i = 0; i < 3; i++) set.Apply(in chill, out _);

            Assert.IsTrue(set.HasTag(Fire));
            Assert.IsTrue(set.HasTag(Frost));
            Assert.IsFalse(set.HasTag(Shock));
            Assert.IsFalse(set.HasTag(AugTag.None));
            Assert.IsTrue(set.RemoveByTag(Frost));
            Assert.IsFalse(set.IsLocked);
            Assert.IsFalse(set.HasTag(Frost));
            Assert.IsTrue(set.HasTag(Fire));
            Assert.IsFalse(set.RemoveByTag(Shock));
        }

        // ---- loop and determinism ----

        static string Scenario(out int reactions)
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Reactions = Table();
            var tough = Tuning();
            tough.maxHealth = 1000000f;
            var a = world.AddPlayer(tough, new Vector3(-2f, 0f, 0f));
            var b = world.AddPlayer(tough, new Vector3(2f, 0f, 0f));
            for (int t = 0; t < 200; t++)
            {
                int ka = t % 3, kb = (t + 1) % 3;
                Apply(world, ka == 0 ? Burn(a.Id, b.Id) : ka == 1 ? Chill(a.Id, b.Id) : Zap(a.Id, b.Id));
                Apply(world, kb == 0 ? Burn(b.Id, a.Id) : kb == 1 ? Chill(b.Id, a.Id) : Zap(b.Id, a.Id));
                world.Step(Dt);
            }
            reactions = sink.Count(GameplayEventKind.ElementalReaction);
            var sb = new StringBuilder();
            foreach (var e in sink.Events) sb.Append((int)e.Kind).Append(':').Append(e.PlayerId).Append(':').Append(e.OtherId).Append(':').Append(e.Amount).Append(';');
            sb.Append(a.Health).Append('/').Append(b.Health);
            return sb.ToString();
        }

        [Test]
        public void TwoPlayersTradingStatuses_200Steps_ReactionsStayBounded_AndAreDeterministic()
        {
            string first = Scenario(out int reactions);
            string second = Scenario(out int again);

            Assert.AreEqual(first, second, "same inputs, same events");
            Assert.AreEqual(reactions, again);
            Assert.Greater(reactions, 0);
            Assert.LessOrEqual(reactions, 200, "each reaction eats two statuses and each application adds at most one: no loop");
        }

        [Test]
        public void Roll_SameSeedSameSequence_ZeroAndOneDrawNothing_ClearProjectilesKeepsTheSequence()
        {
            GameplayWorld Make() => new GameplayWorld(null, null, null, ResolutionOrder.CreateFallback(), 42u);
            var w1 = Make();
            var w2 = Make();
            var seq1 = new List<bool>();
            var trues = 0;
            for (int i = 0; i < 40; i++) { bool r = w1.Roll(0.5f); seq1.Add(r); if (r) trues++; }
            for (int i = 0; i < 40; i++) Assert.AreEqual(seq1[i], w2.Roll(0.5f), "roll " + i);
            Assert.Greater(trues, 0);
            Assert.Less(trues, 40);

            var w3 = Make();
            Assert.IsFalse(w3.Roll(0f));
            Assert.IsTrue(w3.Roll(1f));
            Assert.IsFalse(w3.Roll(-1f));
            for (int i = 0; i < 40; i++) Assert.AreEqual(seq1[i], w3.Roll(0.5f), "p 0 and 1 consumed nothing, roll " + i);

            var w4 = Make();
            for (int i = 0; i < 10; i++) w4.Roll(0.5f);
            w4.ClearProjectiles(); // no longer reseeds: the sequence goes on
            for (int i = 10; i < 40; i++) Assert.AreEqual(seq1[i], w4.Roll(0.5f), "sequence continues, roll " + i);
        }

        // ---- review J2-5 fixes ----

        static AugmentationRegistry _registry;

        static void Give(PlayerSimulation player, string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            player.Loadout.Acquire(definition);
        }

        static HitInfo MeleeHit(int attackerId, float damage) => new HitInfo
        {
            AttackerId = attackerId, SubjectId = 1, Tags = AugTag.MELEE, Generation = 0, Damage = damage, Direction = Vector3.right,
        };

        [Test]
        public void FireAndShock_OnTheSameOwner_RealPath_OneOverloadOnly_NoCascade()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            world.Reactions = Table();
            var tough = Tuning();
            tough.maxHealth = 1000000f;
            var a = world.AddPlayer(tough, new Vector3(-3f, 0f, 0f));
            var b = world.AddPlayer(tough, Vector3.zero);
            Give(a, "AUG_ELEM_FIRE");
            Give(a, "AUG_ELEM_SHOCK");

            world.ApplyHit(a, b, MeleeHit(a.Id, 5f));
            for (int t = 0; t < 200; t++) world.Step(Dt);

            Assert.AreEqual(1, sink.Count(GameplayEventKind.ElementalReaction), "Surcharge fires once, its explosion applies no status");
        }

        [Test]
        public void ReactionLine_OnlyFiresWhenTheAppliedStatusIsOneOfItsTwo()
        {
            var d = MakeDuel();
            var table = ScriptableObject.CreateInstance<ReactionTable>();
            table.reactions.Add(new ReactionDefinition { id = "keep", tagA = Fire, tagB = Shock, consumeA = false, consumeB = false, directDamage = 1f, outputTags = Fire | Shock });
            d.World.Reactions = null;
            Apply(d.World, Burn(d.A.Id, d.Victim.Id));
            Apply(d.World, Zap(d.A.Id, d.Victim.Id));
            d.World.Reactions = table;
            Apply(d.World, Chill(d.B.Id, d.Victim.Id)); // frost is not in the line: the older pair does not fire late
            Assert.AreEqual(0, d.Sink.Count(GameplayEventKind.ElementalReaction));
            Apply(d.World, Burn(d.B.Id, d.Victim.Id));
            Assert.AreEqual(1, d.Sink.Count(GameplayEventKind.ElementalReaction));
        }

        [Test]
        public void Roll_TwoRoundsDrawDifferentSequences_SameMatchSameSequence_NoDegenerateFirstDraw()
        {
            GameplayWorld Make() => new GameplayWorld(null, null, null, ResolutionOrder.CreateFallback(), 42u);
            List<bool> Draw(GameplayWorld w, int round)
            {
                w.ReseedRandom(round);
                var l = new List<bool>();
                for (int i = 0; i < 64; i++) l.Add(w.Roll(0.5f));
                return l;
            }
            var w1 = Make();
            var r1 = Draw(w1, 1);
            var r2 = Draw(w1, 2);
            CollectionAssert.AreNotEqual(r1, r2, "round 1 and round 2 differ");
            CollectionAssert.AreEqual(r1, Draw(Make(), 1), "same match, same round: same sequence");
            CollectionAssert.AreEqual(r2, Draw(Make(), 2));

            int firstTrue = 0;
            for (int round = 1; round <= 200; round++)
            {
                var w = Make();
                w.ReseedRandom(round);
                if (w.Roll(0.25f)) firstTrue++;
            }
            Assert.Greater(firstTrue, 10, "the first draw of a round is not always a hit");
            Assert.Less(firstTrue, 120);
        }

        // ---- the real asset ----

        [Test]
        public void ReactionTableAsset_HoldsTheThreeGddLines_AndIceGrip()
        {
            var table = Resources.Load<ReactionTable>("ReactionTable");
            Assert.IsNotNull(table, "Resources/ReactionTable.asset");
            Assert.AreEqual(4, table.reactions.Count);
            Assert.AreEqual(AugTag.WATER, table.reactions[3].tagA);
            Assert.AreEqual(Frost, table.reactions[3].tagB);
            Assert.AreEqual(0.8f, table.reactions[3].lockSeconds);
            var ids = new HashSet<string>();
            foreach (var r in table.reactions) Assert.IsTrue(ids.Add(r.id), "unique id " + r.id);

            var thermal = table.reactions[0];
            Assert.AreEqual(Fire, thermal.tagA);
            Assert.AreEqual(Frost, thermal.tagB);
            Assert.IsTrue(thermal.consumeA && thermal.consumeB);
            Assert.IsFalse(thermal.requireLock);
            Assert.AreEqual(10f, thermal.directDamage);

            var shatter = table.reactions[1];
            Assert.AreEqual(Frost, shatter.tagA);
            Assert.AreEqual(Shock, shatter.tagB);
            Assert.IsTrue(shatter.requireLock);
            Assert.AreEqual(3, shatter.projectileCount);
            Assert.AreEqual(5f, shatter.projectileDamage);

            var overload = table.reactions[2];
            Assert.AreEqual(Fire, overload.tagA);
            Assert.AreEqual(Shock, overload.tagB);
            Assert.AreEqual(1.5f, overload.explosionRadius);
            Assert.AreEqual(10f, overload.explosionDamage);
            Assert.IsTrue(overload.outputTags.HasAll(AugTag.EXPLO));

            foreach (var r in table.reactions)
            {
                Assert.AreNotEqual(AugTag.None, r.tagA);
                Assert.AreNotEqual(AugTag.None, r.tagB);
                Assert.AreNotEqual(r.tagA, r.tagB);
                Assert.IsTrue(r.lockSeconds > 0f || r.directDamage > 0f || r.explosionDamage > 0f || r.projectileDamage > 0f, r.id + " has an output");
            }
        }
    }
}
