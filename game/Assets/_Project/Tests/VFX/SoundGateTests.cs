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

        [Test]
        public void CueMix_FourPlayersChoosingTogether_DoNotStack()
        {
            var mix = new CueMix(3);
            Assert.AreEqual(1f, mix.Volume(0, 1f), 1e-4f);
            Assert.AreEqual(0f, mix.Volume(0, 1.02f), "same sound, same moment: once");
            float second = mix.Volume(1, 1.05f), third = mix.Volume(2, 1.1f);
            Assert.Less(second, 1f);
            Assert.Less(third, second, "each one makes room for the others");
            Assert.AreEqual(1f, mix.Volume(0, 2f), 1e-4f, "alone again: full volume");
        }
    }
}
