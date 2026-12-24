using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed partial class SpellLotTests
    {
        // ---- Miroir ----

        [Test]
        public void Mirror_ReturnsAShotToItsSender_AndBreaksWhenAPlayerWalksThrough()
        {
            var s = new Scene("SPELL_ICE_MIRROR");
            var enemy = s.Dummy(0f, 5f);
            enemy.Kit.SetSpell(0, Spell("SPELL_FIREBALL"));
            s.Press();
            s.Run(0.1f);
            Assert.AreEqual(1, s.World.Mirrors.Count);
            s.Next[1].Spell = true;
            s.Next[1].Aim = new Vector2(0f, -1f);
            s.Run(1.8f);
            Assert.AreEqual(Full, s.Hero.Health, "the plate took it");
            Assert.Greater(s.Blows(enemy), 0f, "and sent it back");
            Assert.Less(s.World.Mirrors.Count == 0 ? 0 : s.World.Mirrors[0].ShotsLeft, 4);

            s = new Scene("SPELL_ICE_MIRROR");
            var walker = s.Dummy(0f, 3.2f);
            s.Press();
            s.Run(0.1f);
            s.Run(1.2f, t => s.Next[1].Move = new Vector2(0f, -1f));
            Assert.AreEqual(0, s.World.Mirrors.Count, "walked through: broken");
        }

        // ---- Retour ----

        [Test]
        public void Recall_BringsTheCasterBackThroughPeople_AndOnlyWithinItsTime()
        {
            var s = new Scene("SPELL_RECALL");
            var between = s.Dummy(2f, 0f);
            s.Press();
            s.Run(0.1f);
            s.Hero.Teleport(new Vector3(4f, 0f, 0f));
            s.Run(0.6f);
            s.Press();
            s.Run(0.1f);
            Assert.Less(s.Hero.Position.x, 0.5f, "back on the spark");
            Assert.AreEqual(14f, s.Blows(between), 0.01f);
            Assert.AreEqual(Full, s.Hero.Health);
            Assert.AreEqual(0, s.World.Recalls.Count);

            s = new Scene("SPELL_RECALL");
            s.Press();
            s.Run(4.5f);
            Assert.AreEqual(0, s.World.Recalls.Count, "the spark is gone after 4 s");
        }
    }
}
