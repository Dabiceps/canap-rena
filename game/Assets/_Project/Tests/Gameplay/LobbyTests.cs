using CanapRena.Match.Lobby;
using NUnit.Framework;

namespace CanapRena.Tests.Gameplay
{
    public sealed class LobbyTests
    {
        const int Kb = LobbyRoster.KeyboardDevice;

        [Test]
        public void Join_AssignsSlotsInOrder()
        {
            var r = new LobbyRoster();
            Assert.IsTrue(r.TryJoin(Kb, out int a));
            Assert.IsTrue(r.TryJoin(12, out int b));
            Assert.AreEqual(0, a);
            Assert.AreEqual(1, b);
            Assert.AreEqual(2, r.Count);
            Assert.AreEqual(12, r.DeviceAt(1));
            Assert.AreEqual(LobbyRoster.NoDevice, r.DeviceAt(2));
        }

        [Test]
        public void Join_Twice_IsIgnored()
        {
            var r = new LobbyRoster();
            r.TryJoin(7, out _);
            Assert.IsFalse(r.TryJoin(7, out int slot));
            Assert.AreEqual(0, slot);
            Assert.AreEqual(1, r.Count);
        }

        [Test]
        public void FourMax_FifthIsRefused()
        {
            var r = new LobbyRoster();
            for (int d = 1; d <= 4; d++) Assert.IsTrue(r.TryJoin(d, out _));
            Assert.IsTrue(r.IsFull);
            Assert.IsFalse(r.TryJoin(99, out int slot));
            Assert.AreEqual(-1, slot);
            Assert.AreEqual(4, r.Count);
            Assert.IsFalse(r.IsJoined(99));
        }

        [Test]
        public void CanStart_FromTwoPlayers()
        {
            var r = new LobbyRoster();
            Assert.IsFalse(r.CanStart);
            r.TryJoin(Kb, out _);
            Assert.IsFalse(r.CanStart);
            r.TryJoin(3, out _);
            Assert.IsTrue(r.CanStart);
        }

        [Test]
        public void Leave_CompactsSlotsAndCanStartDrops()
        {
            var r = new LobbyRoster();
            r.TryJoin(Kb, out _);
            r.TryJoin(5, out _);
            r.TryJoin(6, out _);
            Assert.IsTrue(r.Leave(5));
            Assert.AreEqual(2, r.Count);
            Assert.AreEqual(Kb, r.DeviceAt(0));
            Assert.AreEqual(6, r.DeviceAt(1));
            Assert.AreEqual(1, r.SlotOf(6));
            Assert.IsFalse(r.IsSlotJoined(2));
            Assert.IsTrue(r.Leave(6));
            Assert.IsFalse(r.CanStart);
            Assert.IsFalse(r.Leave(6));
        }

        [Test]
        public void Leave_ThenRejoin_TakesFirstFreeSlot()
        {
            var r = new LobbyRoster();
            r.TryJoin(1, out _);
            r.TryJoin(2, out _);
            r.Leave(1);
            Assert.IsTrue(r.TryJoin(1, out int slot));
            Assert.AreEqual(1, slot);
        }

        [Test]
        public void DraftFocus_MoveClampsAndStartsOnFirstCard()
        {
            Assert.AreEqual(1, DraftFocusNav.Move(0, 1, 3));
            Assert.AreEqual(2, DraftFocusNav.Move(2, 1, 3));
            Assert.AreEqual(0, DraftFocusNav.Move(0, -1, 3));
            Assert.AreEqual(0, DraftFocusNav.Move(-1, 0, 3));
            Assert.AreEqual(-1, DraftFocusNav.Move(0, 1, 0));
        }

        [Test]
        public void StickStep_FiresOncePerPush()
        {
            bool latched = false;
            Assert.AreEqual(0, DraftFocusNav.StickStep(0.4f, ref latched));
            Assert.AreEqual(1, DraftFocusNav.StickStep(0.9f, ref latched));
            Assert.AreEqual(0, DraftFocusNav.StickStep(0.9f, ref latched));
            Assert.AreEqual(0, DraftFocusNav.StickStep(0.4f, ref latched)); // still latched above Release
            Assert.AreEqual(0, DraftFocusNav.StickStep(0.1f, ref latched)); // released
            Assert.AreEqual(-1, DraftFocusNav.StickStep(-0.8f, ref latched));
        }
    }
}
