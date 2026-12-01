namespace CircusGame.Travel
{
    /// <summary>
    /// The Danish player-facing lines of the road trip: the cutscene caption cards about the road and the tobacco
    /// baron, the objective lines and the reasons a trip can't start (VJ-2, VJ-4).
    /// </summary>
    public static class RoadTripCaptions
    {
        /// <summary>The big line on the arrival card.</summary>
        public const string ArrivedTitle = "Velkommen til næste by";

        /// <summary>The small line on the arrival card.</summary>
        public const string ArrivedBody = "Næste by kommer efter demoen";

        static readonly string[] k_Cards =
        {
            "Braila forsvinder i bakspejlet. Lastbilen rasler, og ingen siger noget.",
            "Første rate er betalt. Baronen skrev 'tak' på en serviet. Ingen af jer stolede på den.",
            "Der er langt til Aarhus. Gælden kører med, uanset hvor I stopper.",
            "Næste by venter. Måske tager den imod jer med åbne arme. Måske ikke.",
        };

        /// <summary>How many caption cards the cutscene shows.</summary>
        public static int CardCount => k_Cards.Length;

        /// <summary>The card to show <paramref name="seconds"/> into the cutscene, or -1 outside the cutscene.</summary>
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

        /// <summary>The objective line at the top of the screen for a driving phase, or null.</summary>
        public static string Objective(RoadTripPhase phase)
        {
            switch (phase)
            {
                case RoadTripPhase.Leaving:
                    return "Kør ud af Braila: følg vejen";
                case RoadTripPhase.Arriving:
                    return "Kør ind i den næste by";
                default:
                    return null;
            }
        }

        /// <summary>Why the trip can't start, in Danish. Empty for <see cref="RoadTripStartResult.Ok"/>.</summary>
        public static string RefusalText(RoadTripStartResult result)
        {
            switch (result)
            {
                case RoadTripStartResult.NoCrew:
                    return "Der er ingen crew til at tage afsted.";
                case RoadTripStartResult.NoDriver:
                    return "Nogen skal sidde ved rattet, før I kan køre.";
                case RoadTripStartResult.NotEveryoneSeated:
                    return "Alle skal sidde i lastbilen (fører ved rattet, resten på ladet), før I kan køre.";
                case RoadTripStartResult.SomeoneInJail:
                    return "Nogen sidder i fængsel. I kører ikke uden hele crewet.";
                case RoadTripStartResult.AlreadyRunning:
                    return "Turen er i gang. Luk telefonen og kør.";
                default:
                    return string.Empty;
            }
        }
    }
}
