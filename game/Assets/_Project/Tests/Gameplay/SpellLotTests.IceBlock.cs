using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed partial class SpellLotTests
    {
        // ---- Glaçon ----

        [Test]
        public void IceBlock_IsUntouchableButPushed_AndBurstsOnSecondPressOnlyAfterFourTenths()
        {
            var s = new Scene("SPELL_ICE_BLOCK");
            var near = s.Dummy(0f, 2f);
            var far = s.Dummy(0f, 6f);
            s.Press();
            s.Run(0.1f);
            Assert.IsTrue(s.Hero.IceBlock);
            var hit = new HitInfo { AttackerId = near.Id, Damage = 30f, Knockback = 8f, Direction = Vector3.right };
            Assert.IsFalse(s.Hero.ReceiveHit(in hit), "untouchable");
            Assert.AreEqual(Full, s.Hero.Health);
            Assert.Greater(s.Hero.KnockbackVelocity.x, 0.1f, "but pushed");
            s.Press();
            s.Run(0.1f);
            Assert.IsTrue(s.Hero.IceBlock, "a press before 0.4 s does not burst it");
            s.Run(0.3f);
            s.Press();
            s.Run(0.1f);
            Assert.IsFalse(s.Hero.IceBlock);
            Assert.AreEqual(8f, s.Blows(near), 0.01f, "burst of 8 inside 3 m");
            Assert.AreEqual(Full, far.Health);
        }

        [Test]
        public void IceBlock_BurstsByItselfAfterItsTime_AndHealsNothingOnDeath()
        {
            var s = new Scene("SPELL_ICE_BLOCK");
            var near = s.Dummy(1f, 1f);
            s.Press();
            s.Run(1.2f);
            Assert.IsFalse(s.Hero.IceBlock);
            Assert.AreEqual(1, s.World.Players.Count - 1);
            Assert.AreEqual(8f, s.Blows(near), 0.01f);
            Assert.AreEqual(0, s.World.IceBlocks.Count);
        }
    }
}
