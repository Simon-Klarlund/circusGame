using System;
using CircusGame.Economy;

namespace CircusGame.Coupling
{
    /// <summary>
    /// The promotion the crew has booked for the next show (#85, TM-3 to TM-6). Only one at a time, paid with clean
    /// money. It is for the next show that can still be played: today's if "Start show" is still open, otherwise
    /// tomorrow's (<see cref="TargetDayFor"/>). It lapses when its day ends, with or without a show, and a booking is
    /// never refunded. The fill bonus goes on top of the reputation's fill (<see cref="TicketSales"/>), so the reputation
    /// itself doesn't change. The server owns the real one; clients keep a copy filled with <see cref="Restore"/>.
    /// </summary>
    public sealed class MarketingCampaign
    {
        readonly PromotionCatalog m_Catalog;

        public MarketingCampaign(PromotionCatalog catalog)
        {
            m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public PromotionCatalog Catalog => m_Catalog;

        /// <summary>Id of the booked promotion, or null.</summary>
        public string BookedId { get; private set; }

        /// <summary>The day number of the show the promotion is for. 0 when nothing is booked.</summary>
        public int TargetDay { get; private set; }

        public bool HasBooking => BookedId != null;

        /// <summary>The booked promotion, or null.</summary>
        public Promotion Booked => BookedId != null && m_Catalog.TryGet(BookedId, out var promotion) ? promotion : null;

        /// <summary>Which day's show a promotion bought now is for: today's while "Start show" is open, else tomorrow's.</summary>
        public static int TargetDayFor(int dayNumber, ShowStartLock startLock) =>
            startLock == ShowStartLock.Open ? dayNumber : dayNumber + 1;

        /// <summary>Says whether the crew could book the promotion right now, without booking it.</summary>
        public MarketingResult Check(string id, WalletBalance balance, int dayNumber)
        {
            if (!m_Catalog.TryGet(id, out var promotion))
            {
                return MarketingResult.UnknownPromotion;
            }

            if (dayNumber < 1)
            {
                return MarketingResult.NotAvailable;
            }

            if (HasBooking)
            {
                return MarketingResult.AlreadyBooked;
            }

            return balance.Clean >= promotion.PriceLei ? MarketingResult.Booked : MarketingResult.NotEnoughCleanMoney;
        }

        /// <summary>Pays with clean money and books the promotion, or changes nothing and says why not. Server only.</summary>
        public MarketingResult TryBook(string id, SharedWallet wallet, int dayNumber, ShowStartLock startLock)
        {
            if (wallet == null)
            {
                throw new ArgumentNullException(nameof(wallet));
            }

            var result = Check(id, wallet.Balance, dayNumber);
            if (result != MarketingResult.Booked)
            {
                return result;
            }

            m_Catalog.TryGet(id, out var promotion);
            if (!wallet.TrySpendClean(promotion.PriceLei))
            {
                return MarketingResult.NotEnoughCleanMoney;
            }

            BookedId = promotion.Id;
            TargetDay = TargetDayFor(dayNumber, startLock);
            return MarketingResult.Booked;
        }

        /// <summary>The extra fill the show on this day gets, or 0 when nothing is booked for it.</summary>
        public double FillBonusFor(int dayNumber)
        {
            var promotion = Booked;
            return promotion != null && TargetDay == dayNumber ? promotion.FillBonus : 0.0;
        }

        /// <summary>The show on this day is played: the promotion is used up. Returns true if one was used.</summary>
        public bool Consume(int dayNumber)
        {
            if (!HasBooking || TargetDay != dayNumber)
            {
                return false;
            }

            Clear();
            return true;
        }

        /// <summary>A new day starts: a promotion for an earlier day lapses. Returns true if the booking changed.</summary>
        public bool StartDay(int dayNumber)
        {
            if (!HasBooking || TargetDay >= dayNumber)
            {
                return false;
            }

            Clear();
            return true;
        }

        /// <summary>Overwrites the booking with the server's word (a client copying the server).</summary>
        public void Restore(string bookedId, int targetDay)
        {
            if (!string.IsNullOrEmpty(bookedId) && m_Catalog.TryGet(bookedId, out _))
            {
                BookedId = bookedId;
                TargetDay = Math.Max(0, targetDay);
            }
            else
            {
                Clear();
            }
        }

        /// <summary>English message for the phone.</summary>
        public static string Describe(MarketingResult result, Promotion promotion, int targetDay, int dayNumber)
        {
            var name = promotion != null ? promotion.Name : "The promotion";
            switch (result)
            {
                case MarketingResult.Booked:
                    return targetDay <= dayNumber
                        ? $"Booked: {name}. It works for today's show."
                        : $"Booked: {name}. It works for tomorrow's show.";
                case MarketingResult.NotEnoughCleanMoney:
                    return "Not enough clean money. Ads are paid in clean money.";
                case MarketingResult.AlreadyBooked:
                    return "An ad is already booked for the next show.";
                case MarketingResult.NotAvailable:
                    return "The ad agency isn't picking up right now.";
                default:
                    return "That promotion doesn't exist.";
            }
        }

        void Clear()
        {
            BookedId = null;
            TargetDay = 0;
        }
    }
}
