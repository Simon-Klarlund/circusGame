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
                throw new ArgumentException("Reklamen skal have et id.", nameof(id));
            }

            if (priceLei < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(priceLei), priceLei, "Prisen kan ikke være negativ.");
            }

            if (fillBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fillBonus), fillBonus, "Bonussen kan ikke være negativ.");
            }

            Id = id;
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            PriceLei = priceLei;
            FillBonus = fillBonus;
        }

        public string Id { get; }

        /// <summary>Danish name for the phone.</summary>
        public string Name { get; }

        /// <summary>Danish one-liner for the phone.</summary>
        public string Description { get; }

        /// <summary>Clean lei.</summary>
        public int PriceLei { get; }

        /// <summary>Extra share of the seats that fill (0.15 = 15 percentage points of the tent).</summary>
        public double FillBonus { get; }
    }
}
