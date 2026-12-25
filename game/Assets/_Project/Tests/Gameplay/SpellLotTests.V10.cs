using System.Collections.Generic;
using System.Linq;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Passe v10: Vague, Roulis against a wall, the disc against the Gros caillou.</summary>
    public sealed partial class SpellLotTests
    {
        static WeaponDefinition DiscWeapon() => KitCatalog.Weapons().First(w => w.kind == WeaponKind.Disc);

        // ---- Gros caillou and the disc ----

        [Test]
        public void Stone_SendsTheDiscBack_OnTheWayOut_AndNothingPassesIt()
        {
            var s = new Scene("SPELL_SLIDER");
            var thrower = s.Dummy(0f, 7f);
            thrower.Kit.SetWeapon(DiscWeapon());
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.World.Sliders.Count);
            float stone = s.World.Sliders[0].Position.z;
            float nearest = 99f, farthestBack = 0f;
            s.Run(2f, t =>
            {
                s.Next[1].Aim = new Vector2(0f, -1f); s.Next[1].Strike = t == 2;
                var d = s.World.DiscOf(1);
                if (d != null) { nearest = Mathf.Min(nearest, d.Position.z - stone); farthestBack = Mathf.Max(farthestBack, d.Position.z); }
            });
            Assert.Greater(nearest, 0f, "it never passed the stone");
            Assert.GreaterOrEqual(s.Count(GameplayEventKind.Reflect), 1, "the disc also sends the stone away, as an arrow does");
            s.Run(6f);
            Assert.AreEqual(0, s.World.DiscCount(1), "back in the hand of its thrower");
        }

        [Test]
        public void Stone_DiscThrownAtTheStone_ComesBackToTheThrower_NotThroughIt()
        {
            var s = new Scene("SPELL_SLIDER");
            var thrower = s.Dummy(0f, 7f);
            thrower.Kit.SetWeapon(DiscWeapon());
            s.Press();
            s.Run(0.1f);
            float stone = s.World.Sliders[0].Position.z;
            bool reversed = false;
            float lastZ = 99f;
            s.Run(1.5f, t =>
            {
                s.Next[1].Aim = new Vector2(0f, -1f); s.Next[1].Strike = t == 2;
                var d = s.World.DiscOf(1);
                if (d == null) return;
                if (d.Position.z > lastZ + 0.01f && lastZ < 98f && d.Phase == DiscPhase.Out) reversed = true;
                lastZ = d.Position.z;
            });
            Assert.IsTrue(reversed, "the disc turned round on the stone");
        }

        // ---- Roulis against a wall ----

        [Test]
        public void Roll_SlidingAlongTheWallAtAnAngle_StillHurts_Once()
        {
            var s = Middle("SPELL_ROLL");
            s.World.Terrain = Floor((x, z) => x == 14 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            var other = s.Dummy(13f, 11f);
            s.Press(1f, 1f);
            s.Run(2.5f, _ => HoldKey(s, 1f, 1f));
            Assert.AreEqual(6f, s.Blows(other), 0.01f, "pushed against the wall, even sideways");
        }

        [Test]
        public void Roll_FarFromAnyWall_NobodyIsHurt()
        {
            var s = Middle("SPELL_ROLL");
            var other = s.Dummy(10f, 11f);
            s.Press(1f, 0f);
            s.Run(2.5f, _ => HoldKey(s, 1f, 0f));
            Assert.AreEqual(0f, s.Blows(other), "nothing to bump into");
            Assert.AreEqual(Full, other.Health);
        }

        [Test]
        public void Roll_TheBumpCarriesTheCardsOfTheSpell_Brasier([Values("AUG_ELEM_FIRE")] string card)
        {
            var s = Middle("SPELL_ROLL", card);
            s.World.Terrain = Floor((x, z) => x == 14 ? TerrainCellKind.Block : TerrainCellKind.Floor);
            var other = s.Dummy(13f, 12f);
            s.Press(1f, 0f);
            s.Run(3f, _ => HoldKey(s, 1f, 0f));
            Assert.AreEqual(6f, s.Blows(other), 0.01f, "the bump");
            if (card == "AUG_ELEM_FIRE") Assert.Less(other.Health, Full - 6.5f, "and it burns");
        }

        // ---- Vague ----

        [Test]
        public void Wave_EveryCardThatFitsStillHurts()
        {
            var failures = new List<string>();
            var registry = AugmentationRegistry.Discover();
            foreach (var card in registry.All)
            {
                if (card == null || !card.transformation || card.rarity == null || card.rarity.isMalus || card.meta != MetaCardKind.None) continue;
                var s = new Scene("SPELL_WAVE");
                if (!s.Hero.Kit.CanPlace(card, Carrier.Spell1)) continue;
                s.Hero.Kit.Place(card, Carrier.Spell1);
                var target = s.Dummy(0f, 3f);
                s.Press();
                s.Run(1.5f);
                if (s.Blows(target) <= 0.01f && target.Health >= Full) failures.Add(card.id);
            }
            UnityEngine.Debug.Log("[V10] wave: cards that fit and do no damage: " + (failures.Count == 0 ? "none" : string.Join(", ", failures)));
            CollectionAssert.IsEmpty(failures, "a card on the wave takes the damage away");
        }

        [Test]
        public void Wave_AfterADashWithTheIceBridge_StillHurts()
        {
            var s = new Scene("SPELL_WAVE");
            s.World.Terrain = Floor((x, z) => z >= 10 && z <= 12 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 8.6f));
            Assert.IsTrue(s.Hero.Kit.Place(Card("AUG_TERRAIN_ICEBRIDGE"), Carrier.Dash), "the bridge on the dash");
            var target = s.Dummy(12.5f, 14.4f);
            s.Next[0].Dash = true; s.Next[0].Move = new Vector2(0f, 1f); s.Next[0].Aim = new Vector2(0f, 1f);
            s.Run(0.9f);
            Assert.AreEqual(PlayerLifeState.Alive, s.Hero.State, "crossed on the slabs");
            s.Press(0f, 1f);
            s.Run(1.5f);
            UnityEngine.Debug.Log($"[V10] wave after the bridge: hero at z {s.Hero.Position.z:F1}, target health {target.Health:F1}");
            Assert.AreEqual(9f, s.Blows(target), 0.01f);
        }

        [Test]
        public void Spells_DamageTable()
        {
            var lines = KitCatalog.Spells().OrderBy(x => x.damage).Select(x => $"{x.id} {x.damage:F0}");
            UnityEngine.Debug.Log("[V10] damage of the spells: " + string.Join(" | ", lines));
        }
    }
}
