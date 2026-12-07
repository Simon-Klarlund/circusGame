using System;

namespace CircusGame.Show
{
    /// <summary>
    /// What one town's audience likes (#105, TA-1): one trick family it loves and one it finds a bit dull, with a
    /// line for the boards. The tastes of all tour towns are in <see cref="For"/>.
    /// </summary>
    public sealed class TownTaste
    {
        public TownTaste(string townId, TrickFamily loves, TrickFamily dull, string line)
        {
            if (loves == dull)
            {
                throw new ArgumentException("A town can't love and find the same family dull.", nameof(dull));
            }

            TownId = townId ?? string.Empty;
            Loves = loves;
            Dull = dull;
            Line = line ?? string.Empty;
        }

        TownTaste(string townId)
        {
            TownId = townId ?? string.Empty;
            IsNeutral = true;
            Line = string.Empty;
        }

        /// <summary>True for a town with no taste on record: every trick counts the same.</summary>
        public bool IsNeutral { get; }

        public string TownId { get; }
        public TrickFamily Loves { get; }
        public TrickFamily Dull { get; }

        /// <summary>Player-facing (English, CH-1), for example "Braila loves smoke, but has seen enough beard and bowing."</summary>
        public string Line { get; }

        /// <summary>The taste's own multiplier for a trick: loved, dull or neutral.</summary>
        public float Multiplier(TrickType trick, AudienceTuning tuning)
        {
            if (IsNeutral)
            {
                return 1f;
            }

            return Multiplier(TrickFamilies.Of(trick), tuning);
        }

        /// <summary>The taste's multiplier for a whole trick family (a planned move, SP-4).</summary>
        public float Multiplier(TrickFamily family, AudienceTuning tuning)
        {
            if (IsNeutral)
            {
                return 1f;
            }

            return family == Loves ? tuning.LovedMultiplier : family == Dull ? tuning.DullMultiplier : 1f;
        }

        /// <summary>The taste of a tour town by id; an unknown town is neutral.</summary>
        public static TownTaste For(string townId)
        {
            switch (townId)
            {
                case "braila": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Routine, "Braila loves smoke, but has seen enough beard and bowing.");
                case "bukarest": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Smoke, "Bucharest wants to see people fall off tall ladders. Smoke is everyday stuff here.");
                case "sofia": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Ladder, "Sofia loves the stage. A ladder alone impresses nobody.");
                case "beograd": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Routine, "Belgrade wants daring on the ladder, not polite bows.");
                case "sarajevo": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Stage, "Sarajevo loves smoke art. Swings and trampolines are for children.");
                case "venedig": return new TownTaste(townId, TrickFamily.Routine, TrickFamily.Stage, "Venice loves elegance: beards, poses and a deep bow.");
                case "budapest": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Smoke, "Budapest wants trapeze and swings. Smoke rings bore them.");
                case "wien": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Ladder, "Vienna loves smoke and magic. Ladder jumps are for peasants.");
                case "prag": return new TownTaste(townId, TrickFamily.Routine, TrickFamily.Ladder, "Prague wants theatre: beards, bows and style.");
                case "krakow": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Routine, "Krakow wants jumps and flips from the top.");
                case "kaunas": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Routine, "Kaunas wants the whole stage in use.");
                case "aarhus": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Routine, "Aarhus has seen it all. Smoke can still surprise them.");
                default: return new TownTaste(townId);
            }
        }
    }
}
