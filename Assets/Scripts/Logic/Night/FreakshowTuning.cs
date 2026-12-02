namespace CircusGame.Night
{
    /// <summary>
    /// Every number of the 14 approved freakshow artists (#67, FA-1 to FA-7) in one place: their price, wage and night
    /// trait (FA-2, FA-3), and their small stage contribution (FA-4, FA-5). The snake person is the existing
    /// <see cref="CrewId.SnakeMan"/>, whose night numbers stay in <see cref="CrewDefinition"/>; only his stage act is here.
    /// They are later artists (M6), so they cost more than the demo crew and are left out of Braila's "buy everything"
    /// target like every <c>ShopItemKind.Crew</c> item. All values are guesses to tune after a playtest.
    /// </summary>
    public static class FreakshowTuning
    {
        // ---------------------------------------------------------------- Night: the blind knife thrower

        /// <summary>Cuts paper by feel: one of the fastest at the stations, middling hands.</summary>
        public const float KnifeThrowerJobSeconds = 5f;

        public const int KnifeThrowerRollQualityMin = 45;
        public const int KnifeThrowerRollQualityMax = 75;
        public const int KnifeThrowerPrice = 700;
        public const int KnifeThrowerWage = 4;

        // ---------------------------------------------------------------- Night: the two-headed man

        public const float TwoHeadedManJobSeconds = 9f;
        public const int TwoHeadedManRollQualityMin = 50;
        public const int TwoHeadedManRollQualityMax = 75;
        public const int TwoHeadedManPrice = 750;

        /// <summary>Two heads, two wages: he asks for the most of anyone.</summary>
        public const int TwoHeadedManWage = 6;

        /// <summary>The heads take turns napping, so he tires half as fast at a post.</summary>
        public const float TwoHeadedManFatigueFactor = 0.5f;

        // ---------------------------------------------------------------- Night: the cannonball man

        /// <summary>Second only to the bear (3.5), who stays the fastest (CA-2).</summary>
        public const float CannonballManJobSeconds = 4f;

        public const int CannonballManRollQualityMin = 10;
        public const int CannonballManRollQualityMax = 50;
        public const int CannonballManPrice = 650;
        public const int CannonballManWage = 4;

        // ---------------------------------------------------------------- Night: the fire eater with a cold

        public const float FireEaterJobSeconds = 7f;

        /// <summary>The widest range of the crew: a sneeze at the wrong moment ruins a cigarette, a good one is very good.</summary>
        public const int FireEaterRollQualityMin = 10;

        public const int FireEaterRollQualityMax = 90;
        public const int FireEaterPrice = 600;
        public const int FireEaterWage = 4;

        // ---------------------------------------------------------------- Night: the fakir

        public const float FakirJobSeconds = 12f;
        public const int FakirRollQualityMin = 55;
        public const int FakirRollQualityMax = 75;
        public const int FakirPrice = 650;
        public const int FakirWage = 3;

        /// <summary>A bed of nails is restful: he tires at a quarter of the normal rate.</summary>
        public const float FakirFatigueFactor = 0.25f;

        // ---------------------------------------------------------------- Night: the woman with 40 cigarettes

        public const float CigaretteWomanJobSeconds = 10f;

        /// <summary>The best hand-roller of the crew (Stefan rolls 90 at best, but always 90).</summary>
        public const int CigaretteWomanRollQualityMin = 75;

        public const int CigaretteWomanRollQualityMax = 95;
        public const int CigaretteWomanPrice = 900;

        /// <summary>She smokes 40 a day, so she wants paying in them too.</summary>
        public const int CigaretteWomanWage = 6;

        // ---------------------------------------------------------------- Night: the strongman with glass bones

        public const float GlassStrongmanJobSeconds = 11f;
        public const int GlassStrongmanRollQualityMin = 65;
        public const int GlassStrongmanRollQualityMax = 85;
        public const int GlassStrongmanPrice = 700;
        public const int GlassStrongmanWage = 4;

        // ---------------------------------------------------------------- Night: the fortune teller

        public const float FortuneTellerJobSeconds = 9f;
        public const int FortuneTellerRollQualityMin = 50;
        public const int FortuneTellerRollQualityMax = 75;
        public const int FortuneTellerPrice = 750;
        public const int FortuneTellerWage = 4;

        /// <summary>She knows the blend before it is mixed: her jobs at the blending bowl take this share of her time.</summary>
        public const float FortuneTellerBowlJobFactor = 0.5f;

        // ---------------------------------------------------------------- Night: the hypnotist

        public const float HypnotistJobSeconds = 9f;
        public const int HypnotistRollQualityMin = 50;
        public const int HypnotistRollQualityMax = 75;
        public const int HypnotistPrice = 800;
        public const int HypnotistWage = 4;

        /// <summary>The machine's rhythm puts him in a trance: his machine jobs take this share of the normal crew time.</summary>
        public const float HypnotistMachineJobFactor = 0.7f;

        // ---------------------------------------------------------------- Night: the smallest horse in the world

        /// <summary>The horse never works a station; this is only used if it ever did.</summary>
        public const float SmallestHorseJobSeconds = 10f;

        public const int SmallestHorsePrice = 600;

        /// <summary>A tiny horse eats tiny amounts (it chews the cigarettes, but only a few).</summary>
        public const int SmallestHorseWage = 3;

        // ---------------------------------------------------------------- Night: the tattooed grandmother

        public const float TattooedGrandmotherJobSeconds = 10f;
        public const int TattooedGrandmotherRollQualityMin = 70;
        public const int TattooedGrandmotherRollQualityMax = 90;
        public const int TattooedGrandmotherPrice = 800;
        public const int TattooedGrandmotherWage = 4;

        /// <summary>Steady old hands, but she needs her rest: tires half again as fast.</summary>
        public const float TattooedGrandmotherFatigueFactor = 1.5f;

        // ---------------------------------------------------------------- Night: the mime

        public const float MimeJobSeconds = 8f;
        public const int MimeRollQualityMin = 45;
        public const int MimeRollQualityMax = 75;
        public const int MimePrice = 600;
        public const int MimeWage = 3;

        /// <summary>He mimes the blend first, then mixes it in one go: his bowl jobs take this share of his time.</summary>
        public const float MimeBowlJobFactor = 0.7f;

        // ---------------------------------------------------------------- Night: the clown who hates children

        public const float ClownJobSeconds = 6f;
        public const int ClownRollQualityMin = 30;
        public const int ClownRollQualityMax = 65;
        public const int ClownPrice = 600;
        public const int ClownWage = 4;

        /// <summary>Sulking is tiring: he tires a third faster at a post.</summary>
        public const float ClownFatigueFactor = 1.3f;

        // ---------------------------------------------------------------- Stage (FA-4, FA-5)

        /// <summary>
        /// Hype a trick of an artist's favourite family is multiplied by while that artist is on the crew (FA-4). Two
        /// artists with the same family multiply, up to <see cref="MaxFamilyFactor"/>.
        /// </summary>
        public const float FamilyBoost = 1.1f;

        /// <summary>The most a trick family can be boosted by the whole crew together (5 artists fit next to Stefan).</summary>
        public const float MaxFamilyFactor = 1.25f;

        /// <summary>The most opening hype the whole crew can give one show, so a full crew warms up, not wins, the show.</summary>
        public const float MaxOpeningHype = 12f;

        /// <summary>Crowd reactions played at the opening, so five artists don't drown the drum roll.</summary>
        public const int MaxOpeningReactions = 2;

        // Opening hype each artist gives at the start of a show while on the crew (FA-4). The acts without a favourite
        // trick family give a little more, because they only help at the start.
        public const float SnakeManOpeningHype = 2f;
        public const float KnifeThrowerOpeningHype = 3f;
        public const float TwoHeadedManOpeningHype = 2f;
        public const float CannonballManOpeningHype = 3f;
        public const float FireEaterOpeningHype = 2f;
        public const float FakirOpeningHype = 2f;
        public const float CigaretteWomanOpeningHype = 2f;
        public const float GlassStrongmanOpeningHype = 2f;
        public const float FortuneTellerOpeningHype = 4f;
        public const float HypnotistOpeningHype = 5f;
        public const float SmallestHorseOpeningHype = 5f;
        public const float TattooedGrandmotherOpeningHype = 2f;
        public const float MimeOpeningHype = 2f;
        public const float ClownOpeningHype = 4f;
    }
}
