using CircusGame.Coupling;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class ReputationModelTests
    {
        static readonly CouplingTuning s_Tuning = new CouplingTuning();

        [Test]
        public void StartsAtOneStar()
        {
            var reputation = new ReputationModel(s_Tuning);
            Assert.AreEqual(1.0, reputation.Reputation, 1e-9);
            Assert.AreEqual(1, reputation.Stars);
        }

        [Test]
        public void IsTheAverageOfTheLastThreeShows()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.RecordShow(3);
            Assert.AreEqual(3.0, reputation.Reputation, 1e-9);
            reputation.RecordShow(5);
            Assert.AreEqual(4.0, reputation.Reputation, 1e-9);
            reputation.RecordShow(1);
            Assert.AreEqual(3.0, reputation.Reputation, 1e-9);

            // The first show (3) drops out of the window.
            reputation.RecordShow(5);
            Assert.AreEqual(11.0 / 3.0, reputation.Reputation, 1e-9);
            CollectionAssert.AreEqual(new[] { 5, 1, 5 }, reputation.RecentStars);
        }

        [Test]
        public void GoodShowsRaiseItAndBadShowsLowerIt()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.RecordShow(5);
            reputation.RecordShow(5);
            var high = reputation.Reputation;
            reputation.RecordShow(1);
            Assert.Less(reputation.Reputation, high);
        }

        [Test]
        public void ADayWithoutAShowDropsHalfAStar()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.RecordShow(4);
            reputation.DayWithoutShow();
            Assert.AreEqual(3.5, reputation.Reputation, 1e-9);
        }

        [Test]
        public void NeverBelowOne()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.DayWithoutShow();
            reputation.DayWithoutShow();
            Assert.AreEqual(1.0, reputation.Reputation, 1e-9);
            reputation.RecordShow(0);
            Assert.AreEqual(1.0, reputation.Reputation, 1e-9);
        }

        [Test]
        public void NeverAboveFive()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.RecordShow(9);
            Assert.AreEqual(5.0, reputation.Reputation, 1e-9);
            Assert.AreEqual(5.0, reputation.ForNextShow(true), 1e-9);
        }

        [Test]
        public void PostersAddAStarToTheNextShow()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.RecordShow(2);
            Assert.AreEqual(3.0, reputation.ForNextShow(true), 1e-9);
            Assert.AreEqual(2.0, reputation.ForNextShow(false), 1e-9);

            // The posters don't change the reputation itself.
            Assert.AreEqual(2.0, reputation.Reputation, 1e-9);
        }

        [Test]
        public void HighReputationWarmsUpTheStartHype()
        {
            Assert.AreEqual(30f, ReputationModel.StartHype(1.0, s_Tuning), 1e-4f);
            Assert.AreEqual(34f, ReputationModel.StartHype(3.0, s_Tuning), 1e-4f);
            Assert.AreEqual(38f, ReputationModel.StartHype(5.0, s_Tuning), 1e-4f);
            Assert.AreEqual(38f, ReputationModel.StartHype(7.0, s_Tuning), 1e-4f);
        }

        [Test]
        public void RestoreCopiesTheServersValue()
        {
            var reputation = new ReputationModel(s_Tuning);
            reputation.Restore(3.7);
            Assert.AreEqual(3.7, reputation.Reputation, 1e-9);
            Assert.AreEqual(4, reputation.Stars);
        }
    }
}
