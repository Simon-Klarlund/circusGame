using CircusGame.Hire;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class StefanHireTests
    {
        [Test]
        public void WithoutTheSceneEverythingIsOpen()
        {
            var hire = new StefanHire();
            Assert.AreEqual(HirePhase.Off, hire.Phase);
            Assert.IsTrue(hire.PhonesUnlocked);
            Assert.IsFalse(hire.IsActive);
            Assert.IsFalse(hire.Tick(100f));
        }

        [Test]
        public void PhonesStayLockedUntilTheHandoutIsDone()
        {
            var hire = new StefanHire();
            hire.Start();
            Assert.IsFalse(hire.PhonesUnlocked);
            Assert.IsFalse(hire.StefanVisible);
            Assert.IsFalse(hire.TryHire(), "she is not there yet");

            Assert.IsTrue(hire.Begin());
            Assert.IsFalse(hire.Begin());
            Assert.IsTrue(hire.StefanVisible);
            Assert.IsFalse(hire.PhonesUnlocked);

            Assert.IsTrue(hire.Tick(HireTuning.WalkSeconds));
            Assert.AreEqual(HirePhase.Waiting, hire.Phase);
            Assert.IsTrue(hire.CanBeHired);

            Assert.IsTrue(hire.TryHire());
            Assert.IsFalse(hire.TryHire());
            Assert.IsTrue(hire.IsHired);
            Assert.IsFalse(hire.PhonesUnlocked, "the phones come with the handout");

            Assert.IsTrue(hire.Tick(HireTuning.HandoutSeconds));
            Assert.AreEqual(HirePhase.Done, hire.Phase);
            Assert.IsTrue(hire.PhonesUnlocked);
        }

        [Test]
        public void WalkProgressRunsFromZeroToOne()
        {
            var hire = new StefanHire();
            hire.Start();
            Assert.AreEqual(0f, hire.WalkProgress01);
            hire.Begin();
            hire.Tick(HireTuning.WalkSeconds * 0.5f);
            Assert.AreEqual(0.5f, hire.WalkProgress01, 1e-4f);
        }

        [Test]
        public void ClientCopyMatchesHost()
        {
            var host = new StefanHire();
            host.Start();
            host.Begin();
            host.Tick(3f);
            var client = new StefanHire();
            client.SetState(host.Phase, host.PhaseSeconds);
            Assert.AreEqual(HirePhase.Walking, client.Phase);
            Assert.AreEqual(host.WalkProgress01, client.WalkProgress01, 1e-5f);
        }

        [Test]
        public void ResetOpensEverythingAgain()
        {
            var hire = new StefanHire();
            hire.Start();
            hire.Reset();
            Assert.IsTrue(hire.PhonesUnlocked);
            Assert.AreEqual(HirePhase.Off, hire.Phase);
        }

        [Test]
        public void EveryActivePhaseHasAnObjective()
        {
            Assert.AreEqual("Park the truck in the marked field", HireTexts.Objective(HirePhase.Pending));
            Assert.IsNotNull(HireTexts.Objective(HirePhase.Walking));
            Assert.IsNotNull(HireTexts.Objective(HirePhase.Waiting));
            Assert.IsNotNull(HireTexts.Objective(HirePhase.Handout));
        }
    }
}
