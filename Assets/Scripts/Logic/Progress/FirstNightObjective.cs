namespace CircusGame.Progress
{
    /// <summary>
    /// The objective line after the first show (#373): the hire scene skips the old first-day intro, which was what
    /// pointed a new crew to the factory at night. Only on day 1 and only when no other guided step is running.
    /// </summary>
    public static class FirstNightObjective
    {
        public const string AfterShow = "When night falls, the factory opens in the caravan";
        public const string AtNight = "Roll cigarettes in the caravan, then sell them at a drop-off in town";

        /// <summary>The line to show, or null for none.</summary>
        public static string For(int dayNumber, bool guidedStepRunning, bool showPlayedToday, bool isNight)
        {
            if (dayNumber != 1 || guidedStepRunning)
            {
                return null;
            }

            return isNight ? AtNight : showPlayedToday ? AfterShow : null;
        }
    }
}
