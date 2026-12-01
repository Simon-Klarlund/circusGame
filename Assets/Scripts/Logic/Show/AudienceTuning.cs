namespace CircusGame.Show
{
    /// <summary>Every number of town tastes and bored audiences (#105, TA-1 to TA-5). All are guesses.</summary>
    public sealed class AudienceTuning
    {
        /// <summary>A trick from the family the town loves gives this much more hype.</summary>
        public float LovedMultiplier = 1.2f;

        /// <summary>A trick from the family the town finds dull gives this much.</summary>
        public float DullMultiplier = 0.9f;

        /// <summary>How many of the town's last shows the audience remembers.</summary>
        public int RememberedShows = 2;

        /// <summary>Each time the town saw a trick in the remembered shows, it is worth this factor less (0.9 = -10 %).</summary>
        public float BoredFactorPerSighting = 0.9f;

        /// <summary>Boredom never takes a trick below this share of its hype.</summary>
        public float MinBoredMultiplier = 0.6f;

        /// <summary>A trick the town has never seen gives this much more hype the first time in a show.</summary>
        public float NoveltyMultiplier = 1.15f;

        /// <summary>Below this boredom multiplier the result board says the town is tired of the trick.</summary>
        public float BoredNoteBelow = 0.8f;
    }
}
