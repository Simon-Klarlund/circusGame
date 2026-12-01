using System;
using System.Collections.Generic;
using CircusGame.Coupling;
using CircusGame.Night;
using CircusGame.Show;

namespace CircusGame.Economy
{
    /// <summary>
    /// A paper run through Braila with the game's real money rules (issue #84): the run's <see cref="RunState"/> (ticket
    /// sales from <see cref="TicketSales"/> at Braila's reputation, which the show stars move, and laundering capped by
    /// <see cref="BrailaEconomy.LaunderCap"/>), pack prices from <see cref="SalePricing"/> and the customers in
    /// <see cref="CustomerDefinition.All"/>.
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
                if (item.Id == ShopCatalog.TruckLevelTwoId || !item.HasLimit || item.Kind == ShopItemKind.Crew || item.Kind == ShopItemKind.Cosmetic || item.Kind == ShopItemKind.Expansion)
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
                var pack = new NightItem(NightItemKind.Pack, additive, Math.Max(0, Math.Min(NightItem.MaxQuality, packQuality)),
                    PackHolder.CigarettesPerPack);
                var sold = Math.Min(left, customer.DemandPerNight);
                total += (long)SalePricing.Price(customer, pack) * sold;
                left -= sold;
            }

            return total;
        }

        /// <summary>
        /// Clean money earned in total by the end of each day (purchases not taken off). No extra benches or posters,
        /// so the pace doesn't depend on shopping.
        /// </summary>
        public static IReadOnlyList<long> CleanByDay(IReadOnlyList<EconomyDay> days, ShowTuning tuning, CouplingTuning coupling = null)
        {
            if (days == null)
            {
                throw new ArgumentNullException(nameof(days));
            }

            tuning ??= new ShowTuning();
            coupling ??= new CouplingTuning();
            var run = new RunState(coupling);
            var result = new List<long>(days.Count);
            long clean = 0;
            long dirty = 0;
            for (var i = 0; i < days.Count; i++)
            {
                var day = days[i];
                run.StartDay(i + 1);
                if (day.HasShow)
                {
                    var score = Math.Min(100, day.ShowScore);
                    run.TryRecordShow(ScoreCalculator.Stars(score, tuning), ScoreCalculator.IsSuccess(score, tuning), 0, false);
                    clean += run.TicketSalesLei;
                    var laundered = run.Launder(dirty, dirty);
                    dirty -= laundered;
                    clean += laundered;
                }

                dirty += NightSales(day.PacksSold, day.PackQuality, day.RightBlends);
                result.Add(clean);
            }

            return result;
        }

        /// <summary>
        /// Ticket sales of a show once Braila's reputation has settled at what shows with this score earn (the same
        /// show every day), with no extra benches.
        /// </summary>
        public static long SettledTicketsLei(int showScore, ShowTuning tuning = null, CouplingTuning coupling = null)
        {
            tuning ??= new ShowTuning();
            coupling ??= new CouplingTuning();
            return TicketSales.Calculate(ScoreCalculator.Stars(showScore, tuning), 0, coupling);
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
