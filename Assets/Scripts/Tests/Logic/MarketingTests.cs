using CircusGame.Coupling;
using CircusGame.Economy;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class MarketingTests
    {
        static readonly CouplingTuning s_Tuning = new CouplingTuning();

        static MarketingCampaign NewCampaign() => new MarketingCampaign(PromotionCatalog.CreateBraila());

        static SharedWallet Wallet(long clean, long dirty = 0) => new SharedWallet(new WalletBalance(dirty, clean));

        [Test]
        public void CatalogHasTwoPromotionsAndNoPosters()
        {
            var catalog = PromotionCatalog.CreateBraila();
            Assert.AreEqual(2, catalog.Items.Count);
            Assert.IsTrue(catalog.TryGet(PromotionCatalog.StreetCrierId, out _));
            Assert.IsTrue(catalog.TryGet(PromotionCatalog.RadioSpotId, out _));
            Assert.IsFalse(catalog.TryGet(ShopCatalog.PostersId, out _));
        }

        [Test]
        public void BookingPaysCleanMoneyAndBooksForToday()
        {
            var campaign = NewCampaign();
            var wallet = Wallet(100);
            Assert.AreEqual(MarketingResult.Booked, campaign.TryBook(PromotionCatalog.RadioSpotId, wallet, 2, ShowStartLock.Open));
            Assert.AreEqual(100 - MarketingTuning.RadioSpotPriceLei, wallet.Clean);
            Assert.AreEqual(2, campaign.TargetDay);
            Assert.AreEqual(MarketingTuning.RadioSpotFillBonus, campaign.FillBonusFor(2), 1e-9);
            Assert.AreEqual(0.0, campaign.FillBonusFor(3));
        }

        [Test]
        public void DirtyMoneyIsNotAccepted()
        {
            var campaign = NewCampaign();
            var wallet = Wallet(0, 1000);
            Assert.AreEqual(MarketingResult.NotEnoughCleanMoney, campaign.TryBook(PromotionCatalog.StreetCrierId, wallet, 1, ShowStartLock.Open));
            Assert.AreEqual(1000, wallet.Dirty);
            Assert.IsFalse(campaign.HasBooking);
        }

        [TestCase(ShowStartLock.AlreadyPlayed)]
        [TestCase(ShowStartLock.Night)]
        [TestCase(ShowStartLock.TooLate)]
        public void WhenNoShowCanStartTheBookingIsForTomorrow(ShowStartLock startLock)
        {
            var campaign = NewCampaign();
            campaign.TryBook(PromotionCatalog.StreetCrierId, Wallet(100), 3, startLock);
            Assert.AreEqual(4, campaign.TargetDay);
            Assert.AreEqual(0.0, campaign.FillBonusFor(3));
            Assert.AreEqual(MarketingTuning.StreetCrierFillBonus, campaign.FillBonusFor(4), 1e-9);
        }

        [Test]
        public void OnlyOnePromotionAtATime()
        {
            var campaign = NewCampaign();
            var wallet = Wallet(500);
            campaign.TryBook(PromotionCatalog.StreetCrierId, wallet, 1, ShowStartLock.Open);
            var before = wallet.Clean;
            Assert.AreEqual(MarketingResult.AlreadyBooked, campaign.TryBook(PromotionCatalog.RadioSpotId, wallet, 1, ShowStartLock.Open));
            Assert.AreEqual(before, wallet.Clean);
        }

        [Test]
        public void UnknownPromotionAndNoDayAreRefused()
        {
            var campaign = NewCampaign();
            var wallet = Wallet(500);
            Assert.AreEqual(MarketingResult.UnknownPromotion, campaign.TryBook("nope", wallet, 1, ShowStartLock.Open));
            Assert.AreEqual(MarketingResult.NotAvailable, campaign.TryBook(PromotionCatalog.RadioSpotId, wallet, 0, ShowStartLock.Open));
            Assert.AreEqual(500, wallet.Clean);
        }

        [Test]
        public void PlayingTheShowUsesThePromotionUp()
        {
            var campaign = NewCampaign();
            campaign.TryBook(PromotionCatalog.RadioSpotId, Wallet(500), 1, ShowStartLock.Open);
            Assert.IsFalse(campaign.Consume(2));
            Assert.IsTrue(campaign.Consume(1));
            Assert.IsFalse(campaign.HasBooking);
            Assert.AreEqual(0.0, campaign.FillBonusFor(1));
        }

        [Test]
        public void ADayWithoutAShowLetsThePromotionLapse()
        {
            var campaign = NewCampaign();
            campaign.TryBook(PromotionCatalog.RadioSpotId, Wallet(500), 1, ShowStartLock.Open);
            Assert.IsFalse(campaign.StartDay(1));
            Assert.IsTrue(campaign.StartDay(2));
            Assert.IsFalse(campaign.HasBooking);
        }

        [Test]
        public void ABookingForTomorrowSurvivesTheNight()
        {
            var campaign = NewCampaign();
            campaign.TryBook(PromotionCatalog.RadioSpotId, Wallet(500), 1, ShowStartLock.Night);
            Assert.IsFalse(campaign.StartDay(2));
            Assert.IsTrue(campaign.HasBooking);
        }

        [Test]
        public void RestoreCopiesTheServersBooking()
        {
            var server = NewCampaign();
            server.TryBook(PromotionCatalog.StreetCrierId, Wallet(500), 2, ShowStartLock.Open);
            var client = NewCampaign();
            client.Restore(server.BookedId, server.TargetDay);
            Assert.AreEqual(server.FillBonusFor(2), client.FillBonusFor(2), 1e-9);
            client.Restore(null, 0);
            Assert.IsFalse(client.HasBooking);
        }

        [Test]
        public void FillBonusRaisesTheAudienceButCapsAtAFullTent()
        {
            // 1 star: 40 % of 24 seats = 9; radio spot +35 % = 75 % = 18.
            Assert.AreEqual(9, TicketSales.Audience(24, 1.0, 0.0, s_Tuning));
            Assert.AreEqual(18, TicketSales.Audience(24, 1.0, MarketingTuning.RadioSpotFillBonus, s_Tuning));
            Assert.AreEqual(24, TicketSales.Audience(24, 4.5, MarketingTuning.RadioSpotFillBonus, s_Tuning));
            Assert.AreEqual(TicketSales.Audience(24, 2.0, s_Tuning), TicketSales.Audience(24, 2.0, -1.0, s_Tuning));
        }

        [Test]
        public void RunStateSellsMoreTicketsWithAPromotionAndKeepsTheReputation()
        {
            var plain = new RunState(s_Tuning);
            plain.StartDay(1);
            plain.TryRecordShow(3, true, 0, false);

            var promoted = new RunState(s_Tuning);
            promoted.StartDay(1);
            promoted.TryRecordShow(3, true, 0, false, MarketingTuning.RadioSpotFillBonus);

            Assert.Greater(promoted.Audience, plain.Audience);
            Assert.Greater(promoted.TicketSalesLei, plain.TicketSalesLei);
            Assert.AreEqual(plain.Reputation, promoted.Reputation, 1e-9);
        }
    }
}
