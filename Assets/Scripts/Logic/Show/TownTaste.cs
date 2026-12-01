using System;

namespace CircusGame.Show
{
    /// <summary>
    /// What one town's audience likes (#105, TA-1): one trick family it loves and one it finds a bit dull, with a
    /// Danish line for the boards. The tastes of all tour towns are in <see cref="For"/>.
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

        /// <summary>Danish, for example "Braila elsker røg, men er træt af skæg og buk."</summary>
        public string Line { get; }

        /// <summary>The taste's own multiplier for a trick: loved, dull or neutral.</summary>
        public float Multiplier(TrickType trick, AudienceTuning tuning)
        {
            if (IsNeutral)
            {
                return 1f;
            }

            var family = TrickFamilies.Of(trick);
            return family == Loves ? tuning.LovedMultiplier : family == Dull ? tuning.DullMultiplier : 1f;
        }

        /// <summary>The taste of a tour town by id; an unknown town is neutral.</summary>
        public static TownTaste For(string townId)
        {
            switch (townId)
            {
                case "braila": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Routine, "Braila elsker røg, men har set nok skæg og buk.");
                case "bukarest": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Smoke, "Bukarest vil se folk falde ned fra høje stiger. Røg er hverdag her.");
                case "sofia": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Ladder, "Sofia elsker scenen. En stige alene imponerer ingen.");
                case "beograd": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Routine, "Beograd vil have vovemod på stigen, ikke høflige buk.");
                case "sarajevo": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Stage, "Sarajevo elsker røgkunst. Gynger og trampoliner er for børn.");
                case "venedig": return new TownTaste(townId, TrickFamily.Routine, TrickFamily.Stage, "Venedig elsker elegance: skæg, positurer og et dybt buk.");
                case "budapest": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Smoke, "Budapest vil se trapez og gynger. Røgringe keder dem.");
                case "wien": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Ladder, "Wien elsker røg og magi. Stigehop er for bønder.");
                case "prag": return new TownTaste(townId, TrickFamily.Routine, TrickFamily.Ladder, "Prag vil have teater: skæg, buk og stil.");
                case "krakow": return new TownTaste(townId, TrickFamily.Ladder, TrickFamily.Routine, "Krakow vil se hop og flip fra toppen.");
                case "kaunas": return new TownTaste(townId, TrickFamily.Stage, TrickFamily.Routine, "Kaunas vil have hele scenen i brug.");
                case "aarhus": return new TownTaste(townId, TrickFamily.Smoke, TrickFamily.Routine, "Aarhus har set det hele. Røgen kan stadig overraske dem.");
                default: return new TownTaste(townId);
            }
        }
    }
}
