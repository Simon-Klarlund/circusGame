namespace CircusGame.Townsfolk
{
    /// <summary>The grey-box townsfolk of Braila (#74). The value is what the network sends, so only ever append.</summary>
    public enum Townsperson : byte
    {
        /// <summary>Vasile, a fisherman from the Danube harbour. Gives a common ability once per day.</summary>
        Fisherman = 0,

        /// <summary>Rodica, who sells bread from a basket. Gives a common ability once per day.</summary>
        Baker = 1,

        /// <summary>Old Petru, the accordion player: Braila's town NPC stand-in (NA-2). Gives the Braila charm.</summary>
        Accordionist = 2,
    }
}
