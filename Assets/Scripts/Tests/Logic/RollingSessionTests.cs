using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class RollingSessionTests
    {
        const float k_Frame = 0.02f;

        static RollingSession SprinkledTo(float amount)
        {
            var session = new RollingSession();
            session.LayPaper();
            var seconds = amount / RollingSession.SprinkleRate;
            for (var t = 0f; t < seconds - 0.0001f; t += k_Frame)
            {
                session.Sprinkle(true, k_Frame);
            }

            session.Sprinkle(false, k_Frame);
            return session;
        }

        static void RollAt(RollingSession session, float speed)
        {
            for (var i = 0; i < 10000 && session.Step == RollingStep.Roll; i++)
            {
                session.Roll(speed, k_Frame);
            }
        }

        [Test]
        public void ACalmRollGoesThroughAllSteps()
        {
            var session = SprinkledTo(0.6f);
            Assert.AreEqual(RollingStep.Roll, session.Step);
            Assert.AreEqual(0.6f, session.Amount, 0.02f);

            RollAt(session, 1.5f);
            Assert.AreEqual(RollingStep.Lick, session.Step);
            Assert.AreEqual(1f, session.Tempo, 0.001f);

            session.Lick();
            Assert.IsTrue(session.IsDone);
            Assert.AreEqual(RollFailure.None, session.Failure);
        }

        [Test]
        public void RollingTooFastTearsThePaper()
        {
            var session = SprinkledTo(0.5f);

            RollAt(session, RollingSession.TearSpeed + 1f);

            Assert.IsTrue(session.IsDone);
            Assert.AreEqual(RollFailure.Torn, session.Failure);
        }

        [Test]
        public void SlowRollingCountsAgainstTheTempo()
        {
            var session = SprinkledTo(0.5f);

            RollAt(session, RollingSession.CalmSpeedMin * 0.5f);

            Assert.AreEqual(RollingStep.Lick, session.Step);
            Assert.AreEqual(0f, session.Tempo, 0.001f);
        }

        [Test]
        public void TooMuchTobaccoCantBeClosed()
        {
            var session = SprinkledTo(0.95f);
            RollAt(session, 1.5f);

            session.Lick();

            Assert.AreEqual(RollFailure.Overfilled, session.Failure);
        }

        [Test]
        public void StepsCantBeSkipped()
        {
            var session = new RollingSession();
            session.Sprinkle(true, 1f);
            session.Roll(1.5f, 1f);
            session.Lick();

            Assert.AreEqual(RollingStep.Paper, session.Step);
            Assert.AreEqual(0f, session.Amount);

            // Letting go before anything was sprinkled does not move on.
            session.LayPaper();
            session.Sprinkle(false, k_Frame);
            Assert.AreEqual(RollingStep.Sprinkle, session.Step);
        }

        [Test]
        public void CancelEndsTheRoll()
        {
            var session = SprinkledTo(0.5f);
            session.Cancel();

            Assert.IsTrue(session.IsDone);
            Assert.AreEqual(RollFailure.Cancelled, session.Failure);
        }
    }
}
