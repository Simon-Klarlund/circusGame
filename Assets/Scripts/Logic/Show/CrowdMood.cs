namespace CircusGame.Show
{
    /// <summary>How the audience feels, from the hype bands in docs/milestone-2.md section 7.</summary>
    public enum CrowdMood : byte
    {
        /// <summary>0–19: boos, whistles, tomatoes.</summary>
        Hostile,
        /// <summary>20–39: mumbling, scattered clapping.</summary>
        Murmur,
        /// <summary>40–66: applause.</summary>
        Applause,
        /// <summary>67–84: cheering, arms in the air.</summary>
        Cheer,
        /// <summary>85–100: standing ovation.</summary>
        Ovation,
    }
}
