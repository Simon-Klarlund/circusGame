using System.Collections.Generic;
using CircusGame.Lot;
using NUnit.Framework;

namespace CircusGame.Tests.Logic
{
    public sealed class PegHammeringTests
    {
        [Test]
        public void OnTheBeatCountsAndHalfwayDoesNot()
        {
            Assert.IsTrue(PegHammering.OnBeat(0f));
            Assert.IsTrue(PegHammering.OnBeat(0.97f));
            Assert.IsTrue(PegHammering.OnBeat(0.03f));
            Assert.IsFalse(PegHammering.OnBeat(0.5f));
        }

        [Test]
        public void BeatPhaseWrapsEveryBeat()
        {
            Assert.AreEqual(0f, PegHammering.BeatPhase(0.0), 0.0001f);
            Assert.AreEqual(0.5f, PegHammering.BeatPhase(PegHammering.BeatSeconds * 3.5), 0.001f);
        }

        [Test]
        public void AGoodHitMakesAHammererActiveForAWhile()
        {
            var pegs = new PegHammering();
            var active = new List<ulong>();
            Assert.IsTrue(pegs.Hit(7UL, 0f, 10.0));
            pegs.ActiveClients(10.5, null, active);
            Assert.AreEqual(new[] { 7UL }, active);
            pegs.ActiveClients(10.0 + PegHammering.ActiveSeconds + 0.1, null, active);
            Assert.IsEmpty(active);
        }

        [Test]
        public void MashingAndMissesDoNothing()
        {
            var pegs = new PegHammering();
            Assert.IsFalse(pegs.Hit(7UL, 0.5f, 1.0));
            Assert.IsTrue(pegs.Hit(7UL, 0f, 1.0));
            Assert.IsFalse(pegs.Hit(7UL, 0f, 1.1));
            Assert.IsTrue(pegs.Hit(7UL, 0f, 1.0 + PegHammering.BeatSeconds));
        }

        [Test]
        public void AClaimFarFromTheHostsBeatIsAMiss()
        {
            var pegs = new PegHammering();
            // Host clock is half a beat off the claimed phase: a client can't just send 0.
            Assert.IsFalse(pegs.Hit(1UL, 0f, PegHammering.BeatSeconds * 4.5));
            // Small lag is fine.
            Assert.IsTrue(pegs.Hit(1UL, 0f, PegHammering.BeatSeconds * 4 + 0.1));
        }

        [Test]
        public void EachClientCountsOnceHoweverOftenItHits()
        {
            var pegs = new PegHammering();
            var active = new List<ulong>();
            for (var client = 1UL; client <= 4UL; client++)
            {
                pegs.Hit(client, 0f, 9.0 * PegHammering.BeatSeconds);
                pegs.Hit(client, 0f, 10.0 * PegHammering.BeatSeconds);
            }

            pegs.ActiveClients(10.0 * PegHammering.BeatSeconds + 0.1, active);
            Assert.AreEqual(4, active.Count);
        }

        [Test]
        public void FourHoldersAndFourHammerersRaiseNoFasterThanTheWorkerCap()
        {
            var lot = new LotSetup();
            Assert.AreEqual(lot.RaiseRate(lot.Tuning.MaxWorkers), lot.RaiseRate(4 + 4), 1e-6f);
            // Solo: one hit on the beat is worth exactly one helper share, nothing new.
            Assert.AreEqual((1f + lot.Tuning.HelperShare) / lot.Tuning.TentRaiseSeconds, lot.RaiseRate(1 + 1), 1e-6f);
        }
    }
}
