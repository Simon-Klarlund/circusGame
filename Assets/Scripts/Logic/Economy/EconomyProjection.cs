using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Show;

namespace CircusGame.Economy
{
    /// <summary>
    /// A paper run through Braila with the game's real money rules (issue #84): ticket sales from
    /// <see cref="ScoreCalculator.TicketSalesLei"/>, pack prices from <see cref="SalePricing"/> and the customers in
    /// <see cref="CustomerDefinition.All"/>, and laundering capped by <see cref="BrailaEconomy.LaunderCap"/>.
    /// Its tests check the pacing, so a change to any of those numbers that makes Braila far too quick or too slow
    /// fails a test instead of being found in a playtest.
    /// Order of a day: the show sells tickets (clean), the crew launders last night's dirty money up to the cap, then
    /// the night sells packs (dirty).
    /// </summary>
    public static class EconomyProjection
    {
        /// <summary>Clean money the crew needs to leave Braila: truck level 2 and the first debt payment (Q36).</summary>
        public static long CleanNeededToLeave(ShopCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            catalog.TryGet(ShopCatalog.TruckLevelTwoId, out var truck);
            return (truck != null ? truck.Price : 0) + BrailaEconomy.FirstDebtPaymentLei;
        }

        /// <summary>
        /// Clean money for every upgrade in the shop, bought up to its limit (consumables and crew hires not counted: hires are optional, CR-2), plus what it
        /// takes to leave. This is the "did everything" target for a crew that plays well.
        /// </summary>
        public static long CleanForAllUpgradesAndLeaving(ShopCatalog catalog)
        {
            var total = CleanNeededToLeave(catalog);
            foreach (var item in catalog.Items)
            {
                if (item.Id == ShopCatalog.TruckLevelTwoId || !item.HasLimit || item.Kind == ShopItemKind.Crew)
                {
                    continue;
                }

                total += item.Price * item.MaxCount;
            }

            return total;
        }

        /// <summary>Dirty lei for one night's sales.</summary>
        public static long NightSales(int packsSold, int packQuality, bool rightBlends)
        {
            long total = 0;
            var left = Math.Max(0, packsSold);
            foreach (var customer in CustomerDefinition.All)
            {
                if (left == 0)
                {
                    break;
                }

                var additive = rightBlends && customer.Wants.HasValue ? customer.Wants.Value : WrongAdditive(customer);
                var pack = new NightItem(NightItemKind.Pack, additive, Math.Max(0, Math.Min(NightItem.MaxQuality, packQuality)));
                var sold = Math.Min(left, customer.DemandPerNight);
                total += (long)SalePricing.Price(customer, pack) * sold;
                left -= sold;
            }

            return total;
        }

        /// <summary>Clean money earned in total by the end of each day (purchases not taken off).</summary>
        public static IReadOnlyList<long> CleanByDay(IReadOnlyList<EconomyDay> days, ShowTuning tuning)
        {
            if (days == null)
            {
                throw new ArgumentNullException(nameof(days));
            }

            tuning ??= new ShowTuning();
            var result = new List<long>(days.Count);
            long clean = 0;
            long dirty = 0;
            foreach (var day in days)
            {
                if (day.HasShow)
                {
                    var tickets = ScoreCalculator.TicketSalesLei(day.ShowScore, tuning);
                    clean += tickets;
                    var laundered = Math.Min(dirty, BrailaEconomy.LaunderCap(tickets, ScoreCalculator.IsSuccess(day.ShowScore, tuning)));
                    dirty -= laundered;
                    clean += laundered;
                }

                dirty += NightSales(day.PacksSold, day.PackQuality, day.RightBlends);
                result.Add(clean);
            }

            return result;
        }

        /// <summary>The first day (1-based) on which the crew has earned at least <paramref name="cleanTarget"/>, or -1.</summary>
        public static int DayReached(IReadOnlyList<long> cleanByDay, long cleanTarget)
        {
            for (var i = 0; i < cleanByDay.Count; i++)
            {
                if (cleanByDay[i] >= cleanTarget)
                {
                    return i + 1;
                }
            }

            return -1;
        }

        /// <summary>The same day repeated <paramref name="count"/> times.</summary>
        public static IReadOnlyList<EconomyDay> Repeat(EconomyDay day, int count)
        {
            var days = new EconomyDay[Math.Max(0, count)];
            for (var i = 0; i < days.Length; i++)
            {
                days[i] = day;
            }

            return days;
        }

        static Additive WrongAdditive(CustomerDefinition customer)
        {
            // Any blend the customer didn't ask for; a customer who takes anything never pays less for it.
            if (!customer.Wants.HasValue)
            {
                return Additive.None;
            }

            return customer.Wants.Value == Additive.None ? Additive.Cherry : Additive.None;
        }
    }
}
