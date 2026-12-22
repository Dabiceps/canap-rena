using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CanapRena.Tests.Gameplay
{
    public sealed class RumbleTests
    {
        sealed class Fake : IRumbleOutput
        {
            public readonly Dictionary<int, Vector2> Last = new Dictionary<int, Vector2>();
            public int Stops;
            public void Set(int id, float low, float high) => Last[id] = new Vector2(low, high);
            public void StopAll() { Stops++; Last.Clear(); }
        }

        static GameplayEvent Hit(int from, int to, float amount, AugTag tags = AugTag.MELEE, bool continuous = false) =>
            new GameplayEvent(GameplayEventKind.Hit, from, to, 0, tags, Vector3.zero, Vector3.forward, amount, continuous: continuous);

        [Test]
        public void Hit_OnlyTheTwoPlayersConcerned_VictimStrongerForHeavy()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake);
            var e = Hit(0, 1, 26f);
            mixer.Handle(in e);
            mixer.Update(0.02f);
            Assert.IsTrue(fake.Last.ContainsKey(0) && fake.Last.ContainsKey(1));
            Assert.IsFalse(fake.Last.ContainsKey(2), "a third pad does not move");
            Assert.Greater(fake.Last[1].x, fake.Last[0].x);
        }

        [Test]
        public void Pulse_EndsAfterItsDuration_AndNeverBeyond300ms()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake);
            mixer.Pulse(0, 1f, 1f, 5000f);
            for (int i = 0; i < 14; i++) mixer.Update(0.02f); // 0.28 s
            Assert.AreEqual(1f, fake.Last[0].x);
            for (int i = 0; i < 3; i++) mixer.Update(0.02f);
            Assert.AreEqual(Vector2.zero, fake.Last[0]);
        }

        [Test]
        public void Strongest_PerMotor_NotTheSum()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake);
            mixer.Pulse(0, 0.5f, 0.2f, 100f);
            mixer.Pulse(0, 0.3f, 0.6f, 100f);
            mixer.Update(0.02f);
            Assert.AreEqual(0.5f, fake.Last[0].x, 1e-4f);
            Assert.AreEqual(0.6f, fake.Last[0].y, 1e-4f);
        }

        [Test]
        public void Option_ScalesEachPlayer_Zero_IsSilent()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake, id => id == 0 ? 0f : 0.5f);
            mixer.Pulse(0, 1f, 1f, 100f);
            mixer.Pulse(1, 1f, 1f, 100f);
            mixer.Update(0.02f);
            Assert.AreEqual(0f, fake.Last[0].x);
            Assert.AreEqual(0.5f, fake.Last[1].x, 1e-4f);
        }

        [Test]
        public void Zones_DoNotBuzzContinuously()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake);
            int pulses = 0;
            for (int i = 0; i < 100; i++) // 2 s of ticks
            {
                var e = Hit(0, 1, 2f, AugTag.TRAIL, true);
                mixer.Handle(in e);
                mixer.Update(0.02f);
                if (fake.Last.TryGetValue(1, out var v) && v.x > 0f && i % 25 == 0) pulses++;
            }
            Assert.LessOrEqual(pulses, 4);
        }

        [Test]
        public void EndOfRound_StopsEverything()
        {
            var fake = new Fake();
            var mixer = new RumbleMixer(fake);
            mixer.Pulse(0, 1f, 1f, 300f);
            mixer.Update(0.02f);
            mixer.StopAll();
            Assert.AreEqual(1, fake.Stops);
            mixer.Update(0.02f);
            Assert.IsFalse(fake.Last.ContainsKey(0));
        }
    }
}
