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
        public void HoldersAreNotCountedTwice()
        {
            var pegs = new PegHammering();
            var active = new List<ulong>();
            pegs.Hit(1UL, 0f, 5.0);
            pegs.Hit(2UL, 0f, 5.0);
            pegs.ActiveClients(5.2, new HashSet<ulong> { 1UL }, active);
            Assert.AreEqual(new[] { 2UL }, active);
        }
    }
}
