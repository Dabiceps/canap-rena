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

        [Test]
        public void MusicMix_FadesBetweenTheThemes_AndDipsUnderABlow()
        {
            var mix = new MusicMix();
            mix.Step(0.02f, false, false);
            Assert.AreEqual(1f, mix.Menu, 1e-3f, "the menu theme is there at once");
            Assert.AreEqual(0f, mix.Fight, 1e-3f);
            float lowest = 9f;
            for (float t = 0f; t < MusicMix.FadeTime + 0.1f; t += 0.02f) { mix.Step(0.02f, true, false); lowest = System.Math.Min(lowest, mix.Menu * mix.Menu + mix.Fight * mix.Fight); }
            Assert.Greater(lowest, 0.95f, "no hole during the fade");
            Assert.AreEqual(0f, mix.Menu, "the menu theme is out, it can stop");
            Assert.AreEqual(1f, mix.Fight, 1e-3f);
            mix.Blow();
            for (int i = 0; i < 4; i++) mix.Step(0.02f, true, false);
            Assert.AreEqual(MusicMix.Dip, mix.Fight, 1e-3f, "room for the blow");
            for (int i = 0; i < 50; i++) mix.Step(0.02f, true, false);
            Assert.AreEqual(1f, mix.Fight, 1e-3f, "and back");
            for (int i = 0; i < 100; i++) mix.Step(0.02f, true, true);
            Assert.AreEqual(MusicMix.Quiet, mix.Fight, 1e-3f, "softer while the players choose");
        }
    }
}
