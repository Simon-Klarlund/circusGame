using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class InteractionMotionTests
    {
        [Test]
        public void PickupSettlesAtFullSizeInTheHand()
        {
            Assert.AreEqual(1f, InteractionMotion.PickupScale(InteractionMotion.PickupSeconds), 1e-4f);
            Assert.AreEqual(0f, InteractionMotion.PickupOffset(InteractionMotion.PickupSeconds), 1e-4f);
            Assert.AreEqual(InteractionMotion.PickupLift, InteractionMotion.PickupOffset(0f), 1e-4f);
        }

        [Test]
        public void PickupStartsSmallAndOvershoots()
        {
            Assert.Less(InteractionMotion.PickupScale(0f), 0.1f);
            Assert.Greater(InteractionMotion.PickupScale(InteractionMotion.PickupSeconds * 0.7f), 1f);
        }

        [Test]
        public void NodEndsAtRestAndSwingsBothWays()
        {
            Assert.AreEqual(0f, InteractionMotion.NodPitch(InteractionMotion.NodSeconds), 1e-4f);
            Assert.AreEqual(0f, InteractionMotion.NodHop(InteractionMotion.NodSeconds), 1e-4f);
            var down = false;
            for (var t = 0f; t < InteractionMotion.NodSeconds; t += 0.02f)
            {
                down |= InteractionMotion.NodPitch(t) > 1f;
            }

            Assert.IsTrue(down);
        }
    }
}
