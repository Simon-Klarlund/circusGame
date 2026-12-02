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
            new CustomerDefinition(FactoryTarget.DropOffBaker, "The nervous baker", null, 2, 30, 1f, SalePricing.BakerRiskFactor,
                "1–2 packs, anything goes", "Quick, before anyone sees us!", string.Empty),
            new CustomerDefinition(FactoryTarget.DropOffChurch, "The old lady by the church", Additive.Cherry, 2, 30, 1.5f, SalePricing.ChurchRiskFactor,
                "cherry, top quality preferred", "Oh, cherry! God bless you.",
                "Cherry, I said! Oh well, I'll take it for half."),
            new CustomerDefinition(FactoryTarget.DropOffDocks, "The dock worker under the bridge", Additive.Chili, 3, 30, 1.25f, SalePricing.BridgeRiskFactor,
                "chili, lots of packs preferred", "It burns. Good.", "Where's the chili? Half price."),
        };

        CustomerDefinition(FactoryTarget target, string name, Additive? wants, int demandPerNight, int basePrice,
            float wantedBonus, float riskFactor, string wish, string happyLine, string sourLine)
        {
            Target = target;
            Name = name;
            Wants = wants;
            DemandPerNight = demandPerNight;
            BasePrice = basePrice;
            WantedBonus = wantedBonus;
            RiskFactor = riskFactor;
            Wish = wish;
            HappyLine = happyLine;
            SourLine = sourLine;
        }

        public FactoryTarget Target { get; }

        /// <summary>English name shown to players.</summary>
        public string Name { get; }

        /// <summary>The blend this customer wants, or null for any.</summary>
        public Additive? Wants { get; }

        /// <summary>Packs this customer buys at most per night.</summary>
        public int DemandPerNight { get; }

        /// <summary>Lei for a pack of quality 50 of a blend they accept.</summary>
        public int BasePrice { get; }

        /// <summary>Multiplier when the pack is the blend they asked for.</summary>
        public float WantedBonus { get; }

        /// <summary>Pay multiplier for how risky the drop-off is: close to the bear's beat pays more (#384, CH-4g).</summary>
        public float RiskFactor { get; }

        /// <summary>English: what they ask for.</summary>
        public string Wish { get; }

        public string HappyLine { get; }

        /// <summary>English: what they grumble when the blend is wrong. Empty when any blend will do.</summary>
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
