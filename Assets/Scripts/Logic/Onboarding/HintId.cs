namespace CircusGame.Onboarding
{
    /// <summary>
    /// The onboarding hints for the first show and the first night (OB-1). The numbers are stored in PlayerPrefs as
    /// "seen", so never reorder or reuse them; add new hints at the end.
    /// </summary>
    public enum HintId
    {
        None = 0,

        /// <summary>Day, outside a show: the phone (Tab) has the shop, the map and the debt.</summary>
        Phone = 1,

        /// <summary>Day, outside a show: how a show starts (performer/judge signs, the host starts it).</summary>
        ShowSignUp = 2,

        /// <summary>The prep room phase: pick tools, take packs from the shelf, smoke up before the act.</summary>
        PrepRoom = 3,

        /// <summary>The act, for a performer: follow Stefan's beats, climb the ladder, keep the hype up.</summary>
        Performer = 4,

        /// <summary>The act, for a judge: scores, clap, boo, drink, throw.</summary>
        Judge = 5,

        /// <summary>The result board: reputation, clean money, laundering at the day board.</summary>
        ShowResults = 6,

        /// <summary>Night has fallen: the back room is a factory, the chain from shelf to pack.</summary>
        NightFactory = 7,

        /// <summary>Holding tobacco or a blend: spices change price and effect.</summary>
        Blending = 8,

        /// <summary>The rolling minigame is open.</summary>
        Rolling = 9,

        /// <summary>Holding a pack: sell it at drop-offs, or keep it for the show shelf.</summary>
        Selling = 10,

        /// <summary>Night, with crew: posts, fatigue, the bunks.</summary>
        Crew = 11,

        /// <summary>The police bear is out.</summary>
        PoliceBear = 12,

        /// <summary>Night: sleeping (Z) ends the night when everyone sleeps.</summary>
        Sleep = 13,

        /// <summary>Morning with crew: wages (the host presses J).</summary>
        Wages = 14,

        /// <summary>From day 2: the tobacco baron's debt and what it takes to leave Braila.</summary>
        BaronDebt = 15,
    }
}
