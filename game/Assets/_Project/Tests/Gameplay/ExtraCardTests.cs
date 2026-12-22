using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>The extra cards of KIT §7 that need no screen: one test each.</summary>
    public sealed class ExtraCardTests
    {
        const float Dt = GameplayTestFactory.Dt;
        static readonly AugmentationRegistry Registry = AugmentationRegistry.Discover();
        static readonly Vector2 North = new Vector2(0f, 1f);

        static AugmentationDefinition Aug(string id)
        {
            Assert.IsTrue(Registry.TryGet(id, out var def), id);
            return def;
        }

        static SpellDefinition Spell(string id)
        {
            foreach (var s in KitCatalog.Spells()) if (s.id == id) return s;
            Assert.Fail(id);
            return null;
        }

        /// <summary>Hero at the origin facing north (light sword, fireball and wave), dummies of 1000 HP at the given points.</summary>
        static PlayerSimulation[] Setup(out GameplayWorld world, out PlayerSimulation hero, RecordingGameplaySink sink = null, params Vector2[] dummies)
        {
            world = GameplayTestFactory.World(null, sink);
            hero = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") hero.Kit.SetWeapon(w);
            hero.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            hero.Kit.SetSpell(1, Spell("SPELL_WAVE"));
            var tough = GameplayTestFactory.Tuning();
            tough.maxHealth = 1000f;
            var others = new PlayerSimulation[dummies.Length];
            for (int i = 0; i < dummies.Length; i++) others[i] = world.AddPlayer(tough, new Vector3(dummies[i].x, 0f, dummies[i].y));
            return others;
        }

        static void Run(GameplayWorld world, float seconds, float strikeAt = -1f, float spell1At = -1f, float spell2At = -1f)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int t = 0; t < n; t++)
            {
                world.SetCommand(0, new PlayerCommand
                {
                    Strike = strikeAt >= 0f && t == Mathf.RoundToInt(strikeAt / Dt),
                    Spell = spell1At >= 0f && t == Mathf.RoundToInt(spell1At / Dt),
                    Spell2 = spell2At >= 0f && t == Mathf.RoundToInt(spell2At / Dt),
                    Aim = North,
                });
                world.Step(Dt);
            }
        }

        [Test]
        public void Glass_HitsHarder_ButHasLessHealth()
        {
            var a = Setup(out var w0, out var h0, null, new Vector2(0f, 1.2f));
            Run(w0, 0.4f, 0f);
            var b = Setup(out var w1, out var h1, null, new Vector2(0f, 1.2f));
            h1.Loadout.Acquire(Aug("AUG_GLOBAL_GLASS"));
            Run(w1, 0.4f, 0f);
            Assert.Less(b[0].Health, a[0].Health - 1f, "+40 % damage");
            Assert.AreEqual(h0.MaxHealth * 0.65f, h1.MaxHealth, 0.01f);
        }

        [Test]
        public void Tiny_IsFaster_AndPushedFurther()
        {
            Setup(out _, out var h0, null);
            Setup(out _, out var h1, null);
            h1.Loadout.Acquire(Aug("AUG_GLOBAL_TINY"));
            Assert.Greater(h1.Stats.Get(StatIds.MoveSpeed), h0.Stats.Get(StatIds.MoveSpeed));
            Assert.Greater(h1.Stats.Get(StatIds.KnockbackTaken), h0.Stats.Get(StatIds.KnockbackTaken));
        }

        [Test]
        public void Close_AHitWithTheWeaponShortensTheCooldowns()
        {
            float Left(bool card)
            {
                Setup(out var w, out var h, null, new Vector2(0f, 1.2f));
                if (card) h.Loadout.Acquire(Aug("AUG_GLOBAL_CLOSE"));
                Run(w, 0.5f, 0.3f, 0.0f);
                return h.SpellCooldown(0);
            }
            Assert.Less(Left(true), Left(false) - 0.15f);
        }

        [Test]
        public void Backwall_LowOnHealth_CooldownsGoTwiceAsFast()
        {
            float Left(bool card, bool low)
            {
                Setup(out var w, out var h, null);
                if (card) h.Loadout.Acquire(Aug("AUG_GLOBAL_BACKWALL"));
                if (low) w.DamageSelf(h.Id, h.MaxHealth * 0.8f, AugTag.None);
                Run(w, 0.6f, -1f, 0.0f);
                return h.SpellCooldown(0);
            }
            float control = Left(false, true);
            Assert.AreEqual(control, Left(true, false), 0.02f, "healthy: nothing changes");
            Assert.Less(Left(true, true), control - 0.08f);
        }

        [Test]
        public void Reprieve_AKillingBlowLeavesOneHealth_OncePerRound()
        {
            Setup(out var w, out var h, null);
            h.Loadout.Acquire(Aug("AUG_GLOBAL_REPRIEVE"));
            Assert.IsTrue(h.ReceiveHit(GameplayTestFactory.Hit(5, 9999f, 0f, Vector3.forward)));
            Assert.AreEqual(1f, h.Health, 1e-3f);
            Assert.IsTrue(h.IsInvulnerable);
            Run(w, 1.4f);
            Assert.IsTrue(h.ReceiveHit(GameplayTestFactory.Hit(5, 9999f, 0f, Vector3.forward)));
            Assert.AreEqual(0f, h.Health, 1e-3f, "only once");
        }

        [Test]
        public void Double_CastingBringsBackThePreviousSpell_NeverInALoop()
        {
            var sink = new RecordingGameplaySink();
            Setup(out var w, out var h, sink, new Vector2(0f, 6f));
            h.Loadout.Acquire(Aug("AUG_GLOBAL_DOUBLE"));
            Run(w, 0.1f, -1f, 0.0f);
            Assert.AreEqual(1, sink.Count(GameplayEventKind.Cast), "the first spell has no previous one");
            Run(w, 0.1f, -1f, -1f, 0.0f);
            Run(w, 2f);
            Assert.AreEqual(3, sink.Count(GameplayEventKind.Cast), "the second spell and the first one again, nothing more");
        }

        [Test]
        public void Chaos_TheTransformationsChangeCarrier_AndKeepTheirLevels()
        {
            Setup(out _, out var h, null);
            h.Kit.Place(Aug("AUG_MELEE_ARC"), Carrier.Strike);
            h.Kit.Place(Aug("AUG_MELEE_ARC"), Carrier.Strike);
            h.Kit.Place(Aug("AUG_PROJ_PIERCE"), Carrier.Strike);
            bool moved = false;
            for (ulong seed = 1; seed < 20 && !moved; seed++)
            {
                h.Kit.Reshuffle(seed);
                moved = h.Kit.PlacesUsed(Carrier.Strike) < 2;
            }
            Assert.IsTrue(moved, "the pierce card left the strike");
            int total = 0;
            for (int c = 1; c < Carriers.Count; c++) foreach (var i in h.Kit.Loadout((Carrier)c)?.Instances ?? new System.Collections.Generic.List<AugmentationInstance>()) total += i.Level;
            Assert.AreEqual(3, total, "levels are kept");
        }

        [Test]
        public void AllOrNothing_TheStrikeHitsTwiceAndAHalfAsHard()
        {
            var a = Setup(out var w0, out _, null, new Vector2(0f, 1.2f));
            Run(w0, 0.4f, 0f);
            var b = Setup(out var w1, out var h1, null, new Vector2(0f, 1.2f));
            h1.Kit.Place(Aug("AUG_ALL_OR_NOTHING"), Carrier.Strike);
            Run(w1, 0.4f, 0f);
            Assert.AreEqual((1000f - a[0].Health) * 2.5f, 1000f - b[0].Health, 0.5f);
        }

        [Test]
        public void Flameback_TheStrikeAlsoHitsBehind()
        {
            var behind = new Vector2(0f, -1.5f);
            var a = Setup(out var w0, out _, null, behind);
            Run(w0, 0.5f, 0f);
            var b = Setup(out var w1, out var h1, null, behind);
            h1.Kit.Place(Aug("AUG_FLAMEBACK"), Carrier.Strike);
            Run(w1, 0.5f, 0f);
            Assert.AreEqual(1000f, a[0].Health, 1e-3f);
            Assert.Less(b[0].Health, 1000f);
        }

        [Test]
        public void Grapple_TheTargetIsPulledInsteadOfPushed()
        {
            var a = Setup(out var w0, out _, null, new Vector2(0f, 1.2f));
            Run(w0, 0.6f, 0f);
            var b = Setup(out var w1, out var h1, null, new Vector2(0f, 1.2f));
            h1.Kit.Place(Aug("AUG_GRAPPLE"), Carrier.Strike);
            Run(w1, 0.6f, 0f);
            Assert.Greater(a[0].Position.z, 1.5f, "pushed away");
            Assert.Less(b[0].Position.z, a[0].Position.z - 0.5f, "pulled toward the wielder");
        }

        [Test]
        public void Swap_AHitTradesThePlaces()
        {
            var b = Setup(out var w, out var h, null, new Vector2(0f, 1.2f));
            h.Kit.Place(Aug("AUG_SWAP"), Carrier.Strike);
            Run(w, 0.4f, 0f);
            Assert.Greater(h.Position.z, 1f, "the wielder is where the target was");
            Assert.Less(b[0].Position.z, 1f, "and the target where the wielder was");
        }

        [Test]
        public void Relay_AHitSendsAShotFromTheTargetAtTheNearestOther()
        {
            var near = new Vector2(3.5f, 1.2f);
            var a = Setup(out var w0, out _, null, new Vector2(0f, 1.2f), near);
            Run(w0, 1.2f, 0f);
            var b = Setup(out var w1, out var h1, null, new Vector2(0f, 1.2f), near);
            h1.Kit.Place(Aug("AUG_RELAY"), Carrier.Strike);
            Run(w1, 1.2f, 0f);
            Assert.AreEqual(1000f, a[1].Health, 1e-3f);
            Assert.Less(b[1].Health, 1000f);
        }
    }
}
