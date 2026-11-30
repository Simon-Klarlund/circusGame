using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// A buyer at a drop-off point in town (#32, #49; milestone 3 spec section 7): what they want, how many packs they
    /// take per night and what they pay. Plain data; all numbers are guesses to tune after playtest. A null
    /// <see cref="Wants"/> means any blend will do.
    /// </summary>
    public sealed class CustomerDefinition
    {
        /// <summary>The three grey-box customers of milestone 3, in the order of their targets.</summary>
        public static readonly IReadOnlyList<CustomerDefinition> All = new[]
        {
            new CustomerDefinition(FactoryTarget.DropOffBaker, "Den nervøse bager", null, 2, 30, 1f,
                "1–2 pakker, hvad som helst", "Hurtigt, før nogen ser os!", string.Empty),
            new CustomerDefinition(FactoryTarget.DropOffChurch, "Den gamle dame ved kirken", Additive.Cherry, 2, 40, 1.5f,
                "kirsebær, gerne topkvalitet", "Åh, kirsebær! Gud velsigne dig.",
                "Kirsebær, sagde jeg! Nå, jeg tager den for det halve."),
            new CustomerDefinition(FactoryTarget.DropOffDocks, "Havnearbejderen under broen", Additive.Chili, 3, 35, 1.25f,
                "chili, gerne mange pakker", "Det brænder. Godt.", "Hvor er chilien? Halv pris."),
        };

        CustomerDefinition(FactoryTarget target, string name, Additive? wants, int demandPerNight, int basePrice,
            float wantedBonus, string wish, string happyLine, string sourLine)
        {
            Target = target;
            Name = name;
            Wants = wants;
            DemandPerNight = demandPerNight;
            BasePrice = basePrice;
            WantedBonus = wantedBonus;
            Wish = wish;
            HappyLine = happyLine;
            SourLine = sourLine;
        }

        public FactoryTarget Target { get; }

        /// <summary>Danish name shown to players.</summary>
        public string Name { get; }

        /// <summary>The blend this customer wants, or null for any.</summary>
        public Additive? Wants { get; }

        /// <summary>Packs this customer buys at most per night.</summary>
        public int DemandPerNight { get; }

        /// <summary>Lei for a pack of quality 50 of a blend they accept.</summary>
        public int BasePrice { get; }

        /// <summary>Multiplier when the pack is the blend they asked for.</summary>
        public float WantedBonus { get; }

        /// <summary>Danish: what they ask for.</summary>
        public string Wish { get; }

        public string HappyLine { get; }

        /// <summary>Danish: what they grumble when the blend is wrong. Empty when any blend will do.</summary>
        public string SourLine { get; }

        /// <summary>Index in <see cref="All"/>, or -1 if the target is not a drop-off point.</summary>
        public static int IndexOf(FactoryTarget target)
        {
            for (var i = 0; i < All.Count; i++)
            {
                if (All[i].Target == target)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
