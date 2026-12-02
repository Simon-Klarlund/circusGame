using CircusGame.Coupling;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TicketSalesTests
    {
        static readonly CouplingTuning s_Tuning = new CouplingTuning();

        [Test]
        public void StarterTentHas24Seats()
        {
            Assert.AreEqual(24, TicketSales.Seats(0, s_Tuning));
        }

        [Test]
        public void EachExtraBenchAddsSixSeats()
        {
            Assert.AreEqual(30, TicketSales.Seats(1, s_Tuning));
            Assert.AreEqual(36, TicketSales.Seats(2, s_Tuning));
        }

        [Test]
        public void FillGoesFrom40PercentAtOneStarTo100AtFive()
        {
            Assert.AreEqual(0.40, TicketSales.FillRate(1.0, s_Tuning), 1e-9);
            Assert.AreEqual(0.55, TicketSales.FillRate(2.0, s_Tuning), 1e-9);
            Assert.AreEqual(1.00, TicketSales.FillRate(5.0, s_Tuning), 1e-9);
        }

        [Test]
        public void FillStaysInsideOneToFiveStars()
        {
            Assert.AreEqual(0.40, TicketSales.FillRate(0.0, s_Tuning), 1e-9);
            Assert.AreEqual(1.00, TicketSales.FillRate(9.0, s_Tuning), 1e-9);
        }

        [Test]
        public void DocExampleTwoStarsSells130Lei()
        {
            // docs/milestone-4.md, section 4: 55 % of 24 seats = 13 people = 130 lei.
            Assert.AreEqual(13, TicketSales.Audience(24, 2.0, s_Tuning));
            Assert.AreEqual(130, TicketSales.Calculate(2.0, 0, s_Tuning));
        }

        [Test]
        public void FullTentAtFiveStars()
        {
            Assert.AreEqual(24, TicketSales.Audience(24, 5.0, s_Tuning));
            Assert.AreEqual(240, TicketSales.Calculate(5.0, 0, s_Tuning));
        }

        [Test]
        public void ExtraBenchesSellMoreTickets()
        {
            // 40 % of 24 = 9.6 → 9 people; 40 % of 36 = 14.4 → 14 people.
            Assert.AreEqual(90, TicketSales.Calculate(1.0, 0, s_Tuning));
            Assert.AreEqual(140, TicketSales.Calculate(1.0, 2, s_Tuning));
        }

        [Test]
        public void SalesFollowReputation()
        {
            var low = TicketSales.Calculate(1.0, 0, s_Tuning);
            var mid = TicketSales.Calculate(3.0, 0, s_Tuning);
            var high = TicketSales.Calculate(5.0, 0, s_Tuning);
            Assert.Less(low, mid);
            Assert.Less(mid, high);
        }

        [Test]
        public void ShowAudienceUsesThePreShowCrowdCappedBySeatsElseTheFill()
        {
            var seats = TicketSales.Seats(0, s_Tuning);
            var fill = TicketSales.Audience(seats, 1.0, 0.0, AudienceDifficulty.Normal, s_Tuning);

            Assert.AreEqual(5, TicketSales.ShowAudience(seats, 5, 1.0, 0.0, AudienceDifficulty.Normal, s_Tuning));
            Assert.AreEqual(seats, TicketSales.ShowAudience(seats, seats + 10, 1.0, 0.0, AudienceDifficulty.Normal, s_Tuning));
            Assert.AreEqual(0, TicketSales.ShowAudience(seats, 0, 1.0, 0.0, AudienceDifficulty.Normal, s_Tuning));
            Assert.AreEqual(fill, TicketSales.ShowAudience(seats, -1, 1.0, 0.0, AudienceDifficulty.Normal, s_Tuning));
        }
    }
}
