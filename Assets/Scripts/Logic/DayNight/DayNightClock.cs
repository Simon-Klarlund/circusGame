using System;

namespace CircusGame.DayNight
{
    /// <summary>
    /// Pure day/night arithmetic: turns seconds since the session started into a day number, a phase and the
    /// time left in it. A cycle is one day followed by one night (20 + 20 real minutes by default, decision Q35).
    /// Has no Unity or Netcode dependency so it can be unit tested; <see cref="DayNightCycle"/> feeds it the
    /// shared server time.
    /// </summary>
    public sealed class DayNightClock
    {
        public const double DefaultDaySeconds = 20 * 60;
        public const double DefaultNightSeconds = 20 * 60;

        // Skipping lands this far past the exact boundary so rounding can't leave us a hair before morning.
        const double k_SkipMargin = 0.001;

        public DayNightClock(double daySeconds = DefaultDaySeconds, double nightSeconds = DefaultNightSeconds)
        {
            if (!(daySeconds > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(daySeconds), daySeconds, "A day must be longer than 0 seconds.");
            }

            if (!(nightSeconds > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(nightSeconds), nightSeconds, "A night must be longer than 0 seconds.");
            }

            DaySeconds = daySeconds;
            NightSeconds = nightSeconds;
        }

        public double DaySeconds { get; }

        public double NightSeconds { get; }

        public double CycleSeconds => DaySeconds + NightSeconds;

        /// <summary>The state at <paramref name="elapsedSeconds"/> after the first morning. Negative time counts as 0.</summary>
        public DayNightState Evaluate(double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || elapsedSeconds < 0)
            {
                elapsedSeconds = 0;
            }

            var cycle = Math.Floor(elapsedSeconds / CycleSeconds);
            var intoCycle = Math.Max(0, elapsedSeconds - cycle * CycleSeconds);
            var dayNumber = (int)cycle + 1;

            if (intoCycle < DaySeconds)
            {
                return new DayNightState(dayNumber, DayPhase.Day, intoCycle / DaySeconds, DaySeconds - intoCycle);
            }

            var intoNight = Math.Min(intoCycle - DaySeconds, NightSeconds);
            return new DayNightState(dayNumber, DayPhase.Night, intoNight / NightSeconds, NightSeconds - intoNight);
        }

        /// <summary>
        /// How many seconds to add to the clock to jump from now to the next morning. 0 during the day,
        /// because only the night can be slept away.
        /// </summary>
        public double SecondsToSkipNight(double elapsedSeconds)
        {
            var state = Evaluate(elapsedSeconds);
            return state.IsNight ? state.SecondsLeftInPhase + k_SkipMargin : 0;
        }

        /// <summary>
        /// How many seconds to take off the clock to hold the day (#379): 0 unless it is day and less than
        /// <paramref name="holdAtSecondsLeft"/> is left, then enough to put <paramref name="stepSeconds"/> back above that point.
        /// Called each frame by the host, the clock sawtooths in a window of one step, so only one message per step is needed.
        /// </summary>
        public double SecondsToHoldDay(double elapsedSeconds, double holdAtSecondsLeft, double stepSeconds = 10.0)
        {
            if (!(holdAtSecondsLeft > 0) || !(stepSeconds > 0) || double.IsNaN(elapsedSeconds) || elapsedSeconds < 0)
            {
                return 0;
            }

            var state = Evaluate(elapsedSeconds);
            if (state.IsNight || state.SecondsLeftInPhase >= holdAtSecondsLeft)
            {
                return 0;
            }

            return Math.Min(elapsedSeconds, holdAtSecondsLeft - state.SecondsLeftInPhase + stepSeconds);
        }

        /// <summary>Formats a countdown as m:ss, rounding up so the display reaches 0:00 only when the phase ends.</summary>
        public static string FormatCountdown(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0)
            {
                seconds = 0;
            }

            var whole = (long)Math.Ceiling(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
