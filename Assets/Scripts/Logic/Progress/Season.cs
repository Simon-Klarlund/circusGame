using System;
using System.Collections.Generic;
using CircusGame.Coupling;

namespace CircusGame.Progress
{
    /// <summary>
    /// New seasons after the finale (issue #10, NS-1 to NS-7). When the baron is paid off the season is finished: the
    /// crew earns a season cup and any milestone <see cref="Trophy"/> it reached. The host can then start the next
    /// season, which starts the money story over in Braila (<see cref="Keeps"/> says what stays) with a harder
    /// audience (<see cref="Difficulty"/>). The cups, trophies and career numbers are the crew's shelf and are kept
    /// across seasons; the season number belongs to the session. Plain C#; the server owns the real one (see
    /// <c>BrailaProgressNetwork</c>) and clients keep a copy through <see cref="SetState"/>.
    /// </summary>
    public sealed class Season
    {
        /// <summary>Seasons stop counting here, so the number fits a message and a label.</summary>
        public const int MaxSeason = 99;

        readonly SeasonTuning m_Tuning;
        readonly TrophyCase m_Trophies = new TrophyCase();

        public Season(SeasonTuning tuning = null)
        {
            m_Tuning = tuning ?? new SeasonTuning();
        }

        /// <summary>Raised after anything in the season or the shelf changed.</summary>
        public event Action Changed;

        public SeasonTuning Tuning => m_Tuning;

        /// <summary>The season being played, 1 in a new session.</summary>
        public int Number { get; private set; } = 1;

        /// <summary>True once this season's finale is paid off; the next season can start.</summary>
        public bool IsFinished { get; private set; }

        /// <summary>Seasons finished so far: one cup each (NS-5).</summary>
        public int FinishedSeasons { get; private set; }

        /// <summary>Successful shows over all finished seasons.</summary>
        public int CareerShowsWon { get; private set; }

        /// <summary>The milestone trophies. Read it, don't change it.</summary>
        public TrophyCase Trophies => m_Trophies;

        /// <summary>This season's audience.</summary>
        public AudienceDifficulty Difficulty => DifficultyFor(Number, m_Tuning);

        /// <summary>
        /// The audience of a season (NS-3): normal in season 1, then a little harder each season up to the caps in
        /// <see cref="SeasonTuning"/>.
        /// </summary>
        public static AudienceDifficulty DifficultyFor(int seasonNumber, SeasonTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            var steps = Math.Max(0, seasonNumber - 1);
            if (steps == 0)
            {
                return AudienceDifficulty.Normal;
            }

            return new AudienceDifficulty(
                Math.Min(tuning.MaxFillDrop, steps * tuning.FillDropPerSeason),
                Math.Min(tuning.MaxStartHypeDrop, steps * tuning.StartHypeDropPerSeason),
                Math.Min(tuning.MaxExtraIdle, steps * tuning.ExtraIdlePerSeason));
        }

        /// <summary>
        /// What a new season keeps (NS-2): the cosmetics, the truck's styling, each player's look and the trophies, and
        /// for now the gear too (NS-4). The debt, the money, the crew level and the run (reputation, day) start over.
        /// </summary>
        public static bool Keeps(SeasonPart part)
        {
            switch (part)
            {
                case SeasonPart.Cosmetics:
                case SeasonPart.TruckStyling:
                case SeasonPart.CharacterLooks:
                case SeasonPart.Trophies:
                case SeasonPart.Gear:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Server: the baron is paid off. Hands out this season's cup and any new milestone trophies, and returns the new
        /// trophies. Does nothing and returns an empty list if this season is already finished.
        /// </summary>
        /// <param name="showsWon">Successful shows in this season, the finale shows included.</param>
        /// <param name="finaleShowsFailed">Finale shows that failed before the one that won.</param>
        public IReadOnlyList<Trophy> Finish(int showsWon, int finaleShowsFailed)
        {
            var earned = new List<Trophy>();
            if (IsFinished)
            {
                return earned;
            }

            IsFinished = true;
            FinishedSeasons = Math.Min(MaxSeason, FinishedSeasons + 1);
            CareerShowsWon = SafeAdd(CareerShowsWon, Math.Max(0, showsWon));

            Earn(Trophy.DebtFree, true, earned);
            Earn(Trophy.FirstTry, finaleShowsFailed <= 0, earned);
            Earn(Trophy.HatTrick, FinishedSeasons >= m_Tuning.HatTrickSeasons, earned);
            Earn(Trophy.Veteran, FinishedSeasons >= m_Tuning.VeteranSeasons, earned);
            Earn(Trophy.Headliner, CareerShowsWon >= m_Tuning.HeadlinerShows, earned);

            Changed?.Invoke();
            return earned;
        }

        /// <summary>Server: moves to the next season. Returns false unless this one is finished.</summary>
        public bool TryStartNext()
        {
            if (!IsFinished || Number >= MaxSeason)
            {
                return false;
            }

            Number++;
            IsFinished = false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>A new session starts in season 1 with the shelf it has (NS-6).</summary>
        public void StartSession()
        {
            SetState(1, false, FinishedSeasons, CareerShowsWon, m_Trophies.Mask);
        }

        /// <summary>Takes over a saved shelf (finished seasons, career shows and trophies) without touching the season.</summary>
        public void LoadShelf(int finishedSeasons, int careerShowsWon, uint trophyMask)
        {
            SetState(Number, IsFinished, finishedSeasons, careerShowsWon, trophyMask);
        }

        /// <summary>Clients: takes over the state the host sent.</summary>
        public void SetState(int number, bool isFinished, int finishedSeasons, int careerShowsWon, uint trophyMask)
        {
            var clampedNumber = Math.Max(1, Math.Min(MaxSeason, number));
            var finished = Math.Max(0, Math.Min(MaxSeason, finishedSeasons));
            var shows = Math.Max(0, careerShowsWon);
            var oldMask = m_Trophies.Mask;
            m_Trophies.Restore(trophyMask);
            if (clampedNumber == Number && isFinished == IsFinished && finished == FinishedSeasons && shows == CareerShowsWon &&
                oldMask == m_Trophies.Mask)
            {
                return;
            }

            Number = clampedNumber;
            IsFinished = isFinished;
            FinishedSeasons = finished;
            CareerShowsWon = shows;
            Changed?.Invoke();
        }

        void Earn(Trophy trophy, bool reached, List<Trophy> earned)
        {
            if (reached && m_Trophies.TryAdd(trophy))
            {
                earned.Add(trophy);
            }
        }

        static int SafeAdd(int a, int b) => b > int.MaxValue - a ? int.MaxValue : a + b;
    }
}
