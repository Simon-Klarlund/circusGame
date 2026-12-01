namespace CircusGame.Travel
{
    /// <summary>The answer to "may the crew start the road trip now?" (VJ-2).</summary>
    public enum RoadTripStartResult : byte
    {
        Ok = 0,
        NoCrew = 1,
        NoDriver = 2,
        NotEveryoneSeated = 3,
        SomeoneInJail = 4,
        AlreadyRunning = 5,
    }
}
