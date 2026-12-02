using System;

namespace CircusGame.Night
{
    /// <summary>
    /// What a customer pays for a pack (#32, spec section 7): base price × risk factor × quality × "right blend" bonus. Quality 50
    /// pays the base price, 100 pays half again as much and 0 pays half. The wrong blend sells for half price. A partial
    /// pack (fewer than <see cref="PackHolder.CigarettesPerPack"/>) pays its share of a full pack. Numbers are guesses to tune.
    /// </summary>
    public static class SalePricing
    {
        public const float WrongBlendFactor = 0.5f;

        /// <summary>Pay follows risk (#384, CH-4g): the bakery is on the bear's beat, the church only sometimes, the bridge never.</summary>
        public const float BakerRiskFactor = 1.5f;

        public const float ChurchRiskFactor = 1.25f;

        public const float BridgeRiskFactor = 1f;

        public static bool IsRightBlend(CustomerDefinition customer, NightItem pack) =>
            customer.Wants == null || customer.Wants.Value == pack.Additive;

        /// <summary>Lei for <paramref name="pack"/>, or 0 if it is not a pack.</summary>
        public static int Price(CustomerDefinition customer, NightItem pack)
        {
            if (customer == null || pack.Kind != NightItemKind.Pack)
            {
                return 0;
            }

            var qualityFactor = 0.5f + pack.Quality / (float)NightItem.MaxQuality;
            var blendFactor = IsRightBlend(customer, pack)
                ? (customer.Wants == null ? 1f : customer.WantedBonus)
                : WrongBlendFactor;
            var fillFactor = Math.Min(pack.Count, PackHolder.CigarettesPerPack) / (float)PackHolder.CigarettesPerPack;
            return Math.Max(1, (int)Math.Round(customer.BasePrice * customer.RiskFactor * qualityFactor * blendFactor * fillFactor));
        }

        /// <summary>
        /// Lei for one cigar (#46, CG-5): the customer's base price × <see cref="CigarTuning.PriceFactor"/> × the same
        /// quality factor as a pack. A cigar has no blend, so the customer's wish neither helps nor hurts. 0 if it is
        /// not a cigar.
        /// </summary>
        public static int CigarPrice(CustomerDefinition customer, NightItem cigar)
        {
            if (customer == null || cigar.Kind != NightItemKind.Cigar)
            {
                return 0;
            }

            var qualityFactor = 0.5f + cigar.Quality / (float)NightItem.MaxQuality;
            return Math.Max(1, (int)Math.Round(customer.BasePrice * customer.RiskFactor * CigarTuning.PriceFactor * qualityFactor));
        }

        /// <summary>Lei for whatever sellable item is carried: a pack or a cigar. 0 for anything else.</summary>
        public static int PriceOf(CustomerDefinition customer, NightItem item) =>
            item.Kind == NightItemKind.Cigar ? CigarPrice(customer, item) : Price(customer, item);
    }
}
