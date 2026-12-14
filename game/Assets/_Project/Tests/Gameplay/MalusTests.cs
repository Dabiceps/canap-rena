using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;
using static CanapRena.Tests.Gameplay.GameplayTestFactory;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>
    /// The 10 malus of GDD §5.5 read from the real assets (no code per malus: stats and generic effects),
    /// and the rarity of the 10 J1 augmentations (GDD §4.6). Defaults: speed 6, accel 0.08 s, spell 15 damage, 100 HP, dt 0.01.
    /// </summary>
    public sealed class MalusTests
    {
        static readonly string[] MalusIds =
        {
            "MAL_HOTPOTATO", "MAL_SOAP", "MAL_BIGHEAD", "MAL_HICCUP", "MAL_BALLOON",
            "MAL_MAGNET", "MAL_FOAM", "MAL_WOBBLY", "MAL_GLASS", "MAL_TIN_CANS",
        };

        static AugmentationRegistry _registry;

        static AugmentationDefinition Def(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static PlayerSimulation Spawn(GameplayWorld world, Vector3 at, string malus = null)
        {
            var player = world.AddPlayer(Tuning(), at);
            if (malus != null) player.Loadout.Acquire(Def(malus));
            return player;
        }

        [Test]
        public void TenMalus_Load_WithRarityMalusAndEffects()
        {
            foreach (var id in MalusIds)
            {
                var def = Def(id);
                Assert.AreEqual(id, def.id);
                Assert.IsNotNull(def.rarity, id);
                Assert.IsTrue(def.rarity.isMalus, id + " must be of a malus rarity");
                Assert.AreEqual(id + ".name", def.nameKey);
                Assert.AreEqual(id + ".desc", def.descKey);
                Assert.IsNotEmpty(def.effects, id);
                foreach (var binding in def.effects) Assert.IsNotNull(binding.effect, id + ": effect type missing");
            }
        }

        [Test]
        public void MalusRarity_IsNeverOffered_ByTheNormalDraw()
        {
            Assert.AreEqual(0f, Def("MAL_SOAP").rarity.offerWeight);
        }

        [Test]
        public void Soap_AccelerationAndBraking_AreScaledBy0_3()
        {
            var plain = World(); var a = Spawn(plain, Vector3.zero);
            var soapy = World(); var b = Spawn(soapy, Vector3.zero, "MAL_SOAP");
            Run(plain, 5, (t, p) => Move(1f, 0f));
            Run(soapy, 5, (t, p) => Move(1f, 0f));
            Assert.AreEqual(0.3f, b.MoveVelocity.magnitude / a.MoveVelocity.magnitude, 0.01f);
        }

        [Test]
        public void BigHead_HitRadius_Grows40Percent_TerrainBodyDoesNot()
        {
            var world = World();
            var p = Spawn(world, Vector3.zero, "MAL_BIGHEAD");
            Assert.AreEqual(p.Tuning.bodyRadius * 1.4f, p.HitRadius, 1e-4f);
            Assert.AreEqual(0.4f, p.Tuning.bodyRadius, 1e-4f);
        }

        [Test]
        public void Balloon_KnockbackTaken_Is1_6()
        {
            var plain = Spawn(World(), Vector3.zero);
            var balloon = Spawn(World(), Vector3.zero, "MAL_BALLOON");
            plain.ReceiveHit(Hit(1, 0f, 7f, Vector3.right));
            balloon.ReceiveHit(Hit(1, 0f, 7f, Vector3.right));
            Assert.AreEqual(1.6f, balloon.KnockbackVelocity.magnitude / plain.KnockbackVelocity.magnitude, 1e-3f);
        }

        [Test]
        public void Foam_Spells_Do60PercentDamage_AndPushTwiceAsFar_StrikesUntouched()
        {
            var p = Spawn(World(), Vector3.zero, "MAL_FOAM");
            Assert.AreEqual(9f, p.Stats.Get(StatIds.SpellDamage, AugTag.PROJ), 1e-3f);
            Assert.AreEqual(6f, p.Stats.Get(StatIds.SpellKnockback, AugTag.PROJ), 1e-3f);
            Assert.AreEqual(12f, p.Stats.Get(StatIds.StrikeDamage, AugTag.MELEE), 1e-3f);
        }

        [Test]
        public void Glass_MaxHealth_Minus30Percent()
        {
            var p = Spawn(World(), Vector3.zero, "MAL_GLASS");
            Assert.AreEqual(70f, p.MaxHealth, 1e-3f);
        }

        [Test]
        public void TinCans_Speed_Minus10Percent()
        {
            var p = Spawn(World(), Vector3.zero, "MAL_TIN_CANS");
            Assert.AreEqual(5.4f, p.Stats.Get(StatIds.MoveSpeed), 1e-3f);
        }

        [Test]
        public void Malus_Removed_RestoresTheStats()
        {
            var p = Spawn(World(), Vector3.zero, "MAL_GLASS");
            p.Loadout.Acquire(Def("MAL_SOAP"));
            Assert.IsTrue(p.Loadout.Remove(Def("MAL_GLASS")));
            Assert.IsTrue(p.Loadout.Remove(Def("MAL_SOAP")));
            Assert.AreEqual(100f, p.MaxHealth, 1e-3f);
            Assert.AreEqual(1f, p.Stats.Get(StatIds.Acceleration), 1e-4f);
        }

        [Test]
        public void Hiccup_AnnouncesThenDashes_EveryFiveSeconds()
        {
            var sink = new RecordingGameplaySink();
            var world = World(null, sink);
            Spawn(world, Vector3.zero, "MAL_HICCUP");
            Run(world, 530);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.DashTelegraph), "announced at 5 s");
            Assert.AreEqual(0, sink.Count(GameplayEventKind.Dash), "not yet: 0.5 s of warning");
            Run(world, 70);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Dash));
        }

        [Test]
        public void Wobbly_OneBaseSpellOutOfThree_LeavesWithAnAngleError_Within45Degrees()
        {
            var world = World();
            Spawn(world, Vector3.zero, "MAL_WOBBLY");
            for (int cast = 1; cast <= 6; cast++)
            {
                world.ClearProjectiles();
                Run(world, 1, (t, p) => new PlayerCommand { Spell = true, Aim = new Vector2(1f, 0f) });
                Assert.AreEqual(1, world.Projectiles.Count);
                var direction = world.Projectiles[0].Direction;
                float angle = Mathf.Abs(Vector3.SignedAngle(Vector3.right, direction, Vector3.up));
                if (cast % 3 == 0) { Assert.Greater(angle, 0.01f, "cast " + cast); Assert.LessOrEqual(angle, 45.01f); }
                else Assert.AreEqual(0f, angle, 0.01f, "cast " + cast);
                Run(world, 80);
            }
        }

        [Test]
        public void Wobbly_IsDeterministic()
        {
            float First()
            {
                var world = World();
                Spawn(world, Vector3.zero, "MAL_WOBBLY");
                float last = 0f;
                for (int cast = 1; cast <= 3; cast++)
                {
                    world.ClearProjectiles();
                    Run(world, 1, (t, p) => new PlayerCommand { Spell = true, Aim = new Vector2(1f, 0f) });
                    last = world.Projectiles[0].Direction.z;
                    Run(world, 80);
                }
                return last;
            }
            Assert.AreEqual(First(), First());
        }

        [Test]
        public void HotPotato_Explodes_After15Seconds_For40Damage_ToTheCarrierOnly()
        {
            var world = World();
            var carrier = Spawn(world, Vector3.zero, "MAL_HOTPOTATO");
            var other = Spawn(world, new Vector3(20f, 0f, 0f));
            Run(world, 1400);
            Assert.AreEqual(100f, carrier.Health, 1e-3f);
            Run(world, 120);
            Assert.AreEqual(60f, carrier.Health, 1e-3f);
            Assert.AreEqual(100f, other.Health, 1e-3f);
        }

        [Test]
        public void HotPotato_SelfKill_CreditsNobody_ButKeepsTheLastRealAttacker()
        {
            GameplayEvent DeathOf(int lastAttacker)
            {
                var sink = new RecordingGameplaySink();
                var world = World(null, sink);
                var carrier = Spawn(world, Vector3.zero, "MAL_HOTPOTATO");
                Spawn(world, new Vector3(20f, 0f, 0f));
                world.ApplyHit(null, carrier, Hit(lastAttacker, 70f, 0f, Vector3.forward)); // 30 HP left, the bomb deals 40
                Run(world, 1700);
                foreach (var e in sink.Events) if (e.Kind == GameplayEventKind.Death && e.PlayerId == carrier.Id) return e;
                Assert.Fail("the carrier did not die");
                return default;
            }
            Assert.AreEqual(-1, DeathOf(-1).OtherId, "no real attacker: nobody (never the carrier)");
            Assert.AreEqual(1, DeathOf(1).OtherId, "last real attacker kept");
        }

        [Test]
        public void Magnet_BendsEnemyProjectiles_ThatPassWithin4m_Only()
        {
            Vector3 Fire(string malus, Vector3 magnetAt)
            {
                var world = World();
                Spawn(world, Vector3.zero);
                Spawn(world, magnetAt, malus);
                Run(world, 30, (t, p) => p == 0 ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(1f, 0f) } : default);
                Assert.AreEqual(1, world.Projectiles.Count);
                return world.Projectiles[0].Direction;
            }
            Assert.AreEqual(0f, Fire(null, new Vector3(6f, 0f, 2f)).z, 1e-4f, "no magnet");
            Assert.Greater(Fire("MAL_MAGNET", new Vector3(6f, 0f, 2f)).z, 0.02f, "inside 4 m: bent toward the magnet");
            Assert.AreEqual(0f, Fire("MAL_MAGNET", new Vector3(9f, 0f, 8f)).z, 1e-4f, "far: untouched");
        }

        [Test]
        public void J1Augmentations_HaveTheirGddRarity_AndTextKeysFromTheirId()
        {
            string[] silver = { "AUG_PROJ_BOUNCE", "AUG_PROJ_TRAIL", "AUG_MELEE_BAT", "AUG_DASH_TRAIL", "AUG_ELEM_FIRE", "AUG_ELEM_FROST" };
            string[] gold = { "AUG_PROJ_EXPLODE", "AUG_PROJ_SPLIT", "AUG_PROJ_MULTI", "AUG_MELEE_WAVE" };
            foreach (var id in silver) Assert.AreEqual("RAR_SILVER", Def(id).rarity.id, id);
            foreach (var id in gold) Assert.AreEqual("RAR_GOLD", Def(id).rarity.id, id);
            foreach (var id in silver) { Assert.AreEqual(id + ".name", Def(id).nameKey); Assert.AreEqual(id + ".desc", Def(id).descKey); }
            foreach (var id in gold) { Assert.AreEqual(id + ".name", Def(id).nameKey); Assert.AreEqual(id + ".desc", Def(id).descKey); }
        }

        [Test]
        public void Rarities_HaveAFrameColor_AndSilverGoldMalusAreNotAnimated()
        {
            foreach (var id in new[] { "AUG_PROJ_BOUNCE", "AUG_PROJ_EXPLODE", "MAL_SOAP" })
                Assert.AreNotEqual(Color.white, Def(id).rarity.frameColor, id);
            Assert.IsFalse(Def("AUG_PROJ_BOUNCE").rarity.animatedFrame);
            Assert.IsFalse(Def("MAL_SOAP").rarity.animatedFrame);
        }
    }
}
