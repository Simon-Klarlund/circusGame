using System;

namespace CircusGame.Coupling
{
    /// <summary>
    /// What a show sells at the door (docs/milestone-4.md, section 4): seats × fill × ticket price, paid as clean
    /// money. The fill comes from Braila's reputation. The audience pays at the entrance, so a bad show sells as
    /// many tickets as a good one; only the reputation suffers. This is the only ticket formula in the game; the
    /// show's result board shows what <c>RunDirector</c> paid.
    /// </summary>
    public static class TicketSales
    {
        /// <summary>Seats in the tent with the given number of extra benches from the phone shop.</summary>
        public static int Seats(int extraBenches, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            return tuning.BaseSeats + Math.Max(0, extraBenches) * tuning.SeatsPerBench;
        }

        /// <summary>
        /// Share of the seats that fill: <see cref="CouplingTuning.MinFill"/> at 1 star up to
        /// <see cref="CouplingTuning.MaxFill"/> at 5, linear in between.
        /// </summary>
        public static double FillRate(double reputation, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            var span = tuning.MaxReputation - tuning.MinReputation;
            var t = span > 0 ? (Clamp(reputation, tuning.MinReputation, tuning.MaxReputation) - tuning.MinReputation) / span : 1.0;
            return tuning.MinFill + (tuning.MaxFill - tuning.MinFill) * t;
        }

        /// <summary>
        /// The fill with a promotion on top (#85, TM-6): the reputation's fill plus <paramref name="fillBonus"/>, never above
        /// <see cref="CouplingTuning.MaxFill"/>. A negative bonus counts as none.
        /// </summary>
        public static double FillRate(double reputation, double fillBonus, CouplingTuning tuning)
        {
            var fill = FillRate(reputation, tuning) + Math.Max(0.0, fillBonus);
            return Math.Min(fill, tuning.MaxFill);
        }

        /// <summary>How many come with a promotion's fill bonus: seats × fill, rounded down.</summary>
        public static int Audience(int seats, double reputation, double fillBonus, CouplingTuning tuning) =>
            Math.Max(0, (int)Math.Floor(Math.Max(0, seats) * FillRate(reputation, fillBonus, tuning) + 1e-9));

        /// <summary>
        /// How many come with a promotion's fill bonus in front of a season's harder audience (#10, NS-3): the fill
        /// with the bonus, then <see cref="AudienceDifficulty.ApplyFill"/>, × seats, rounded down.
        /// </summary>
        public static int Audience(int seats, double reputation, double fillBonus, AudienceDifficulty difficulty, CouplingTuning tuning) =>
            Math.Max(0, (int)Math.Floor(Math.Max(0, seats) * difficulty.ApplyFill(FillRate(reputation, fillBonus, tuning)) + 1e-9));

        /// <summary>
        /// The one audience number for a show (#351, #394): the people the pre-show let in when there are any
        /// (<paramref name="admitted"/> 0 or more, capped by the seats), otherwise the reputation fill. The run and the phone's forecast both use it.
        /// </summary>
        public static int ShowAudience(int seats, int admitted, double reputation, double fillBonus, AudienceDifficulty difficulty, CouplingTuning tuning) =>
            admitted >= 0 ? Math.Min(admitted, Math.Max(0, seats)) : Audience(seats, reputation, fillBonus, difficulty, tuning);

        /// <summary>How many come: seats × fill, rounded down (nobody comes in halves).</summary>
        public static int Audience(int seats, double reputation, CouplingTuning tuning)
        {
            // The small epsilon keeps 24 × 0.55 = 13.2 from becoming 13.1999... and a full 100 % from losing a seat.
            return Math.Max(0, (int)Math.Floor(Math.Max(0, seats) * FillRate(reputation, tuning) + 1e-9));
        }

        public static long SalesLei(int audience, CouplingTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            return (long)Math.Max(0, audience) * Math.Max(0, tuning.TicketPriceLei);
        }

        /// <summary>Ticket sales in lei for a show at this reputation with this many extra benches.</summary>
        public static long Calculate(double reputation, int extraBenches, CouplingTuning tuning) =>
            SalesLei(Audience(Seats(extraBenches, tuning), reputation, tuning), tuning);

        static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
    }
}
