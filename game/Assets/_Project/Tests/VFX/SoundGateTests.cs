using CanapRena.Gameplay;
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

        // 20 ms steps seen at 60 images per second: when the sound starts, from the press.
        static float WhooshAt(string weapon, out bool lifted)
        {
            float startup = Weapon(weapon).startup;
            var cue = new StrikeCue();
            lifted = false;
            for (float now = 0f; now < 1f; now += 1f / 60f)
            {
                float time = (int)(now / 0.02f + 0.001f) * 0.02f;
                var order = cue.Step(7, time < startup - 1e-4f ? PlayerAction.StrikeStartup : PlayerAction.StrikeActive, time, startup, false, out float delay);
                if (order == StrikeCue.Order.Lift) { lifted = true; Assert.AreEqual(0f, now, "the lift starts with the press"); }
                if (order == StrikeCue.Order.Whoosh) return now + delay;
            }
            return -1f;
        }

        static WeaponDefinition Weapon(string id) => UnityEngine.Resources.Load<WeaponDefinition>("Kit/Weapons/" + id);

        [Test]
        public void HeavySword_LiftsAtThePress_AndItsWhooshPeaksWithTheDamage()
        {
            float start = WhooshAt("WEAPON_HEAVY", out bool lifted);
            Assert.IsTrue(lifted);
            Assert.AreEqual(Weapon("WEAPON_HEAVY").startup, start + StrikeCue.SlowPeak, 0.02f);
        }

        [Test]
        public void Dagger_SoundsAtOnce()
        {
            float start = WhooshAt("WEAPON_DAGGER", out bool lifted);
            Assert.IsFalse(lifted);
            Assert.AreEqual(0f, start, 1e-3f);
            Assert.AreEqual(Weapon("WEAPON_DAGGER").startup, start + StrikeCue.FastPeak, 1e-3f);
        }

        [Test]
        public void ADashInThePreparation_SilencesIt_AndABowRingsWhenTheArrowLeaves()
        {
            var cue = new StrikeCue();
            Assert.AreEqual(StrikeCue.Order.None, cue.Step(1, PlayerAction.StrikeStartup, 0f, 0.14f, false, out _), "spear: not yet");
            Assert.AreEqual(StrikeCue.Order.Whoosh, cue.Step(1, PlayerAction.StrikeStartup, 0.04f, 0.14f, false, out _));
            Assert.AreEqual(StrikeCue.Order.Cancel, cue.Step(1, PlayerAction.Dash, 0f, 0.14f, false, out _));
            Assert.AreEqual(StrikeCue.Order.None, cue.Step(1, PlayerAction.None, 0f, 0.14f, false, out _), "once");

            for (int i = 0; i < 50; i++) Assert.AreEqual(StrikeCue.Order.None, cue.Step(2, PlayerAction.StrikeStartup, 0.08f, 0.1f, true, out _), "drawing the bow is silent");
            Assert.AreEqual(StrikeCue.Order.Shot, cue.Step(2, PlayerAction.StrikeActive, 0.1f, 0.1f, true, out _));
            Assert.AreEqual(StrikeCue.Order.None, cue.Step(2, PlayerAction.StrikeRecovery, 0.16f, 0.1f, true, out _));
            Assert.AreEqual(StrikeCue.Order.None, cue.Step(3, PlayerAction.StrikeStartup, 0.08f, 0.1f, true, out _));
            Assert.AreEqual(StrikeCue.Order.None, cue.Step(3, PlayerAction.Dash, 0f, 0.1f, true, out _), "no arrow, no sound");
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
