using System;
using System.Collections.Generic;

namespace CircusGame.Coupling
{
    /// <summary>The promotions on the phone's marketing page (#85, TM-4). Separate from the shop's catalog, so "Plakater i byen" is not duplicated.</summary>
    public sealed class PromotionCatalog
    {
        public const string StreetCrierId = "street_crier";
        public const string RadioSpotId = "radio_spot";

        readonly List<Promotion> m_Items = new List<Promotion>();

        public PromotionCatalog(IEnumerable<Promotion> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            foreach (var item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException("Kataloget indeholder en tom reklame.", nameof(items));
                }

                if (TryGet(item.Id, out _))
                {
                    throw new ArgumentException($"Reklamen '{item.Id}' står to gange i kataloget.", nameof(items));
                }

                m_Items.Add(item);
            }
        }

        public IReadOnlyList<Promotion> Items => m_Items;

        public bool TryGet(string id, out Promotion promotion)
        {
            promotion = null;
            if (id == null)
            {
                return false;
            }

            foreach (var item in m_Items)
            {
                if (string.Equals(item.Id, id, StringComparison.Ordinal))
                {
                    promotion = item;
                    return true;
                }
            }

            return false;
        }

        public static PromotionCatalog CreateBraila() => new PromotionCatalog(new[]
        {
            new Promotion(StreetCrierId, "Udråber på torvet",
                "En mand med megafon råber om showet. Fylder cirka 15 % mere af teltet.",
                MarketingTuning.StreetCrierPriceLei, MarketingTuning.StreetCrierFillBonus),
            new Promotion(RadioSpotId, "Radiospot",
                "30 sekunder på den lokale radio. Fylder cirka 35 % mere af teltet.",
                MarketingTuning.RadioSpotPriceLei, MarketingTuning.RadioSpotFillBonus),
        });
    }
}
