using CircusGame.Coupling;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Reputation per town (#104, RY-1 to RY-4).</summary>
    public class TownReputationTests
    {
        static readonly CouplingTuning Tuning = new CouplingTuning();

        [Test]
        public void TheRunStartsInBrailaAtTheStartReputation()
        {
            var run = new RunState(Tuning);
            Assert.AreEqual(TourRoute.BrailaId, run.Towns.CurrentTownId);
            Assert.AreEqual(Tuning.StartReputation, run.Reputation);
            CollectionAssert.AreEqual(new[] { TourRoute.BrailaId }, run.Towns.Visited);
        }

        [Test]
        public void ShowsOnlyMoveTheTownTheCrewIsIn()
        {
            var run = new RunState(Tuning);
            run.StartDay(1);
            run.TryRecordShow(5, true, 0, false);
            Assert.AreEqual(5.0, run.Reputation);

            Assert.IsTrue(run.ArriveIn("bukarest"));
            Assert.AreEqual(3.0, run.Reputation, "word of mouth: half of the 4 stars above the start");
            run.StartDay(2);
            run.TryRecordShow(1, false, 0, false);
            Assert.AreEqual(1.0, run.Reputation);

            Assert.IsTrue(run.Towns.TryGet(TourRoute.BrailaId, out var braila));
            Assert.AreEqual(5.0, braila, "Braila keeps the name the crew left behind");
        }

        [TestCase(1.0, 1.0)]
        [TestCase(5.0, 3.0)]
        [TestCase(4.0, 2.5)]
        [TestCase(3.3, 2.2)]
        public void WordOfMouthCarriesHalfTheReputationAhead(double leaving, double expectedStart)
        {
            Assert.AreEqual(expectedStart, TownReputation.StartFor(leaving, Tuning), 1e-9);
        }

        [Test]
        public void WordOfMouthStaysInsideOneToFiveStars()
        {
            var tuning = new CouplingTuning { StartReputation = 2.0, WordOfMouthShare = 2.0 };
            Assert.AreEqual(tuning.MinReputation, TownReputation.StartFor(1.0, tuning));
            Assert.AreEqual(tuning.MaxReputation, TownReputation.StartFor(5.0, tuning));
        }

        [Test]
        public void ComingBackFindsTheOldReputation()
        {
            var towns = new TownReputation(Tuning);
            towns.Current.RecordShow(4);
            towns.ArriveIn("sofia");
            towns.Current.RecordShow(2);
            Assert.IsTrue(towns.ArriveIn(TourRoute.BrailaId));
            Assert.AreEqual(4.0, towns.Current.Reputation);
            CollectionAssert.AreEqual(new[] { TourRoute.BrailaId, "sofia" }, towns.Visited);
        }

        [Test]
        public void ArrivingInTheSameOrAnEmptyTownDoesNothing()
        {
            var towns = new TownReputation(Tuning);
            Assert.IsFalse(towns.ArriveIn(TourRoute.BrailaId));
            Assert.IsFalse(towns.ArriveIn(null));
            Assert.IsFalse(towns.ArriveIn(string.Empty));
            Assert.AreEqual(1, towns.Visited.Count);
            Assert.IsFalse(towns.TryGet("wien", out _));
        }

        [Test]
        public void DaysWithoutAShowOnlyCostTheCurrentTown()
        {
            var run = new RunState(Tuning);
            run.StartDay(1);
            run.TryRecordShow(5, true, 0, false);
            run.ArriveIn("bukarest");
            run.StartDay(3);
            Assert.IsTrue(run.Towns.TryGet(TourRoute.BrailaId, out var braila));
            Assert.AreEqual(5.0, braila);
            Assert.Less(run.Reputation, 3.0);
        }

        [Test]
        public void AClientCopiesEveryTownAndTheCurrentOne()
        {
            var client = new TownReputation(Tuning);
            Assert.IsTrue(client.Restore(TourRoute.BrailaId, 4.5, false));
            Assert.IsTrue(client.Restore("bukarest", 2.0, true));
            Assert.IsFalse(client.Restore(null, 3.0, true));
            Assert.AreEqual("bukarest", client.CurrentTownId);
            Assert.AreEqual(2.0, client.Current.Reputation);
            Assert.IsTrue(client.TryGet(TourRoute.BrailaId, out var braila));
            Assert.AreEqual(4.5, braila);
        }

        [Test]
        public void StarsForTheTourListRoundHalfUp()
        {
            Assert.AreEqual(3, ReputationModel.WholeStars(2.5));
            Assert.AreEqual(1, ReputationModel.WholeStars(1.0));
        }
    }
}
