using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// One thing the phone shop sells (issue #83). Prices are in clean lei, because the shop only takes clean money.
    /// Prices are guesses from docs/milestone-4.md until prices and balance for Braila are set (issue #84).
    /// </summary>
    public sealed class ShopItem
    {
        public ShopItem(string id, string name, string description, long price, ShopItemKind kind, int maxCount)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("An item needs an id.", nameof(id));
            }

            if (price < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(price), price, "The price must be at least 1 lei.");
            }

            if (maxCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount, "The limit cannot be negative.");
            }

            Id = id;
            Name = name;
            Description = description;
            Price = price;
            Kind = kind;
            MaxCount = maxCount;
        }

        /// <summary>Stable id sent over the network and used in saves. Never rename one that has shipped.</summary>
        public string Id { get; }

        /// <summary>Player-facing name (English).</summary>
        public string Name { get; }

        /// <summary>Player-facing one-line description (English).</summary>
        public string Description { get; }

        /// <summary>Price in clean lei.</summary>
        public long Price { get; }

        public ShopItemKind Kind { get; }

        /// <summary>How many the crew can own at once. 0 means no limit (consumables).</summary>
        public int MaxCount { get; }

        public bool HasLimit => MaxCount > 0;
    }
}
