using System;

namespace CircusGame.Coupling
{
    /// <summary>One thing the phone's marketing page sells: a one-day promotion that fills more seats at the next show.</summary>
    public sealed class Promotion
    {
        public Promotion(string id, string name, string description, int priceLei, double fillBonus)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A promotion needs an id.", nameof(id));
            }

            if (priceLei < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(priceLei), priceLei, "The price cannot be negative.");
            }

            if (fillBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fillBonus), fillBonus, "The bonus cannot be negative.");
            }

            Id = id;
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            PriceLei = priceLei;
            FillBonus = fillBonus;
        }

        public string Id { get; }

        /// <summary>English name for the phone.</summary>
        public string Name { get; }

        /// <summary>English one-liner for the phone.</summary>
        public string Description { get; }

        /// <summary>Clean lei.</summary>
        public int PriceLei { get; }

        /// <summary>Extra share of the seats that fill (0.15 = 15 percentage points of the tent).</summary>
        public double FillBonus { get; }
    }
}
