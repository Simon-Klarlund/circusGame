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
        public const string ObjectiveHint = "Follow the road into town. Everyone else: enjoy the view.";

        /// <summary>The big line when the truck reaches the lot.</summary>
        public const string ArrivedTitle = "Braila";

        /// <summary>The small line when the truck reaches the lot.</summary>
        public const string ArrivedBody = "An empty lot on the edge of town. Time to build a circus.";

        static readonly string[] k_Cards =
        {
            ChapterTitle,
            "A river port on the Danube. Cranes, pigeons, a clock tower nobody has wound in years.",
            "You owe a tobacco baron more money than this truck is worth. Probably more than you are worth.",
            "Somewhere out here there is an empty lot, a bearded lady looking for work, and a town that hasn't seen a circus in a long time.",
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
