using System;
using CircusGame.Networking;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class PlayerSlotsTests
    {
        [Test]
        public void HostGetsSlotZeroAndClientsFillUpInOrder()
        {
            var slots = new PlayerSlots(4);

            Assert.IsTrue(slots.TryAssign(0, out var host));
            Assert.IsTrue(slots.TryAssign(5, out var second));
            Assert.IsTrue(slots.TryAssign(9, out var third));

            Assert.AreEqual(0, host);
            Assert.AreEqual(1, second);
            Assert.AreEqual(2, third);
            Assert.AreEqual(3, slots.Count);
        }

        [Test]
        public void RejectsPlayersWhenFull()
        {
            var slots = new PlayerSlots(2);
            slots.TryAssign(0, out _);
            slots.TryAssign(1, out _);

            Assert.IsTrue(slots.IsFull);
            Assert.IsFalse(slots.TryAssign(2, out var slot));
            Assert.AreEqual(-1, slot);
        }

        [Test]
        public void AssigningTheSameClientTwiceKeepsItsSlot()
        {
            var slots = new PlayerSlots(4);
            slots.TryAssign(7, out var first);
            slots.TryAssign(7, out var again);

            Assert.AreEqual(first, again);
            Assert.AreEqual(1, slots.Count);
        }

        [Test]
        public void ReleasedSlotIsReusedByTheNextPlayer()
        {
            var slots = new PlayerSlots(4);
            slots.TryAssign(0, out _);
            slots.TryAssign(1, out _);
            slots.TryAssign(2, out _);

            Assert.IsTrue(slots.Release(1));
            Assert.IsFalse(slots.TryGetSlot(1, out _));
            Assert.IsTrue(slots.TryAssign(3, out var reused));
            Assert.AreEqual(1, reused);
        }

        [Test]
        public void ReleaseOfUnknownClientReturnsFalse()
        {
            Assert.IsFalse(new PlayerSlots(4).Release(42));
        }

        [Test]
        public void ClearEmptiesEverySlot()
        {
            var slots = new PlayerSlots(4);
            slots.TryAssign(0, out _);
            slots.TryAssign(1, out _);

            slots.Clear();

            Assert.AreEqual(0, slots.Count);
            Assert.IsTrue(slots.TryAssign(8, out var slot));
            Assert.AreEqual(0, slot);
        }

        [Test]
        public void CapacityMustBePositive()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerSlots(0));
        }
    }
}
