using System;

namespace CircusGame.Night
{
    /// <summary>
    /// Works out how good a blend is from the tobacco and the number of scoops of additive (#31, milestone 3 spec
    /// section 4.3). Each additive has a sweet spot; hitting it lifts the quality, missing it lowers it, and far too
    /// much gives a bad batch (K6). Pure tobacco always works and keeps the tobacco's quality.
    /// All numbers are guesses to tune after playtest.
    /// </summary>
    public static class BlendCalculator
    {
        /// <summary>The bowl holds at most this many scoops.</summary>
        public const int MaxScoops = 6;

        /// <summary>Cigarettes one bowl of blend is enough for: one pack.</summary>
        public const int PortionsPerBlend = 10;

        /// <summary>Quality bonus for hitting the sweet spot exactly.</summary>
        public const int SweetSpotBonus = 30;

        /// <summary>Quality bonus for one scoop off the sweet spot.</summary>
        public const int NearBonus = 10;

        /// <summary>Quality penalty for two scoops off.</summary>
        public const int FarPenalty = 10;

        /// <summary>Quality of a bad batch: under the 30 where a cigarette falls apart, so it is a funny failure.</summary>
        public const int BadBatchQuality = 15;

        /// <summary>The number of scoops that gives the best blend for an additive. 0 for pure tobacco.</summary>
        public static int SweetSpot(Additive additive)
        {
            switch (additive)
            {
                case Additive.Cherry:
                    return 3;
                case Additive.Chili:
                    return 2;
                case Additive.WizardDust:
                    return 1;
                default:
                    return 0;
            }
        }

        /// <summary>True when the scoops are so far over the sweet spot that the blend is ruined.</summary>
        public static bool IsBadBatch(Additive additive, int scoops) =>
            additive != Additive.None && scoops > SweetSpot(additive) + 2;

        /// <summary>Quality 0 to 100 of a blend from tobacco of <paramref name="tobaccoQuality"/>.</summary>
        public static int Quality(int tobaccoQuality, Additive additive, int scoops)
        {
            tobaccoQuality = Clamp(tobaccoQuality);
            if (additive == Additive.None || scoops <= 0)
            {
                return tobaccoQuality;
            }

            if (IsBadBatch(additive, scoops))
            {
                return BadBatchQuality;
            }

            switch (Math.Abs(scoops - SweetSpot(additive)))
            {
                case 0:
                    return Clamp(tobaccoQuality + SweetSpotBonus);
                case 1:
                    return Clamp(tobaccoQuality + NearBonus);
                default:
                    return Clamp(tobaccoQuality - FarPenalty);
            }
        }

        /// <summary>The blend that comes out of the bowl. Pure tobacco when no additive was scooped in.</summary>
        public static NightItem Mix(NightItem tobacco, Additive additive, int scoops)
        {
            if (tobacco.Kind != NightItemKind.DriedTobacco)
            {
                return NightItem.Empty;
            }

            var used = scoops > 0 ? additive : Additive.None;
            return new NightItem(NightItemKind.Blend, used, Quality(tobacco.Quality, used, scoops), PortionsPerBlend);
        }

        /// <summary>
        /// The screen-free hint from the spec: the smoke over the bowl tells you how close you are.
        /// </summary>
        public static string SmokeHint(Additive additive, int scoops)
        {
            if (additive == Additive.None || scoops <= 0)
            {
                return "The smoke is gray";
            }

            if (IsBadBatch(additive, scoops))
            {
                return "The smoke is black and stinks";
            }

            var distance = scoops - SweetSpot(additive);
            if (distance == 0)
            {
                return "The smoke sparkles: just right";
            }

            return distance < 0 ? "The smoke is thin: add more" : "The smoke is thick: too much";
        }

        static int Clamp(int quality) => Math.Max(0, Math.Min(NightItem.MaxQuality, quality));
    }
}
