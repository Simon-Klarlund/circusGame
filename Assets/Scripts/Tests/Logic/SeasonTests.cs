using System.Linq;
using CircusGame.Coupling;
using CircusGame.Progress;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>New seasons after the finale (#10, NS-1 to NS-7): harder audiences, what stays, and the trophies.</summary>
    public class SeasonTests
    {
        [Test]
        public void TheFirstSeasonHasTheNormalAudience()
        {
            var season = new Season();

            Assert.AreEqual(1, season.Number);
            Assert.IsTrue(season.Difficulty.IsNormal);
            Assert.AreEqual(AudienceDifficulty.Normal, Season.DifficultyFor(0, new SeasonTuning()));
        }

        [Test]
        public void EachSeasonIsHarderUpToTheCaps()
        {
            var tuning = new SeasonTuning();
            var two = Season.DifficultyFor(2, tuning);
            var three = Season.DifficultyFor(3, tuning);
            var many = Season.DifficultyFor(50, tuning);

            Assert.AreEqual(tuning.FillDropPerSeason, two.FillDrop, 1e-9);
            Assert.Greater(three.FillDrop, two.FillDrop);
            Assert.Greater(three.StartHypeDrop, two.StartHypeDrop);
            Assert.Greater(three.ExtraIdle, two.ExtraIdle);
            Assert.AreEqual(tuning.MaxFillDrop, many.FillDrop, 1e-9);
            Assert.AreEqual(tuning.MaxStartHypeDrop, many.StartHypeDrop, 1e-6);
            Assert.AreEqual(tuning.MaxExtraIdle, many.ExtraIdle, 1e-6);
        }

        [Test]
        public void ADefaultDifficultyChangesNothing()
        {
            var normal = default(AudienceDifficulty);

            Assert.AreEqual(0.7, normal.ApplyFill(0.7), 1e-9);
            Assert.AreEqual(30f, normal.ApplyStartHype(30f));
            Assert.AreEqual(1f, normal.ApplyIdlePerSecond(1f));
        }

        [Test]
        public void AHarderAudienceStartsColderAndGetsBoredFaster()
        {
            var hard = new AudienceDifficulty(0.2, 8f, 0.5f);

            Assert.AreEqual(22f, hard.ApplyStartHype(30f));
            Assert.AreEqual(0f, hard.ApplyStartHype(5f));
            Assert.AreEqual(1.5f, hard.ApplyIdlePerSecond(1f), 1e-6);
            Assert.AreEqual(0.8, hard.ApplyFill(1.0), 1e-9);
        }

        [Test]
        public void ARunStateInALaterSeasonSellsFewerTickets()
        {
            var tuning = new CouplingTuning();
            var normal = new RunState(tuning);
            var hard = new RunState(tuning);
            hard.SetDifficulty(Season.DifficultyFor(3, new SeasonTuning()));
            normal.StartDay(1);
            hard.StartDay(1);

            normal.TryRecordShow(3, true, 0, false);
            hard.TryRecordShow(3, true, 0, false);

            Assert.Less(hard.Audience, normal.Audience);
            Assert.Less(hard.TicketSalesLei, normal.TicketSalesLei);
            Assert.AreEqual(normal.Seats, hard.Seats);
        }

        [Test]
        public void TheNormalAudienceMatchesTheOldFormula()
        {
            var tuning = new CouplingTuning();
            for (var rep = 1.0; rep <= 5.0; rep += 0.5)
            {
                Assert.AreEqual(TicketSales.Audience(30, rep, 0.1, tuning),
                    TicketSales.Audience(30, rep, 0.1, AudienceDifficulty.Normal, tuning));
            }
        }

        [Test]
        public void ANewSeasonKeepsCosmeticsAndTrophiesButNotTheDebtOrMoney()
        {
            Assert.IsTrue(Season.Keeps(SeasonPart.Cosmetics));
            Assert.IsTrue(Season.Keeps(SeasonPart.TruckStyling));
            Assert.IsTrue(Season.Keeps(SeasonPart.CharacterLooks));
            Assert.IsTrue(Season.Keeps(SeasonPart.Trophies));
            Assert.IsFalse(Season.Keeps(SeasonPart.Debt));
            Assert.IsFalse(Season.Keeps(SeasonPart.Money));
            Assert.IsFalse(Season.Keeps(SeasonPart.CrewLevel));
            Assert.IsFalse(Season.Keeps(SeasonPart.Reputation));
        }

        [Test]
        public void TheNextSeasonOnlyStartsAfterTheFinale()
        {
            var season = new Season();

            Assert.IsFalse(season.TryStartNext());

            season.Finish(5, 0);
            Assert.IsTrue(season.TryStartNext());
            Assert.AreEqual(2, season.Number);
            Assert.IsFalse(season.IsFinished);
            Assert.IsFalse(season.TryStartNext());
        }

        [Test]
        public void FinishingASeasonGivesACupAndTheFirstTrophies()
        {
            var season = new Season();

            var earned = season.Finish(6, 0);

            Assert.AreEqual(1, season.FinishedSeasons);
            Assert.AreEqual(6, season.CareerShowsWon);
            CollectionAssert.AreEquivalent(new[] { Trophy.DebtFree, Trophy.FirstTry }, earned.ToArray());
            Assert.IsTrue(season.Trophies.Has(Trophy.DebtFree));
        }

        [Test]
        public void AFailedFinaleShowMissesFirstTry()
        {
            var season = new Season();

            var earned = season.Finish(6, 2);

            CollectionAssert.AreEquivalent(new[] { Trophy.DebtFree }, earned.ToArray());
            Assert.IsFalse(season.Trophies.Has(Trophy.FirstTry));
        }

        [Test]
        public void FinishingTwiceInOneSeasonCountsOnce()
        {
            var season = new Season();
            season.Finish(6, 0);

            var again = season.Finish(6, 0);

            Assert.IsEmpty(again);
            Assert.AreEqual(1, season.FinishedSeasons);
            Assert.AreEqual(6, season.CareerShowsWon);
        }

        [Test]
        public void TrophiesStayAcrossSeasonsAndMoreAreEarnedLater()
        {
            var tuning = new SeasonTuning();
            var season = new Season(tuning);
            for (var i = 0; i < tuning.VeteranSeasons; i++)
            {
                season.Finish(6, 1);
                season.TryStartNext();
            }

            Assert.AreEqual(tuning.VeteranSeasons, season.FinishedSeasons);
            Assert.AreEqual(tuning.VeteranSeasons + 1, season.Number);
            Assert.IsTrue(season.Trophies.Has(Trophy.DebtFree));
            Assert.IsTrue(season.Trophies.Has(Trophy.HatTrick));
            Assert.IsTrue(season.Trophies.Has(Trophy.Veteran));
            Assert.IsTrue(season.Trophies.Has(Trophy.Headliner));
            Assert.IsFalse(season.Trophies.Has(Trophy.FirstTry));
            Assert.AreEqual(4, season.Trophies.Won);
        }

        [Test]
        public void ANewSessionStartsInSeasonOneWithTheShelf()
        {
            var season = new Season();
            season.Finish(30, 0);
            season.TryStartNext();

            season.StartSession();

            Assert.AreEqual(1, season.Number);
            Assert.IsFalse(season.IsFinished);
            Assert.AreEqual(1, season.FinishedSeasons);
            Assert.IsTrue(season.Trophies.Has(Trophy.Headliner));
        }

        [Test]
        public void ALoadedShelfDropsUnknownTrophiesAndClampsNumbers()
        {
            var season = new Season();

            season.LoadShelf(-3, -1, 0xFFFFFFFFu);

            Assert.AreEqual(0, season.FinishedSeasons);
            Assert.AreEqual(0, season.CareerShowsWon);
            Assert.AreEqual(TrophyCase.Count, season.Trophies.Won);
            Assert.AreEqual((1u << TrophyCase.Count) - 1u, season.Trophies.Mask);
        }

        [Test]
        public void SetStateCopiesTheHostAndRaisesChangedOnce()
        {
            var season = new Season();
            var changes = 0;
            season.Changed += () => changes++;

            season.SetState(3, true, 2, 14, 0b101);
            season.SetState(3, true, 2, 14, 0b101);

            Assert.AreEqual(1, changes);
            Assert.AreEqual(3, season.Number);
            Assert.IsTrue(season.IsFinished);
            Assert.IsTrue(season.Trophies.Has(Trophy.DebtFree));
            Assert.IsTrue(season.Trophies.Has(Trophy.HatTrick));
        }

        [Test]
        public void EveryTrophyHasANameAndDescription()
        {
            var tuning = new SeasonTuning();
            for (var i = 0; i < TrophyCase.Count; i++)
            {
                var trophy = (Trophy)i;
                Assert.IsNotEmpty(SeasonTexts.Name(trophy));
                Assert.IsNotEmpty(SeasonTexts.Description(trophy, tuning));
            }

            Assert.IsEmpty(SeasonTexts.Difficulty(1, AudienceDifficulty.Normal));
            StringAssert.Contains("Season 2", SeasonTexts.Difficulty(2, Season.DifficultyFor(2, tuning)));
        }
    }
}
