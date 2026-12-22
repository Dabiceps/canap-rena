using CanapRena.Presentation;
using NUnit.Framework;

namespace CanapRena.Tests.VFX
{
    public sealed class SoundGateTests
    {
        [Test]
        public void TwoTargetsAt30ms_RingTwice()
        {
            var gate = new SoundGate(2, 4);
            Assert.IsTrue(gate.Allow(0, 1, 1.00f));
            Assert.IsTrue(gate.Allow(0, 2, 1.03f));
        }

        [Test]
        public void SameTargetTwiceWithin40ms_RingsOnce_ThenAgainAfter()
        {
            var gate = new SoundGate(2, 4);
            Assert.IsTrue(gate.Allow(0, 1, 1.00f));
            Assert.IsFalse(gate.Allow(0, 1, 1.03f));
            Assert.IsTrue(gate.Allow(0, 1, 1.05f));
        }

        [Test]
        public void TheWeaponAndTheBodyAreCountedApart()
        {
            var gate = new SoundGate(2, 4);
            Assert.IsTrue(gate.Allow(0, 1, 1f));
            Assert.IsTrue(gate.Allow(1, 1, 1f));
        }
    }
}
