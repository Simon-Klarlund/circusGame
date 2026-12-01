namespace CircusGame.Pickpocket
{
    /// <summary>What happened to one pickpocket try.</summary>
    public enum PickpocketResult : byte
    {
        /// <summary>The wallet was lifted without anyone noticing.</summary>
        Stolen = 0,

        /// <summary>The audience member noticed: nothing taken, they shout, the bear is called.</summary>
        Noticed = 1,

        /// <summary>The player has used all of today's tries.</summary>
        DailyCap = 2,

        /// <summary>Someone already emptied this audience member's pockets today.</summary>
        AlreadyRobbed = 3,

        /// <summary>Not allowed right now: it is night, or the player performs, sits in jail or in the truck.</summary>
        NotNow = 4,
    }
}
