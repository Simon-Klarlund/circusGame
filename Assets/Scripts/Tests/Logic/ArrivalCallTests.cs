using CircusGame.Travel;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class ArrivalCallTests
    {
        [Test]
        public void Call_RingsOnlyOnceTheDriveReachesTheRingPoint()
        {
            var call = new ArrivalCall();
            call.Tick(false, 1f, 1f);
            Assert.IsFalse(call.IsActive);
            call.Tick(true, ArrivalCall.RingAtProgress, 0f);
            Assert.IsTrue(call.IsRinging);
            Assert.IsNull(call.CurrentLine);
        }

        [Test]
        public void Call_PlaysEveryLineThenFinishesOnce()
        {
            var call = new ArrivalCall();
            call.Tick(true, 0.5f, 0f);
            call.Tick(true, 0.5f, ArrivalCall.RingSeconds + 0.1f);
            Assert.IsNotNull(call.CurrentLine);
            call.Tick(true, 0.6f, ArrivalCall.LineSeconds * ArrivalCall.LineCount);
            Assert.IsTrue(call.IsFinished);
            Assert.IsFalse(call.IsActive);
            call.Tick(true, 0.9f, 1f);
            Assert.IsFalse(call.IsActive, "does not ring a second time");
        }

        [Test]
        public void Call_ResetsWhenTheDriveEnds()
        {
            var call = new ArrivalCall();
            call.Tick(true, 0.5f, 0f);
            call.Tick(false, 1f, 1f);
            Assert.IsFalse(call.IsActive);
            Assert.IsFalse(call.IsFinished);
        }

        [Test]
        public void Call_TracksLineIndexAndProgress()
        {
            var call = new ArrivalCall();
            Assert.AreEqual(-1f, call.SecondsIn);
            call.Tick(true, 0.5f, 0f);
            Assert.AreEqual(-1, call.LineIndex, "ringing");
            call.Tick(true, 0.5f, ArrivalCall.RingSeconds + ArrivalCall.LineSeconds * 0.5f);
            Assert.AreEqual(0, call.LineIndex);
            Assert.AreEqual(0.5f, call.LineProgress01, 1e-3f);
            call.Tick(true, 0.5f, ArrivalCall.LineSeconds);
            Assert.AreEqual(1, call.LineIndex);
            Assert.AreEqual(ArrivalCall.Portrait, "UncleViorel");
        }

        [Test]
        public void ArrivalDrive_IsShort()
        {
            // The drive through town (#496) is short, but at the truck's 11 m/s top speed it still outlasts Viorel's call.
            Assert.That(RoadTripTuning.ArriveRoadMeters / 11f, Is.InRange(ArrivalCall.RingSeconds + ArrivalCall.LineCount * ArrivalCall.LineSeconds, 90f));
        }
    }
}
