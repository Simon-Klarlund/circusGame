namespace CircusGame.Travel
{
    /// <summary>
    /// The English player-facing lines of the road trip: the cutscene caption cards about the road and the tobacco
    /// baron, the objective lines and the reasons a trip can't start (VJ-2, VJ-4).
    /// </summary>
    public static class RoadTripCaptions
    {
        /// <summary>The big line on the arrival card.</summary>
        public const string ArrivedTitle = "Welcome to the next town";

        /// <summary>The small line on the arrival card.</summary>
        public const string ArrivedBody = "The next town comes after the demo";

        static readonly string[] k_Cards =
        {
            "Braila disappears in the rearview mirror. The truck rattles and nobody says a word.",
            "The first instalment is paid. The baron wrote 'thanks' on a napkin. None of you trusted it.",
            "It's a long way to Aarhus. The debt rides along, wherever you stop.",
            "The next town awaits. Maybe it welcomes you with open arms. Maybe not.",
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
                    return "Drive out of Braila: follow the road";
                case RoadTripPhase.Arriving:
                    return "Drive into the next town";
                default:
                    return null;
            }
        }

        /// <summary>Why the trip can't start, in English. Empty for <see cref="RoadTripStartResult.Ok"/>.</summary>
        public static string RefusalText(RoadTripStartResult result)
        {
            switch (result)
            {
                case RoadTripStartResult.NoCrew:
                    return "There's no crew to go with.";
                case RoadTripStartResult.NoDriver:
                    return "Someone has to sit at the wheel before you can drive.";
                case RoadTripStartResult.NotEveryoneSeated:
                    return "Everyone has to be in the truck (driver at the wheel, the rest on the bed) before you can drive.";
                case RoadTripStartResult.SomeoneInJail:
                    return "Someone is in jail. You're not leaving without the whole crew.";
                case RoadTripStartResult.AlreadyRunning:
                    return "The trip is underway. Close the phone and drive.";
                default:
                    return string.Empty;
            }
        }
    }
}
