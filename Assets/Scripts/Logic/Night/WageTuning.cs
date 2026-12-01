namespace CircusGame.Night
{
    /// <summary>
    /// Every number of the crew's cigarette wages (#36, WG-1 to WG-8) in one place, so they can be retuned after a
    /// playtest. Wages are counted in "wage points": a normal cigarette is worth 1 point, a good one
    /// (<see cref="GoodQualityFrom"/>) is worth <see cref="GoodCigarettePoints"/>. All numbers are guesses.
    /// </summary>
    public static class WageTuning
    {
        /// <summary>Stefan asks for little, so a solo crew can always pay her: 2 points is 2 ordinary cigarettes or 1 good one.</summary>
        public const int StefanWage = 2;

        public const int MouseWage = 3;
        public const int BlindManWage = 4;
        public const int SnakeManWage = 4;

        /// <summary>From this quality the crew counts a cigarette as the good stuff.</summary>
        public const int GoodQualityFrom = 70;

        public const int NormalCigarettePoints = 1;
        public const int GoodCigarettePoints = 2;

        /// <summary>Unpaid mornings in a row before a crew member is grumpy (as long as they are still unpaid).</summary>
        public const int GrumpyFrom = 1;

        /// <summary>Unpaid mornings in a row before a crew member refuses to work until paid.</summary>
        public const int StrikeFrom = 3;

        /// <summary>Grumpy crew work 20 % slower.</summary>
        public const float GrumpySpeed = 0.8f;

        /// <summary>Quality points a grumpy crew member loses on each cigarette.</summary>
        public const int GrumpyQualityPenalty = 8;

        /// <summary>Grumpy crew tire this much faster at a post.</summary>
        public const float GrumpyFatigueFactor = 1.5f;
    }
}
