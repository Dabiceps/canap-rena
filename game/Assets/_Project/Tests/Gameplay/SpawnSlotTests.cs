using System.Collections.Generic;
using CanapRena.Match;
using NUnit.Framework;

namespace CanapRena.Tests.Gameplay
{
    public sealed class SpawnSlotTests
    {
        static readonly int[] IlotSlots = { 0, 2 }; // IlotTest.unity

        [Test]
        public void TwoPlayers_KeepConfiguredSlots()
        {
            CollectionAssert.AreEqual(new[] { 0, 2 }, MatchHost.AssignSpawnSlots(2, IlotSlots));
        }

        [TestCase(3)]
        [TestCase(4)]
        public void ThreeAndFourPlayers_AllSlotsDifferent(int count)
        {
            var slots = MatchHost.AssignSpawnSlots(count, IlotSlots);
            Assert.AreEqual(count, new HashSet<int>(slots).Count, string.Join(",", slots));
            Assert.AreEqual(0, slots[0]);
            Assert.AreEqual(2, slots[1]);
        }

        [Test]
        public void NoSlotsDefined_UsesFirstFreeSlots()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, MatchHost.AssignSpawnSlots(4, new int[0]));
        }
    }
}
