using CanapRena.Core;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    /// <summary>Réacteur.</summary>
    public sealed partial class SpellLotTests
    {
        static void Hold(Scene s, float x, float z) { s.Next[0].SpellsHeld = 1; s.Next[0].Aim = new Vector2(x, z).normalized; }

        [Test]
        public void Jet_FliesAwayFromTheAim_OverTheVoid_AndBurnsBehind()
        {
            var s = new Scene("SPELL_JET");
            s.World.Terrain = Floor((x, z) => z >= 10 && z < 16 ? TerrainCellKind.Void : TerrainCellKind.Floor);
            s.Hero.Teleport(new Vector3(12.5f, 0f, 8f));
            var behind = s.Dummy(12.5f, 7f);
            s.Press(0f, -1f);
            s.Run(1.5f, t =>
            {
                if (t < 125) Hold(s, 0f, -1f);
                if (t == 95) Assert.IsTrue(s.World.JetOf(s.Hero.Id).Ending, "announced");
                if (t == 60) Assert.IsFalse(s.World.JetOf(s.Hero.Id).Ending);
            });
            Assert.AreEqual(PlayerLifeState.Alive, s.Hero.State);
            Assert.AreEqual(8f + 9f * 1.2f, s.Hero.Position.z, 0.9f);
            Assert.AreEqual(0, s.World.Jets.Count);
            Assert.AreEqual(5f, s.Blows(behind), 0.01f, "it left the jet after one burn");
            Assert.IsTrue(behind.Statuses.HasTag(CanapRena.Core.Augmentations.AugTag.FIRE), "the passive");
            Assert.AreEqual(1, s.Count(GameplayEventKind.SpellMoment), "the landing");

            s = new Scene("SPELL_JET"); // a follower takes three burns, no more
            var follower = s.Dummy(0f, -1.2f);
            s.Press(0f, -1f);
            s.Run(1.2f, t => { Hold(s, 0f, -1f); follower.Teleport(s.Hero.Position + new Vector3(0f, 0f, -1.2f)); });
            Assert.AreEqual(15f, s.Blows(follower), 0.01f);
        }

        [Test]
        public void Jet_LetGoOrStruckOverTheVoid_Falls_AndTheAimSteers()
        {
            foreach (bool struck in new[] { false, true })
            {
                var s = new Scene("SPELL_JET");
                s.World.Terrain = Floor((x, z) => z >= 10 ? TerrainCellKind.Void : TerrainCellKind.Floor);
                s.Hero.Teleport(new Vector3(12.5f, 0f, 8f));
                s.Press(0f, -1f);
                s.Run(0.6f, t => { if (struck || t < 40) Hold(s, 0f, -1f); if (struck && t == 40) s.World.ApplyHit(null, s.Hero, new HitInfo { AttackerId = -1, Damage = 1f, Direction = Vector3.right }); });
                Assert.AreNotEqual(PlayerLifeState.Alive, s.Hero.State, "struck: " + struck);
                Assert.AreEqual(0, s.World.Jets.Count);
            }
            foreach (var card in new[] { Salve, Fourche })
            {
                var s = new Scene("SPELL_JET", card);
                s.Press(0f, -1f);
                s.Run(1f, t => Hold(s, t < 30 ? 0f : -1f, t < 30 ? -1f : 0f));
                Assert.Greater(s.Hero.Position.x, 3f, "it turned");
                s.Run(1f);
                NothingAtTheFeet(s);
            }
        }
    }
}
