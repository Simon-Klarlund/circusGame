using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class BrailaFarBackdropTests
    {
        [Test]
        public void EveryPieceStaysOutsideTheTownTheRiverAndTheRoad()
        {
            foreach (var site in All())
            {
                Assert.IsTrue(BrailaFarBackdrop.IsClear(site.X, site.Z, site.Radius), $"({site.X:F0}, {site.Z:F0}) r {site.Radius:F0}");
                Assert.IsFalse(BrailaTownLayout.IsWalkable(site.X, site.Z), $"({site.X:F0}, {site.Z:F0}) is inside the play area");
            }
        }

        [Test]
        public void TheTownItselfIsNotClear()
        {
            Assert.IsFalse(BrailaFarBackdrop.IsClear(70f, 70f, 1f));
            Assert.IsFalse(BrailaFarBackdrop.IsClear(-600f, 500f, 5f)); // the island
            Assert.IsFalse(BrailaFarBackdrop.IsClear(230f, 70f, 5f)); // the river
            Assert.IsFalse(BrailaFarBackdrop.IsClear(-1400f, 300f, 5f)); // the salt lake
            Assert.IsFalse(BrailaFarBackdrop.IsClear(-20f, -570f, 5f)); // the road in
        }

        [Test]
        public void EveryKindHasPieces()
        {
            Assert.That(BrailaFarBackdrop.Hills().Count, Is.GreaterThan(10));
            Assert.That(BrailaFarBackdrop.Poplars().Count, Is.GreaterThan(10));
            Assert.That(BrailaFarBackdrop.Rooftops().Count, Is.GreaterThan(10));
            Assert.That(BrailaFarBackdrop.FarBankHills().Count, Is.GreaterThan(5));
        }

        static System.Collections.Generic.IEnumerable<FarSite> All()
        {
            foreach (var site in BrailaFarBackdrop.Hills()) yield return site;
            foreach (var site in BrailaFarBackdrop.Poplars()) yield return site;
            foreach (var site in BrailaFarBackdrop.Rooftops()) yield return site;
        }
    }
}
