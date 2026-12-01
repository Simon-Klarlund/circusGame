using System;
using CircusGame.Coupling;

namespace CircusGame.Progress
{
    /// <summary>The English text of new seasons and trophies (issue #10). Free to rewrite.</summary>
    public static class SeasonTexts
    {
        public const string StartButton = "Start a new season";

        public const string WaitingForHost = "The host can start a new season from this screen.";

        public const string NewSeasonPitch =
            "The baron is back with a new deal and a new loan. You start broke in Braila again, and word has spread: the audiences expect more now.";

        public const string KeptLine = "You keep your cosmetics, the truck's paint job, your looks, your gear and your trophies.";

        public const string ShelfTitle = "Trophy shelf";

        public static string SeasonName(int number) => $"Season {number}";

        /// <summary>One line on how much harder this season's audience is. Empty in the first season.</summary>
        public static string Difficulty(int seasonNumber, AudienceDifficulty difficulty)
        {
            if (difficulty.IsNormal)
            {
                return string.Empty;
            }

            var fewer = (int)Math.Round(difficulty.FillDrop * 100.0);
            return $"{SeasonName(seasonNumber)}: harder audiences. {fewer} % fewer seats fill, and the crowd starts colder and gets bored faster.";
        }

        /// <summary>The cups line, like "Season cups: 2".</summary>
        public static string Cups(int finishedSeasons) => $"Season cups: {Math.Max(0, finishedSeasons)}";

        public static string NewTrophy(Trophy trophy) => $"New trophy: {Name(trophy)}!";

        public static string Name(Trophy trophy)
        {
            switch (trophy)
            {
                case Trophy.DebtFree: return "Debt Free";
                case Trophy.FirstTry: return "First Try";
                case Trophy.HatTrick: return "Hat Trick";
                case Trophy.Veteran: return "Old Hands";
                case Trophy.Headliner: return "Headliner";
                default: return trophy.ToString();
            }
        }

        public static string Description(Trophy trophy, SeasonTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            switch (trophy)
            {
                case Trophy.DebtFree: return "Paid the tobacco baron off.";
                case Trophy.FirstTry: return "Won the finale with the first finale show.";
                case Trophy.HatTrick: return $"Finished {tuning.HatTrickSeasons} seasons.";
                case Trophy.Veteran: return $"Finished {tuning.VeteranSeasons} seasons.";
                case Trophy.Headliner: return $"Played {tuning.HeadlinerShows} successful shows over all finished seasons.";
                default: return string.Empty;
            }
        }
    }
}
