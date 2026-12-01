using CircusGame.Economy;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>
    /// Pacing guard rails for Braila (issue #84, ØK-1 to ØK-6 in the decision tree). If one of these fails after a
    /// number was tuned, either retune or update the targets here and in docs/economy.md together.
    /// </summary>
    public class BrailaEconomyTests
    {
        // A crew that plays well: successful shows, decent packs of the blend each customer wants, every customer served.
        static readonly EconomyDay s_GoodDay = new EconomyDay(75, 7, 70, true);

        // A crew that struggles: failed shows, poor packs of the wrong blends, only a few sold.
        static readonly EconomyDay s_StrugglingDay = new EconomyDay(45, 4, 40, false);

        [Test]
        public void LaunderCapFollowsM4_1()
        {
            Assert.AreEqual(400, BrailaEconomy.LaunderCap(200, true));
            Assert.AreEqual(200, BrailaEconomy.LaunderCap(200, false));
            Assert.AreEqual(0, BrailaEconomy.LaunderCap(0, true));
        }

        [Test]
        public void GoodCrewCanLaunderAllOfLastNightsMoney()
        {
            // ØK-4: with a good show the cap is no limit, so laundering is about choosing what to keep as cash.
            var tickets = EconomyProjection.SettledTicketsLei(s_GoodDay.ShowScore);
            var night = EconomyProjection.NightSales(s_GoodDay.PacksSold, s_GoodDay.PackQuality, s_GoodDay.RightBlends);

            Assert.GreaterOrEqual(BrailaEconomy.LaunderCap(tickets, true), night);
        }

        [Test]
        public void FirstShowPaysForPostersButNotTheTruck()
        {
            // HV-6: the first show plays at 1 star to a 40 % full tent, so day 1 buys the posters that fill tomorrow's
            // tent, not a ladder.
            var catalog = ShopCatalog.CreateBraila();
            var firstDay = EconomyProjection.CleanByDay(EconomyProjection.Repeat(new EconomyDay(67, 0, 50, true), 1), new ShowTuning())[0];
            catalog.TryGet(ShopCatalog.PostersId, out var posters);
            catalog.TryGet(ShopCatalog.TruckLevelTwoId, out var truck);

            Assert.GreaterOrEqual(firstDay, posters.Price, "Day 1 should buy something, so the shop matters from the start.");
            Assert.Less(firstDay, truck.Price);
        }

        [Test]
        public void GoodCrewDoesEverythingAndLeavesAroundTheTargetDay()
        {
            var catalog = ShopCatalog.CreateBraila();
            var clean = EconomyProjection.CleanByDay(EconomyProjection.Repeat(s_GoodDay, 20), new ShowTuning());
            var day = EconomyProjection.DayReached(clean, EconomyProjection.CleanForAllUpgradesAndLeaving(catalog));

            // About 4 hours (ØK-1): not before day 5, not after day 7.
            Assert.That(day, Is.InRange(BrailaEconomy.TargetDays - 1, BrailaEconomy.TargetDays + 1), $"day {day}");
        }

        [Test]
        public void GoodCrewCannotLeaveOnTheFirstTwoDays()
        {
            var catalog = ShopCatalog.CreateBraila();
            var clean = EconomyProjection.CleanByDay(EconomyProjection.Repeat(s_GoodDay, 20), new ShowTuning());

            Assert.Greater(EconomyProjection.DayReached(clean, EconomyProjection.CleanNeededToLeave(catalog)), 2);
        }

        [Test]
        public void StrugglingCrewStillLeavesButLater()
        {
            var catalog = ShopCatalog.CreateBraila();
            var good = EconomyProjection.CleanByDay(EconomyProjection.Repeat(s_GoodDay, 20), new ShowTuning());
            var poor = EconomyProjection.CleanByDay(EconomyProjection.Repeat(s_StrugglingDay, 20), new ShowTuning());
            var need = EconomyProjection.CleanNeededToLeave(catalog);

            var goodDay = EconomyProjection.DayReached(good, need);
            var poorDay = EconomyProjection.DayReached(poor, need);

            // ØK-6: failing is fun, never a dead end. Skipping every upgrade, a struggling crew still gets out in under 10 days.
            Assert.That(poorDay, Is.InRange(goodDay + 2, 10), $"good {goodDay}, poor {poorDay}");
        }

        [Test]
        public void NightPaysAboutAsMuchAsTheShow()
        {
            // K1: the show is what people see, the factory is what you earn. A good night should be worth at least
            // a good show's tickets, so the night isn't optional.
            var tickets = EconomyProjection.SettledTicketsLei(s_GoodDay.ShowScore);
            var night = EconomyProjection.NightSales(s_GoodDay.PacksSold, s_GoodDay.PackQuality, s_GoodDay.RightBlends);

            Assert.That(night, Is.InRange(tickets, tickets * 2));
        }

        [Test]
        public void NoShowMeansNoLaundering()
        {
            var days = new[] { new EconomyDay(75, 7, 70, true), new EconomyDay(-1, 0, 0, true) };
            var clean = EconomyProjection.CleanByDay(days, new ShowTuning());

            Assert.AreEqual(clean[0], clean[1]);
        }
    }
}
