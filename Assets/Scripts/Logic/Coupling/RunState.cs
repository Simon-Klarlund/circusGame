using System;

namespace CircusGame.Coupling
{
    /// <summary>
    /// What the run remembers across day and night (docs/milestone-4.md, sections 3 to 5 and 10): the day number,
    /// whether today's show is played, Braila's reputation, today's ticket sales and what is left of today's
    /// laundering cap. Only one show a day (M4-8); a new day resets the show and the cap, and a day that ended without
    /// a show costs reputation. The server owns the real one (<c>RunDirector</c>); clients keep a copy filled with
    /// <see cref="Restore"/>.
    /// </summary>
    public sealed class RunState
    {
        readonly CouplingTuning m_Tuning;
        readonly TownReputation m_Towns;

        public RunState(CouplingTuning tuning)
        {
            m_Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            m_Towns = new TownReputation(tuning);
        }

        public CouplingTuning Tuning => m_Tuning;

        /// <summary>1 on the first day, 0 before the first morning.</summary>
        public int DayNumber { get; private set; }

        public bool ShowPlayedToday { get; private set; }

        /// <summary>The current town's reputation, 1.0 to 5.0.</summary>
        public double Reputation => TownModel.Reputation;

        /// <summary>The current town's reputation model.</summary>
        public ReputationModel ReputationModel => TownModel;

        /// <summary>Reputation per town on the tour (#104). Shows move only the current town.</summary>
        public TownReputation Towns => m_Towns;

        ReputationModel TownModel => m_Towns.Current;

        /// <summary>
        /// The season's audience (#10, NS-3): fewer of the seats fill. Normal in the first season. The server sets it
        /// with <see cref="SetDifficulty"/> when a season starts.
        /// </summary>
        public AudienceDifficulty Difficulty { get; private set; }

        public void SetDifficulty(AudienceDifficulty difficulty) => Difficulty = difficulty;

        /// <summary>Clean money today's show took at the door. 0 before the show.</summary>
        public long TicketSalesLei { get; private set; }

        public int Audience { get; private set; }

        public int Seats { get; private set; }

        public bool ShowSuccess { get; private set; }

        public int ShowStars { get; private set; }

        /// <summary>What is left of today's laundering cap. 0 when there is nothing to launder (no show, used, or night).</summary>
        public long LaunderCap { get; private set; }

        /// <summary>Dirty money laundered after today's show.</summary>
        public long LaunderedToday { get; private set; }

        /// <summary>True while the day board can launder: after today's show, until the host has pressed "Vask" or night falls.</summary>
        public bool LaunderOpen => LaunderCap > 0;

        /// <summary>
        /// Moves to a new day. Every day that ended without a show costs reputation, also days skipped entirely.
        /// Returns false and changes nothing if <paramref name="dayNumber"/> isn't later than the current day.
        /// </summary>
        public bool StartDay(int dayNumber)
        {
            if (dayNumber <= DayNumber)
            {
                return false;
            }

            if (DayNumber > 0)
            {
                var daysWithoutShow = (ShowPlayedToday ? 0 : 1) + (dayNumber - DayNumber - 1);
                for (var i = 0; i < daysWithoutShow; i++)
                {
                    TownModel.DayWithoutShow();
                }
            }

            DayNumber = dayNumber;
            ShowPlayedToday = false;
            TicketSalesLei = 0;
            Audience = 0;
            Seats = 0;
            ShowSuccess = false;
            ShowStars = 0;
            LaunderCap = 0;
            LaunderedToday = 0;
            return true;
        }

        /// <summary>
        /// The crew arrives in another town on the tour (#104): from now on shows and days without a show move that
        /// town's reputation. Returns false for an empty id or the town they are in.
        /// </summary>
        public bool ArriveIn(string townId) => m_Towns.ArriveIn(townId);

        /// <summary>Night falls: whatever is left of today's cap is lost (it can't be saved for tomorrow).</summary>
        public void CloseLaunderWindow()
        {
            LaunderCap = 0;
        }

        /// <summary>
        /// Whether the day clock must wait for the first show (#379, Peter 2 Dec 2026): day 1, no show played yet and the
        /// pre-show or the show is running. Night never starts before the first show has been played.
        /// </summary>
        public bool HoldsDayForFirstShow(bool firstShowRunning) => firstShowRunning && DayNumber == 1 && !ShowPlayedToday;

        /// <summary>Whether "Start show" may be pressed now (M4-8).</summary>
        public ShowStartLock StartLock(bool isDay, double secondsLeftInDay)
        {
            if (ShowPlayedToday)
            {
                return ShowStartLock.AlreadyPlayed;
            }

            if (!isDay)
            {
                return ShowStartLock.Night;
            }

            return secondsLeftInDay <= m_Tuning.ShowLockSecondsBeforeNight ? ShowStartLock.TooLate : ShowStartLock.Open;
        }

        /// <summary>
        /// Records today's show: sells the tickets at the reputation the show played at (posters add a star), opens
        /// the laundering cap and moves the reputation by the show's stars. A booked promotion adds its <c>fillBonus</c>
        /// to the fill (#85) without touching the reputation. Returns false and changes nothing if today's
        /// show is already played. <paramref name="admitted"/> (0 or more) is how many people the pre-show let in: then they
        /// are the audience, capped by the seats, instead of the reputation fill (#351).
        /// </summary>
        public bool TryRecordShow(int stars, bool success, int extraBenches, bool hasPosters, double fillBonus = 0.0, int admitted = -1)
        {
            if (ShowPlayedToday)
            {
                return false;
            }

            var playedAt = TownModel.ForNextShow(hasPosters);
            Seats = TicketSales.Seats(extraBenches, m_Tuning);
            Audience = admitted >= 0 ? Math.Min(admitted, Seats) : TicketSales.Audience(Seats, playedAt, fillBonus, Difficulty, m_Tuning);
            TicketSalesLei = TicketSales.SalesLei(Audience, m_Tuning);
            ShowSuccess = success;
            ShowStars = stars;
            LaunderCap = LaunderingModel.Cap(TicketSalesLei, success);
            LaunderedToday = 0;
            ShowPlayedToday = true;
            TownModel.RecordShow(stars);
            return true;
        }

        /// <summary>
        /// Uses today's cap: returns how much of <paramref name="requested"/> may be laundered with
        /// <paramref name="dirty"/> lei of dirty money, and closes the cap. The rest of the cap is lost, so there is one
        /// "Vask" per day. Returns 0 when the cap is already closed.
        /// </summary>
        public long Launder(long requested, long dirty)
        {
            if (!LaunderOpen)
            {
                return 0;
            }

            var amount = LaunderingModel.Clamp(requested, LaunderCap, dirty, m_Tuning);
            LaunderedToday = amount;
            LaunderCap = 0;
            return amount;
        }

        public RunSnapshot Snapshot() => new RunSnapshot(DayNumber, ShowPlayedToday, Reputation, TicketSalesLei, Audience, Seats,
            ShowSuccess, ShowStars, LaunderCap, LaunderedToday);

        /// <summary>Overwrites everything with the server's word (a client copying the server).</summary>
        public void Restore(RunSnapshot snapshot)
        {
            DayNumber = Math.Max(0, snapshot.DayNumber);
            ShowPlayedToday = snapshot.ShowPlayedToday;
            TownModel.Restore(snapshot.Reputation);
            TicketSalesLei = Math.Max(0, snapshot.TicketSalesLei);
            Audience = Math.Max(0, snapshot.Audience);
            Seats = Math.Max(0, snapshot.Seats);
            ShowSuccess = snapshot.ShowSuccess;
            ShowStars = snapshot.ShowStars;
            LaunderCap = Math.Max(0, snapshot.LaunderCap);
            LaunderedToday = Math.Max(0, snapshot.LaunderedToday);
        }
    }
}
