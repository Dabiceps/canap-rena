using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The family passives (SORTS_V3 §1), the weapon gauge that paces them (§4) and Prise en glace (§5).</summary>
    public sealed class FamilyPassiveTests
    {
        const float Dt = GameplayTestFactory.Dt;

        static AugmentationDefinition Card(string id)
        {
            Assert.IsTrue(AugmentationRegistry.Discover().TryGet(id, out var d), id);
            return d;
        }

        static WeaponDefinition Weapon(string id)
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == id) return w;
            Assert.Fail(id);
            return null;
        }

        sealed class Duel
        {
            public readonly RecordingGameplaySink Sink = new RecordingGameplaySink();
            public readonly GameplayWorld World;
            public readonly PlayerSimulation A, B;

            public Duel(string weapon, params string[] cards)
            {
                World = GameplayTestFactory.World(null, Sink);
                World.Reactions = Resources.Load<ReactionTable>("ReactionTable");
                var t = GameplayTestFactory.Tuning();
                t.maxHealth = 100000f;
                A = World.AddPlayer(t, Vector3.zero);
                B = World.AddPlayer(t, new Vector3(0f, 0f, 1.5f));
                if (weapon != null) A.Kit.SetWeapon(Weapon(weapon));
                foreach (var c in cards) Assert.IsTrue(A.Kit.Place(Card(c), Carrier.Strike), c);
            }

            /// <summary>One weapon blow of this base damage, a new attack each time.</summary>
            public void Blow(float gauge, int attack, Vector3? direction = null) => World.ApplyHit(A, B, new HitInfo
            {
                AttackerId = A.Id, SubjectId = attack, Carrier = Carrier.Strike, Tags = AugTag.MELEE, Damage = 1f, Gauge = gauge, AttackId = attack,
                Direction = direction ?? Vector3.forward,
            });

            public void Wait(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++) World.Step(Dt); }

            public void Lay(AugTag family) => World.ApplyHit(A, B, new HitInfo
            {
                AttackerId = A.Id, SubjectId = 900, Carrier = Carrier.Spell1, Tags = AugTag.PROJ | family, Damage = 1f, Direction = Vector3.forward,
            });
        }

        // ---- The gauge ----

        [TestCase("Légère", new[] { 12f }, 1)]
        [TestCase("Lourde", new[] { 26f }, 1)]
        [TestCase("Dague de face", new[] { 5f, 5f, 5f }, 3)]
        [TestCase("Dague dans le dos", new[] { 10f, 10f }, 2)]
        [TestCase("Lance, pointe", new[] { 18f }, 1)]
        [TestCase("Lance, manche", new[] { 9f, 9f }, 2)]
        [TestCase("Arc rapide", new[] { 7f, 7f }, 2)]
        [TestCase("Arc chargé", new[] { 25f }, 1)]
        [TestCase("Arbalète", new[] { 10f, 6f }, 2)]
        [TestCase("Disque aller", new[] { 12f }, 1)]
        public void Gauge_LaysThePassive_OnTheExpectedBlow(string name, float[] blows, int expected)
        {
            var d = new Duel(null, "AUG_ELEM_FROST");
            for (int i = 0; i < blows.Length; i++)
            {
                Assert.IsFalse(d.B.Statuses.HasTag(AugTag.FROST), name + ", before blow " + (i + 1));
                d.Blow(blows[i], 100 + i);
            }
            Assert.AreEqual(expected, blows.Length);
            Assert.IsTrue(d.B.Statuses.HasTag(AugTag.FROST), name);
        }

        [Test]
        public void Gauge_OneSecondPause_FillsMeanwhile_ForgetsAfterThree()
        {
            var d = new Duel(null, "AUG_ELEM_FROST");
            d.Blow(12f, 1);
            Assert.AreEqual(0.88f, d.B.Statuses.SpeedMultiplier, 1e-3f);
            d.Wait(0.3f);
            d.Blow(12f, 2);
            Assert.AreEqual(0.88f, d.B.Statuses.SpeedMultiplier, 1e-3f, "pause");
            Assert.AreEqual(12f, d.World.WeaponGauge(d.A.Id, d.B.Id), 1e-3f, "but it fills");
            d.Wait(0.8f);
            d.Blow(5f, 3);
            Assert.AreEqual(0.76f, d.B.Statuses.SpeedMultiplier, 1e-3f, "the pause is over");
            d.Blow(5f, 4);
            d.Wait(3.05f);
            Assert.AreEqual(0f, d.World.WeaponGauge(d.A.Id, d.B.Id));
        }

        [Test]
        public void Gauge_OneAttackFillsOnce_CardsAreNotCounted_StrongBlowLaysTwoMarks()
        {
            var d = new Duel(null, "AUG_ELEM_FROST");
            d.Blow(7f, 1);
            d.Blow(7f, 1);
            Assert.AreEqual(7f, d.World.WeaponGauge(d.A.Id, d.B.Id), 1e-3f);
            d = new Duel(null, "AUG_ELEM_FROST");
            d.Blow(26f, 1);
            Assert.AreEqual(0.76f, d.B.Statuses.SpeedMultiplier, 1e-3f, "heavy: two marks");
        }

        /// <summary>SORTS_V3 §7: no weapon freezes the same target more than once every 3 s. The real weapons, the button pressed all the time.</summary>
        [Test]
        public void EverySevenWeapons_LayTheirPassive_AndNeverFreezeInALoop()
        {
            foreach (var weapon in KitCatalog.Weapons())
                foreach (bool back in new[] { false, true })
                {
                    var d = new Duel(weapon.id, "AUG_ELEM_FROST");
                    float last = -10f, shortest = 99f;
                    bool was = false, marked = false;
                    int freezes = 0;
                    for (int t = 0; t < 1500; t++)
                    {
                        d.A.Teleport(Vector3.zero); // the target stays within reach: the worst case
                        d.B.Teleport(new Vector3(0f, 0f, 1.4f));
                        d.World.SetCommand(d.A.Id, new PlayerCommand { Aim = new Vector2(0f, 1f), Strike = t % 8 == 0 });
                        d.World.SetCommand(d.B.Id, new PlayerCommand { Aim = new Vector2(0f, back ? 1f : -1f) });
                        d.World.Step(Dt);
                        marked |= d.B.Statuses.HasTag(AugTag.FROST);
                        bool locked = d.B.Statuses.IsLocked;
                        if (locked && !was) { freezes++; shortest = Mathf.Min(shortest, t * Dt - last); last = t * Dt; }
                        was = locked;
                    }
                    Assert.IsTrue(marked, weapon.id + " never lays its mark");
                    Assert.GreaterOrEqual(shortest, 3f, weapon.id + " freezes in a loop, " + freezes + " times in 15 s");
                }
        }

        // ---- The passives ----

        [Test]
        public void Frost_NobodyIsFrozenAgainFor2Point5Seconds_WhateverTheSource()
        {
            var d = new Duel(null);
            for (int i = 0; i < 3; i++) d.Lay(AugTag.FROST);
            Assert.IsTrue(d.B.Statuses.IsLocked);
            d.Wait(1f);
            Assert.IsFalse(d.B.Statuses.IsLocked);
            for (int i = 0; i < 4; i++) d.Lay(AugTag.FROST);
            for (int i = 0; i < 2; i++) // another source of ice, with its own status
                d.World.ApplyStatus(new StatusRequest { SourceId = d.A.Id, TargetId = d.B.Id, StatusId = "OTHER_ICE", Tags = AugTag.FROST, Duration = 1f, MaxStacks = 2, LockDuration = 1f });
            Assert.IsFalse(d.B.Statuses.IsLocked);
            d.Wait(2.4f);
            for (int i = 0; i < 3; i++) d.Lay(AugTag.FROST);
            Assert.IsTrue(d.B.Statuses.IsLocked, "2.5 s later it can be");
        }

        static float Slide(Duel d)
        {
            float z = d.B.Position.z;
            d.World.ApplyHit(d.A, d.B, new HitInfo { AttackerId = d.A.Id, SubjectId = 77, Damage = 0.01f, Knockback = 8f, Direction = Vector3.forward });
            d.Wait(1.2f);
            return d.B.Position.z - z;
        }

        [Test]
        public void Wet_NextPushesCarry40PercentFarther()
        {
            float dry = Slide(new Duel(null));
            var d = new Duel(null);
            d.Lay(AugTag.WATER);
            Assert.AreEqual(1.4f, Slide(d) / dry, 0.06f);
            d.Wait(2f);
            Assert.IsFalse(d.B.Statuses.HasTag(AugTag.WATER), "three seconds");
        }

        [Test]
        public void Averse_OnTheWeapon_SoaksTheTarget()
        {
            var d = new Duel(null, "AUG_ELEM_WATER");
            d.Blow(12f, 1);
            Assert.IsTrue(d.B.Statuses.HasTag(AugTag.WATER));
        }

        [Test]
        public void IceGrip_WaterAndIce_FreezeAtOnce_BothStatesGo()
        {
            foreach (bool waterFirst in new[] { true, false })
            {
                var d = new Duel(null);
                d.Lay(waterFirst ? AugTag.WATER : AugTag.FROST);
                Assert.IsFalse(d.B.Statuses.IsLocked);
                d.Lay(waterFirst ? AugTag.FROST : AugTag.WATER);
                Assert.IsTrue(d.B.Statuses.IsLocked);
                Assert.AreEqual(0.8f, d.B.Statuses.LockRemaining, 0.02f);
                Assert.IsFalse(d.B.Statuses.HasTag(AugTag.WATER));
                Assert.AreEqual(1, d.Sink.Count(GameplayEventKind.ElementalReaction));
                d.Wait(1f);
                d.Lay(AugTag.WATER);
                d.Lay(AugTag.FROST);
                Assert.IsFalse(d.B.Statuses.IsLocked, "no second freeze within 2.5 s");
            }
        }

        [Test]
        public void TwoElementsOnTheWeapon_TakeTurns_AndReactOnceEvery4Seconds()
        {
            var d = new Duel(null, "AUG_ELEM_WATER", "AUG_ELEM_FROST");
            int reactions = 0;
            for (int i = 0; i < 4; i++) // 1.1 s apart: water, ice (reaction), water, ice (too soon)
            {
                d.Blow(12f, i + 1);
                reactions = d.Sink.Count(GameplayEventKind.ElementalReaction);
                Assert.AreEqual(i == 0 ? 0 : 1, reactions, "blow " + (i + 1));
                d.Wait(1.1f);
            }
            Assert.IsFalse(d.B.Statuses.HasTag(AugTag.WATER), "the second state replaced the first");
        }

        [Test]
        public void Leap_GoesToTheNeighbour_OrComesBack()
        {
            var d = new Duel(null);
            var c = d.World.AddPlayer(d.B.Tuning, new Vector3(2f, 0f, 1.5f));
            d.Lay(AugTag.SHOCK);
            Assert.AreEqual(4f, c.MaxHealth - c.Health, 0.05f);
            Assert.IsFalse(c.Statuses.HasTag(AugTag.SHOCK), "an arc lays nothing");

            d = new Duel(null);
            d.Lay(AugTag.SHOCK);
            float before = d.B.Health;
            d.Wait(0.4f);
            Assert.AreEqual(4f, before - d.B.Health, 0.05f);
        }

        [Test]
        public void Weighted_HalvesTheDash_ThenLeavesARespite()
        {
            float Dash(Duel d)
            {
                float x = d.B.Position.x;
                d.World.SetCommand(d.B.Id, new PlayerCommand { Dash = true, Move = new Vector2(1f, 0f), Aim = new Vector2(1f, 0f) });
                d.World.Step(Dt);
                d.World.SetCommand(d.B.Id, default);
                d.Wait(0.5f);
                return d.B.Position.x - x;
            }
            float free = Dash(new Duel(null));
            var w = new Duel(null);
            w.Lay(AugTag.STONE);
            Assert.AreEqual(0.5f, Dash(w) / free, 0.1f);
            w.Wait(1.2f);
            w.Lay(AugTag.STONE);
            Assert.IsFalse(w.B.Statuses.HasTag(AugTag.STONE), "respite");
            w.Wait(2f);
            w.Lay(AugTag.STONE);
            Assert.IsTrue(w.B.Statuses.HasTag(AugTag.STONE));
        }

        [Test]
        public void Drift_CarriesTheWayOfTheBlow_ButNotOverTheEdge()
        {
            var d = new Duel(null);
            d.Lay(AugTag.WIND);
            float z = d.B.Position.z;
            d.Wait(1f);
            Assert.AreEqual(1.2f, d.B.Position.z - z, 0.1f);

            d = new Duel(null);
            const int size = 12;
            var cells = new TerrainCellKind[size * size];
            for (int i = 0; i < cells.Length; i++) cells[i] = i / size >= 6 ? TerrainCellKind.Void : TerrainCellKind.Floor;
            d.World.Terrain = new GridTerrain(size, size, cells, new int[size * size], new float[size * size]);
            d.A.Teleport(new Vector3(5f, 0f, 4f));
            d.B.Teleport(new Vector3(5f, 0f, 5.4f));
            d.Lay(AugTag.WIND);
            d.Wait(1.6f);
            Assert.Less(d.B.Position.z, 6f);
            Assert.AreEqual(PlayerLifeState.Alive, d.B.State);
        }

        [Test]
        public void StuckShadow_NextBlowComesAgain_UnlessYouMove_WithinTheCap()
        {
            foreach (bool moves in new[] { false, true })
            {
                var d = new Duel(null);
                d.Lay(AugTag.SHADOW);
                d.World.ApplyHit(d.A, d.B, new HitInfo { AttackerId = d.A.Id, SubjectId = 5, Damage = 20f, Direction = Vector3.forward });
                if (moves) d.B.Teleport(new Vector3(3f, 0f, 1.5f));
                float before = d.B.Health;
                d.Wait(0.6f);
                Assert.AreEqual(moves ? 0f : 8f, before - d.B.Health, 0.05f);
            }
            var cap = new Duel(null);
            cap.Lay(AugTag.SHADOW);
            float full = cap.B.Health;
            cap.World.ApplyHit(cap.A, cap.B, new HitInfo { AttackerId = cap.A.Id, SubjectId = 5, Damage = 50f, Direction = Vector3.forward });
            cap.Wait(0.6f);
            Assert.AreEqual(60f, full - cap.B.Health, 0.1f);
        }

        [Test]
        public void SpellsOfTheLot_CarryTheirFamily()
        {
            var expected = new Dictionary<string, AugTag>
            {
                { "SPELL_SPLIT_SPIKE", AugTag.FROST }, { "SPELL_WAVE", AugTag.WATER }, { "SPELL_TORNADO", AugTag.WIND },
                { "SPELL_ZIGZAG", AugTag.SHOCK }, { "SPELL_WALL", AugTag.STONE }, { "SPELL_SHADOW_OPPOSITE", AugTag.SHADOW },
            };
            foreach (var s in KitCatalog.Spells())
                if (expected.TryGetValue(s.id, out var family)) { Assert.AreEqual(family, s.element & GameplayWorld.Families, s.id); expected.Remove(s.id); }
            Assert.IsEmpty(expected);
        }
    }
}
