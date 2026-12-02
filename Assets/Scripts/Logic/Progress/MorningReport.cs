using System;
using System.Collections.Generic;

namespace CircusGame.Progress
{
    /// <summary>
    /// The morning board (docs/milestone-4.md, section 3; MB-1 to MB-4): what last night gave the day, how the crew is,
    /// and how far the crew is from leaving Braila, with one next step. English lines, built from <see cref="MorningFacts"/>.
    /// Immutable.
    /// </summary>
    public sealed class MorningReport
    {
        MorningReport(string title, IReadOnlyList<string> nightLines, IReadOnlyList<string> warnings, LeaveTownRequirement requirement, string nextStep)
        {
            Title = title;
            NightLines = nightLines;
            Warnings = warnings;
            Requirement = requirement;
            NextStep = nextStep;
        }

        /// <summary>"Morning · day N in Braila".</summary>
        public string Title { get; }

        /// <summary>What the night gave: dirty money and crew XP.</summary>
        public IReadOnlyList<string> NightLines { get; }

        /// <summary>Things to deal with today: tired crew, unpaid wages, players in the cell. Empty when all is well.</summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>The three requirements for leaving, with their English status lines.</summary>
        public LeaveTownRequirement Requirement { get; }

        /// <summary>The single next step towards leaving Braila (<see cref="BrailaNextStep"/>).</summary>
        public string NextStep { get; }

        public static MorningReport Build(MorningFacts facts)
        {
            if (facts == null)
            {
                throw new ArgumentNullException(nameof(facts));
            }

            var crewLevel = CrewLevels.LevelForXp(facts.CrewXp);
            var requirement = LeaveTownRequirement.ForBraila(facts.TruckLevel, crewLevel, facts.FirstPaymentMade);

            var night = new List<string>();
            if (facts.HasNight)
            {
                night.Add(NightMoneyLine(facts.NightDirtyChange));
                night.Add(facts.NightXpGained > 0
                    ? $"The crew earned {facts.NightXpGained} experience for the night's sales."
                    : "No experience tonight: the crew sold nothing.");
            }

            if (facts.HasNight && facts.ShowMissed)
            {
                night.Add("No show yesterday. A day without a show costs reputation.");
            }

            if (facts.Caught != null)
            {
                foreach (var caught in facts.Caught)
                {
                    night.Add(caught.FineLei > 0
                        ? $"{caught.Name} was caught by the police bear: goods taken, {BrailaNextStep.Lei(caught.FineLei)} fine paid."
                        : $"{caught.Name} was caught by the police bear: goods taken.");
                }
            }

            night.Add($"Wallet: {BrailaNextStep.Lei(facts.CleanLei)} clean, {BrailaNextStep.Lei(facts.DirtyLei)} dirty.");

            var warnings = new List<string>();
            if (facts.TiredCrew != null && facts.TiredCrew.Count > 0)
            {
                var names = string.Join(", ", facts.TiredCrew);
                warnings.Add(facts.TiredCrew.Count == 1
                    ? $"{names} is tired and works slower. Coffee from the phone helps."
                    : $"Tired: {names}. They work slower. Coffee from the phone helps.");
            }

            if (facts.WagesDue > 0)
            {
                warnings.Add($"The crew is waiting for wages: {facts.WagesDue} points in cigarettes. The host pays with J.");
            }

            if (facts.JailedPlayers > 0)
            {
                warnings.Add(facts.JailedPlayers == 1
                    ? "A player is in the cell until noon and can't perform before then. Bail: K (100 dirty lei)."
                    : $"{facts.JailedPlayers} players are in the cell until noon. Bail: K (100 dirty lei each).");
            }

            var next = BrailaNextStep.For(requirement, facts.CleanLei, facts.DirtyLei, facts.NextPaymentLei, facts.TruckPriceLei, facts.CrewXp);
            return new MorningReport($"Morning · day {facts.DayNumber} in Braila", night, warnings, requirement, next);
        }

        static string NightMoneyLine(long change)
        {
            if (change > 0)
            {
                return $"The night earned {BrailaNextStep.Lei(change)} in dirty money.";
            }

            return change < 0
                ? $"The night cost {BrailaNextStep.Lei(-change)} in dirty money (purchases, fines or bail)."
                : "The night earned no dirty money.";
        }
    }
}
