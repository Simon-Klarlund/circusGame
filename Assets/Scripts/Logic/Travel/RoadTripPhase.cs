namespace CircusGame.Travel
{
    /// <summary>The steps of the road between two towns (K3, VJ-1).</summary>
    public enum RoadTripPhase : byte
    {
        /// <summary>No trip is running.</summary>
        Idle = 0,

        /// <summary>The crew drives out of the town along the road.</summary>
        Leaving = 1,

        /// <summary>A short cutscene on the road with caption cards.</summary>
        Cutscene = 2,

        /// <summary>The crew drives into the next town.</summary>
        Arriving = 3,

        /// <summary>The truck stands at the gate of the next town and the arrival card is up.</summary>
        Arrived = 4,

        /// <summary>The trip is over (the caller carries on, for example with the demo end).</summary>
        Finished = 5,
    }
}
