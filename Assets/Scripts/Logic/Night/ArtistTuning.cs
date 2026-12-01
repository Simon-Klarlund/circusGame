namespace CircusGame.Night
{
    /// <summary>
    /// Every number of the later crew artists (#61 to #66, AR-1 to AR-8) in one place: the bear, the tiger, the dwarf and
    /// the very fat man, the bigger crew limit and the hidden talents of the weak artists. All values are guesses to
    /// tune after a playtest. The demo crew's numbers stay where they were (<see cref="CrewDefinition"/>,
    /// <see cref="CrewRoster"/>, <see cref="WageTuning"/>).
    /// </summary>
    public static class ArtistTuning
    {
        /// <summary>
        /// The most crew at once, Stefan included (AR-1). Raised from 4 so there is room for the later artists, but not
        /// for everyone: with 8 artists the crew picks 5 to go with Stefan.
        /// </summary>
        public const int MaxCrew = 6;

        // ---------------------------------------------------------------- The bear (#62): fast but sloppy at night

        /// <summary>Seconds per job: the fastest of the crew (the mouse takes 5).</summary>
        public const float BearJobSeconds = 3.5f;

        public const int BearRollQualityMin = 15;
        public const int BearRollQualityMax = 55;
        public const int BearPrice = 650;
        public const int BearWage = 5;

        // ---------------------------------------------------------------- The tiger (#63): guards instead of working

        /// <summary>The tiger never works a station; this is only used if it ever did.</summary>
        public const float TigerJobSeconds = 10f;

        public const int TigerPrice = 700;
        public const int TigerWage = 5;

        /// <summary>
        /// How far the police bear sees while the tiger guards the circus (AR-3): it keeps its distance and looks less
        /// carefully. Without the tiger it is <c>PoliceTuning.SightRange</c> (14 m).
        /// </summary>
        public const float TigerGuardSightRange = 10f;

        // ---------------------------------------------------------------- The dwarf (#64): average, at home in the machine

        public const float DwarfJobSeconds = 8f;
        public const int DwarfRollQualityMin = 55;
        public const int DwarfRollQualityMax = 80;
        public const int DwarfPrice = 550;
        public const int DwarfWage = 3;

        /// <summary>
        /// The dwarf climbs inside the rolling machine to clear jams (AR-4): his machine jobs take this share of the
        /// normal crew machine time.
        /// </summary>
        public const float DwarfMachineJobFactor = 0.6f;

        // ---------------------------------------------------------------- The very fat man (#65): slow, tires fast

        public const float FatManJobSeconds = 15f;
        public const int FatManRollQualityMin = 50;
        public const int FatManRollQualityMax = 75;
        public const int FatManPrice = 500;
        public const int FatManWage = 3;

        /// <summary>The fat man tires this much faster at a post (a 20-minute night puts him to sleep after 10 minutes).</summary>
        public const float FatManFatigueFactor = 2f;

        // ---------------------------------------------------------------- Hidden talents (#61, Q42)

        /// <summary>Hype the audience gives at the start of every show while the audience favourite is on the crew.</summary>
        public const float AudienceFavouriteHype = 6f;

        /// <summary>Cigarettes the blind man must roll by hand (and that hold together) before he finds his golden nose.</summary>
        public const int GoldenNoseAfterRolls = 25;

        /// <summary>Quality points the golden nose adds to every cigarette the blind man rolls by hand.</summary>
        public const int GoldenNoseQualityBonus = 12;

        /// <summary>Jobs the dwarf must finish at any post before he turns tireless.</summary>
        public const int TirelessAfterJobs = 40;

        /// <summary>The tireless dwarf tires this much slower at a post.</summary>
        public const float TirelessFatigueFactor = 0.5f;
    }
}
