using System;

namespace CircusGame.Night
{
    /// <summary>
    /// What a customer pays for a pack (#32, spec section 7): base price × quality × "right blend" bonus. Quality 50
    /// pays the base price, 100 pays half again as much and 0 pays half. The wrong blend sells for half price. A partial
    /// pack (fewer than <see cref="PackHolder.CigarettesPerPack"/>) pays its share of a full pack. Numbers are guesses to tune.
    /// </summary>
    public static class SalePricing
    {
        public const float WrongBlendFactor = 0.5f;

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
            return Math.Max(1, (int)Math.Round(customer.BasePrice * qualityFactor * blendFactor * fillFactor));
        }
    }
}
