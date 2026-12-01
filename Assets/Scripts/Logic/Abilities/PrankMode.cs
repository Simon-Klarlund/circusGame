namespace CircusGame.Abilities
{
    /// <summary>The lobby setting for pranks (#73, PK-3). The host picks it; the number is what the network sends.</summary>
    public enum PrankMode
    {
        /// <summary>Pranks can't be used at all.</summary>
        Off = 0,

        /// <summary>Pranks work, except while a show runs (from the prep room to the result board). The default.</summary>
        OutsideShows = 1,

        /// <summary>Pranks work always, also on stage in the middle of an act.</summary>
        Always = 2,
    }
}
