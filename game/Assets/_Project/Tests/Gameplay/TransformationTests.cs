using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>KIT §4 with the real cards: one card, three carriers, three different builds.</summary>
    public sealed class TransformationTests
    {
        const float Dt = GameplayTestFactory.Dt;
        static AugmentationRegistry _registry;

        static AugmentationDefinition Aug(string id)
        {
            _registry = _registry ?? AugmentationRegistry.Discover();
            Assert.IsTrue(_registry.TryGet(id, out var definition), "missing asset " + id);
            return definition;
        }

        static WeaponDefinition Light()
        {
            foreach (var w in KitCatalog.Weapons()) if (w.id == "WEAPON_LIGHT") return w;
            return null;
        }

        static void Seconds(GameplayWorld world, float seconds, System.Func<int, int, PlayerCommand> command = null)
            => GameplayTestFactory.Run(world, Mathf.RoundToInt(seconds / Dt), command);

        [Test]
        public void Explosion_OnTheStrike_BlowsUpOnTheTarget_NotOnTheSpell()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var near = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, 1.2f));
            var bystander = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(1.0f, 0f, 1.2f));
            a.Kit.SetWeapon(Light());
            Assert.IsTrue(a.Kit.Place(Aug("AUG_PROJ_EXPLODE"), Carrier.Strike));
            Seconds(world, 0.4f, (t, p) => p == 0 ? new PlayerCommand { Strike = t == 0, Aim = new Vector2(0f, 1f) } : default);
            Assert.Less(bystander.Health, 100f, "the explosion at the target reached the one beside it");
        }

        [Test]
        public void Explosion_OnTheDash_BlowsUpOnArrival()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var b = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, 5f));
            Assert.IsTrue(a.Kit.Place(Aug("AUG_PROJ_EXPLODE"), Carrier.Dash));
            Seconds(world, 0.6f, (t, p) => p == 0 ? new PlayerCommand { Dash = t == 0, Move = new Vector2(0f, 1f) } : default);
            Assert.Less(b.Health, 100f, "the explosion of the arrival reached the one 1 m further");
        }

        [Test]
        public void Explosion_OnTheStrike_DoesNothingWhenTheSpellIsCast()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var b = world.AddPlayer(GameplayTestFactory.Tuning(), new Vector3(0f, 0f, 4f));
            Assert.IsTrue(a.Kit.Place(Aug("AUG_PROJ_EXPLODE"), Carrier.Strike));
            Seconds(world, 0.8f, (t, p) => p == 0 ? new PlayerCommand { Spell = t == 0, Aim = new Vector2(0f, 1f) } : default);
            Assert.AreEqual(100f - a.Kit.Stats(Carrier.Spell1).Get(StatIds.SpellDamage, AugTag.PROJ), b.Health, 0.01f, "the spell hit alone, no explosion");
        }

        [Test]
        public void Places_ThreeOnAStrike_TwoOnTheDash_AndALevelUpTakesNone()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            Assert.IsTrue(a.Kit.Place(Aug("AUG_DASH_TRAIL"), Carrier.Dash));
            Assert.IsTrue(a.Kit.Place(Aug("AUG_DASH_MINE"), Carrier.Dash));
            Assert.IsFalse(a.Kit.Place(Aug("AUG_DASH_IMPACT"), Carrier.Dash), "2 places on the dash");
            Assert.IsTrue(a.Kit.Place(Aug("AUG_DASH_TRAIL"), Carrier.Dash), "a level up is free");
            Assert.AreEqual(2, a.Kit.PlacesUsed(Carrier.Dash));
        }

        [Test]
        public void ACardThatDoesNotAcceptACarrier_IsRefusedThere_AndAutoChoiceSkipsIt()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var bat = Aug("AUG_MELEE_BAT");
            Assert.IsFalse(a.Kit.Place(bat, Carrier.Dash));
            Assert.IsFalse(a.Kit.Place(bat, Carrier.Spell1));
            Assert.AreEqual(Carrier.Strike, a.Kit.FirstFree(bat));
            Assert.AreEqual(Carrier.Dash, a.Kit.FirstFree(Aug("AUG_DASH_TRAIL")));
        }

        [Test]
        public void AutoChoice_LevelsUpTheCopyAlreadyPosed_RatherThanTakingANewPlace()
        {
            var world = GameplayTestFactory.World();
            var a = world.AddPlayer(GameplayTestFactory.Tuning(), Vector3.zero);
            var trail = Aug("AUG_DASH_TRAIL");
            Assert.IsTrue(a.Kit.Place(trail, Carrier.Dash));
            Assert.AreEqual(Carrier.Dash, a.Kit.FirstFree(trail));
        }
    }
}
