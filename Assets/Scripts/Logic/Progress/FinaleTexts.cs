namespace CircusGame.Progress
{
    /// <summary>The Danish text of the finale (FN-4, FN-5). Free to rewrite.</summary>
    public static class FinaleTexts
    {
        public const string Title = "Finalen";

        public const string Intro =
            "Sidste stop på touren. Tobaksbaronen sidder selv på første række. Giv ham et vellykket show, så tager han imod den sidste betaling.";

        /// <summary>Said until Aarhus exists as a town (FN-6): the finale is played in the tent the crew has.</summary>
        public const string StandInTown = "Aarhus er ikke bygget endnu, så finalen spilles i teltet, I har.";

        public const string EndTitle = "Gælden er betalt!";

        public static readonly string[] Epilogue =
        {
            "Baronen tæller sedlerne to gange, slikker på tommelfingeren og rejser sig. \"Vi er kvit,\" siger han og går, før publikum er færdige med at klappe.",
            "Stefan Lazar tænder en cigaret med baronens sidste kvittering og blæser en røgring, der hænger over manegen resten af aftenen.",
            "Lastbilen er jeres, teltet er jeres, og fabrikken i baglokalet har ingen gæld at betale af på. Næste tour bestemmer I selv.",
        };

        public const string Credits = "Circus & Cigarettes · lavet af Peter og Simown";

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
                        ? "Baronen venter på finaleshowet. Lav et vellykket show i dag."
                        : $"Baronen var ikke imponeret ({finale.ShowsFailed} mislykkede finaleshow). Prøv igen i morgen.";
                case FinalePhase.ShowWon:
                    return "Baronen klappede! Betal den sidste rate med rene penge for at blive fri.";
                default:
                    return "Gælden er betalt. I er frie.";
            }
        }
    }
}
