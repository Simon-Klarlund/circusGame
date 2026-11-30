using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// The rules of the phone shop (issue #83): it only takes clean money from the shared wallet (M4-2), and the crew
    /// can't own more of an item than its limit. Plain C#; purchases only run on the server.
    /// </summary>
    public sealed class PhoneShop
    {
        readonly ShopCatalog m_Catalog;

        public PhoneShop(ShopCatalog catalog)
        {
            m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public ShopCatalog Catalog => m_Catalog;

        /// <summary>Says whether the crew could buy the item right now, without buying it.</summary>
        public PurchaseResult Check(string itemId, WalletBalance balance, CrewItems items)
        {
            if (!m_Catalog.TryGet(itemId, out var item))
            {
                return PurchaseResult.UnknownItem;
            }

            if (item.HasLimit && items != null && items.Count(item.Id) >= item.MaxCount)
            {
                return PurchaseResult.LimitReached;
            }

            return balance.Clean >= item.Price ? PurchaseResult.Bought : PurchaseResult.NotEnoughCleanMoney;
        }

        /// <summary>Pays with clean money and gives the crew the item, or changes nothing and says why not.</summary>
        public PurchaseResult TryBuy(string itemId, SharedWallet wallet, CrewItems items)
        {
            if (wallet == null)
            {
                throw new ArgumentNullException(nameof(wallet));
            }

            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            var result = Check(itemId, wallet.Balance, items);
            if (result != PurchaseResult.Bought)
            {
                return result;
            }

            m_Catalog.TryGet(itemId, out var item);
            if (!wallet.TrySpendClean(item.Price))
            {
                return PurchaseResult.NotEnoughCleanMoney;
            }

            items.Add(item.Id);
            return PurchaseResult.Bought;
        }

        /// <summary>Danish message for the phone screen.</summary>
        public static string Describe(PurchaseResult result, ShopItem item)
        {
            var name = item != null ? item.Name : "Varen";
            switch (result)
            {
                case PurchaseResult.Bought:
                    return $"Købt: {name}.";
                case PurchaseResult.NotEnoughCleanMoney:
                    return "Ikke nok rene penge. Butikken tager ikke imod sorte penge.";
                case PurchaseResult.LimitReached:
                    return $"Crewet kan ikke have flere af: {name}.";
                case PurchaseResult.NotAvailable:
                    return "Butikken svarer ikke lige nu.";
                default:
                    return "Den vare findes ikke.";
            }
        }
    }
}
