using CircusGame.Lot;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TownPostersTests
    {
        [Test]
        public void WithoutANewGameThereAreNoPosters()
        {
            var posters = new TownPosters();
            Assert.AreEqual(0, posters.Left);
            Assert.IsFalse(posters.TryHang(0));
            Assert.AreEqual(0.0, posters.FillBonus);
        }

        [Test]
        public void EachPosterHangsOnceAndAddsToTheFill()
        {
            var tuning = new LotSetupTuning();
            var posters = new TownPosters(tuning);
            posters.HandOut();
            Assert.AreEqual(tuning.PostersPerGame, posters.Left);

            Assert.IsTrue(posters.TryHang(2));
            Assert.IsFalse(posters.TryHang(2), "a spot takes one poster");
            Assert.IsFalse(posters.TryHang(TownPosters.SpotCount), "no such spot");
            Assert.AreEqual(1, posters.Hung);
            Assert.AreEqual(tuning.PosterFillBonus, posters.FillBonus, 1e-9);
        }

        [Test]
        public void TheCrewRunsOutOfPosters()
        {
            var tuning = new LotSetupTuning();
            var posters = new TownPosters(tuning);
            posters.HandOut();
            for (var i = 0; i < tuning.PostersPerGame; i++)
            {
                Assert.IsTrue(posters.TryHang(i));
            }

            Assert.AreEqual(0, posters.Left);
            Assert.IsFalse(posters.TryHang(TownPosters.SpotCount - 1));
            Assert.AreEqual(tuning.PostersPerGame * tuning.PosterFillBonus, posters.FillBonus, 1e-9);
        }

        [Test]
        public void ClientStateIgnoresUnknownSpots()
        {
            var posters = new TownPosters();
            posters.SetState(-2, 0xFF);
            Assert.AreEqual(0, posters.Left);
            Assert.AreEqual(TownPosters.SpotCount, posters.Hung);
        }
    }
}
