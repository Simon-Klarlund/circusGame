using CircusGame.Economy;

namespace CircusGame.Travel
{
    /// <summary>
    /// English lines for the arrival in Braila at the start of a new game (CH-1, CH-3): the cards over the city
    /// cutscene, the first mission's objective and the title card when the crew rolls onto the circus lot.
    /// </summary>
    public static class ArrivalCaptions
    {
        /// <summary>The chapter title shown first and on the arrival card.</summary>
        public const string ChapterTitle = "Chapter 1: Braila";

        /// <summary>The first mission, shown at the top while driving in.</summary>
        public const string Objective = "Drive to the circus lot";

        /// <summary>The small line under the objective while driving in.</summary>
        public const string ObjectiveHint = "Drive west down the boulevard, then north up the lane to the lot. Everyone else: enjoy the view.";

        /// <summary>The big line when the truck reaches the lot.</summary>
        public const string ArrivedTitle = "Braila";

        /// <summary>The small line when the truck reaches the lot.</summary>
        public const string ArrivedBody = "An empty lot on the edge of town. Time to build a circus.";

        // AR-3: the cutscene explains the game in five poster cards.
        static readonly string[] k_Cards =
        {
            ChapterTitle,
            $"You owe Uncle Viorel {BrailaEconomy.TotalDebtLei:N0} lei.",
            "By day, you run a circus.",
            "By night, you roll cigarettes.",
            "Pay him back. Then take the show on the road\u2026 and become the greatest circus on Earth.",
        };

        /// <summary>How many caption cards the arrival cutscene shows.</summary>
        public static int CardCount => k_Cards.Length;

        /// <summary>The card to show <paramref name="seconds"/> into the cutscene, or -1 outside it.</summary>
        public static int CardIndexAt(float seconds)
        {
            if (seconds < 0f || seconds >= RoadTripTuning.CutsceneSeconds)
            {
                return -1;
            }

            var index = (int)(seconds / (RoadTripTuning.CutsceneSeconds / k_Cards.Length));
            return index < k_Cards.Length ? index : k_Cards.Length - 1;
        }

        /// <summary>The text of caption card <paramref name="index"/>.</summary>
        public static string Card(int index) => k_Cards[index];
    }
}
