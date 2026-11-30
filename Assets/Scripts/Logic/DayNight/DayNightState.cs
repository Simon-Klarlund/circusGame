namespace CircusGame.DayNight
{
    /// <summary>Where the day/night cycle is at one moment. Produced by <see cref="DayNightClock.Evaluate"/>.</summary>
    public readonly struct DayNightState
    {
        public DayNightState(int dayNumber, DayPhase phase, double phaseProgress, double secondsLeftInPhase)
        {
            DayNumber = dayNumber;
            Phase = phase;
            PhaseProgress = phaseProgress;
            SecondsLeftInPhase = secondsLeftInPhase;
        }

        /// <summary>1 on the first day. A night belongs to the day before it, so day 1's night comes before day 2.</summary>
        public int DayNumber { get; }

        public DayPhase Phase { get; }

        /// <summary>0 at the start of the current phase, approaching 1 at its end.</summary>
        public double PhaseProgress { get; }

        public double SecondsLeftInPhase { get; }

        public bool IsNight => Phase == DayPhase.Night;
    }
}
