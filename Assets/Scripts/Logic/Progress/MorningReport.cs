using System;
using System.Collections.Generic;

namespace CircusGame.Progress
{
    /// <summary>
    /// The morning board (docs/milestone-4.md, section 3; MB-1 to MB-4): what last night gave the day, how the crew is,
    /// and how far the crew is from leaving Braila, with one next step. Danish lines, built from <see cref="MorningFacts"/>.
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

        /// <summary>"Morgen · dag N i Braila".</summary>
        public string Title { get; }

        /// <summary>What the night gave: dirty money and crew XP.</summary>
        public IReadOnlyList<string> NightLines { get; }

        /// <summary>Things to deal with today: tired crew, unpaid wages, players in the cell. Empty when all is well.</summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>The three requirements for leaving, with their Danish status lines.</summary>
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
                    ? $"Crewet fik {facts.NightXpGained} erfaring for nattens salg."
                    : "Ingen erfaring i nat: crewet solgte ikke noget.");
            }

            night.Add($"Pungen: {BrailaNextStep.Lei(facts.CleanLei)} rene, {BrailaNextStep.Lei(facts.DirtyLei)} sorte.");

            var warnings = new List<string>();
            if (facts.TiredCrew != null && facts.TiredCrew.Count > 0)
            {
                var names = string.Join(", ", facts.TiredCrew);
                warnings.Add(facts.TiredCrew.Count == 1
                    ? $"{names} er træt og arbejder langsommere. Kaffe fra telefonen hjælper."
                    : $"Trætte: {names}. De arbejder langsommere. Kaffe fra telefonen hjælper.");
            }

            if (facts.WagesDue > 0)
            {
                warnings.Add($"Crewet venter på løn: {facts.WagesDue} point i cigaretter. Værten betaler med J.");
            }

            if (facts.JailedPlayers > 0)
            {
                warnings.Add(facts.JailedPlayers == 1
                    ? "En spiller sidder i cellen til middag og kan ikke optræde før. Kaution: K (100 sorte lei)."
                    : $"{facts.JailedPlayers} spillere sidder i cellen til middag. Kaution: K (100 sorte lei hver).");
            }

            var next = BrailaNextStep.For(requirement, facts.CleanLei, facts.DirtyLei, facts.NextPaymentLei, facts.TruckPriceLei, facts.CrewXp);
            return new MorningReport($"Morgen · dag {facts.DayNumber} i Braila", night, warnings, requirement, next);
        }

        static string NightMoneyLine(long change)
        {
            if (change > 0)
            {
                return $"Natten gav {BrailaNextStep.Lei(change)} sorte penge.";
            }

            return change < 0
                ? $"Natten kostede {BrailaNextStep.Lei(-change)} sorte penge (indkøb, bøder eller kaution)."
                : "Natten gav ingen sorte penge.";
        }
    }
}
