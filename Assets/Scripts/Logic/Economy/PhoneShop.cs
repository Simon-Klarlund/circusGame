using System;
using System.Collections.Generic;

namespace CircusGame.Economy
{
    /// <summary>
    /// The rules of the phone shop (issue #83): it only takes clean money from the shared wallet (M4-2), and the crew
    /// can't own more of an item than its limit. Plain C#; purchases only run on the server.
    /// </summary>
    public sealed class PhoneShop
    {
        readonly ShopCatalog m_Catalog;
        readonly Dictionary<string, ItemEffect> m_Effects = new Dictionary<string, ItemEffect>(StringComparer.Ordinal);

        readonly struct ItemEffect
        {
            public ItemEffect(Func<bool> canApply, Func<bool> apply)
            {
                CanApply = canApply;
                Apply = apply;
            }

            public Func<bool> CanApply { get; }
            public Func<bool> Apply { get; }
        }

        public PhoneShop(ShopCatalog catalog)
        {
            m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public ShopCatalog Catalog => m_Catalog;

        /// <summary>Clean lei the shop must leave in the wallet (the landlord's rent while it is owed, #490). Null means none.</summary>
        public Func<long> ReservedClean { get; set; }

        /// <summary>
        /// Lets another system take effect when an item is bought, for upgrades that live elsewhere (like the truck's
        /// bigger hidden crate). <paramref name="canApply"/> is asked before paying: false means the item isn't for
        /// sale right now. <paramref name="apply"/> runs after paying; if it returns false the money is refunded and
        /// the crew doesn't get the item. Server only. Replaces any earlier effect for the same item.
        /// </summary>
        public void SetEffect(string itemId, Func<bool> canApply, Func<bool> apply)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("An item needs an id.", nameof(itemId));
            }

            m_Effects[itemId] = new ItemEffect(canApply ?? throw new ArgumentNullException(nameof(canApply)),
                apply ?? throw new ArgumentNullException(nameof(apply)));
        }

        public void ClearEffect(string itemId)
        {
            if (itemId != null)
            {
                m_Effects.Remove(itemId);
            }
        }

        /// <summary>Says whether the crew could buy the item right now, without buying it.</summary>
        public PurchaseResult Check(string itemId, WalletBalance balance, CrewItems items) =>
            Check(itemId, balance, items, true);

        /// <summary>
        /// Like <see cref="Check(string, WalletBalance, CrewItems)"/>, but with <paramref name="includeEffects"/> false
        /// the item effects' <c>canApply</c> predicates are skipped. A client does that, because they read state that
        /// only exists on the server (the truck's crate and level); the server still asks them when it buys.
        /// </summary>
        public PurchaseResult Check(string itemId, WalletBalance balance, CrewItems items, bool includeEffects)
        {
            if (!m_Catalog.TryGet(itemId, out var item))
            {
                return PurchaseResult.UnknownItem;
            }

            if (item.HasLimit && items != null && items.Count(item.Id) >= item.MaxCount)
            {
                return PurchaseResult.LimitReached;
            }

            if (includeEffects && m_Effects.TryGetValue(item.Id, out var effect) && !effect.CanApply())
            {
                return PurchaseResult.LimitReached;
            }

            if (balance.Clean < item.Price)
            {
                return PurchaseResult.NotEnoughCleanMoney;
            }

            var reserved = ReservedClean?.Invoke() ?? 0;
            return balance.Clean - item.Price >= reserved ? PurchaseResult.Bought : PurchaseResult.RentReserved;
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

            if (m_Effects.TryGetValue(item.Id, out var effect))
            {
                bool applied;
                try
                {
                    applied = effect.Apply();
                }
                catch
                {
                    wallet.AddClean(item.Price);
                    throw;
                }

                if (!applied)
                {
                    wallet.AddClean(item.Price);
                    return PurchaseResult.LimitReached;
                }
            }

            items.Add(item.Id);
            return PurchaseResult.Bought;
        }

        /// <summary>English message for the phone screen.</summary>
        public static string Describe(PurchaseResult result, ShopItem item)
        {
            var name = item != null ? item.Name : "The item";
            switch (result)
            {
                case PurchaseResult.Bought:
                    return $"Bought: {name}.";
                case PurchaseResult.NotEnoughCleanMoney:
                    return "Not enough clean money. The shop doesn't take dirty money.";
                case PurchaseResult.RentReserved:
                    return "Keep the rent money: pay the landlord first.";
                case PurchaseResult.LimitReached:
                    return $"The crew can't have any more of: {name}.";
                case PurchaseResult.NotAvailable:
                    return "The shop isn't answering right now.";
                default:
                    return "That item doesn't exist.";
            }
        }
    }
}
