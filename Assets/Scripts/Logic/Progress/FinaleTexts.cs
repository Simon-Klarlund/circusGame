namespace CircusGame.Progress
{
    /// <summary>The English text of the finale (FN-4, FN-5). Free to rewrite.</summary>
    public static class FinaleTexts
    {
        public const string Title = "The Finale";

        public const string Intro =
            "Last stop on the tour. The tobacco baron himself is in the front row. Give him a successful show and he'll accept the final payment.";

        /// <summary>Said until Aarhus exists as a town (FN-6): the finale is played in the tent the crew has.</summary>
        public const string StandInTown = "Aarhus isn't built yet, so the finale is played in the tent you have.";

        public const string EndTitle = "The debt is paid!";

        public static readonly string[] Epilogue =
        {
            "The baron counts the notes twice, licks his thumb and stands up. \"We're even,\" he says, and leaves before the crowd has finished clapping.",
            "Stefan Lazar lights a cigarette with the baron's last receipt and blows a smoke ring that hangs over the ring for the rest of the evening.",
            "The truck is yours, the tent is yours, and the factory in the back room has no debt to pay off. You decide the next tour yourselves.",
        };

        public const string Credits = "Circus & Cigarettes · made by Peter and Simown";

        /// <summary>The phone's status line for the finale.</summary>
        public static string Status(FinaleRun finale)
        {
            if (finale == null)
            {
                return string.Empty;
            }

            switch (finale.Phase)
            {
                case FinalePhase.WaitingForShow:
                    return finale.ShowsFailed == 0
                        ? "The baron is waiting for the finale show. Put on a successful show today."
                        : $"The baron was not impressed ({finale.ShowsFailed} failed finale shows). Try again tomorrow.";
                case FinalePhase.ShowWon:
                    return "The baron clapped! Pay the last instalment in clean money to go free.";
                default:
                    return "The debt is paid. You're free.";
            }
        }
    }
}
