namespace CircusGame.UI
{
    /// <summary>
    /// The cards the loading screen cycles through (UI-8 in docs/decision-tree.md): gameplay tips and comic
    /// "cigarette pack" warnings about the AD3 smoking diseases, taking turns. Danish, player-facing.
    /// </summary>
    public static class LoadingLines
    {
        /// <summary>Longest line the warning box fits on two rows at the 720 px reference.</summary>
        public const int MaxLength = 110;

        static readonly string[] s_Tips =
        {
            "Esc frigør musen, når du skal klikke på noget.",
            "G taber det, du har i hånden.",
            "Tab åbner telefonen. Butikken tager kun rene penge.",
            "O åbner omklædningen. Et godt skæg gør underværker.",
            "Om natten kan du sove med Z. Når alle sover, springes natten over.",
            "F3 viser billedhastigheden.",
            "Stefan Lazar har aldrig barberet sig. Ikke én eneste gang.",
            "Publikum elsker en stige, der vakler. Dommerne knap så meget.",
            "Dommerne har tomater. Hold øje med dem.",
            "Showet er det, folk ser. Fabrikken er det, I tjener.",
            "Sorte penge skal hvidvaskes, før butikken vil have dem.",
            "Lastbilen er rusten, men den kører. Som regel.",
            "Politibjørnen patruljerer om natten. Bær ikke rundt på smøger, når den kigger.",
        };

        static readonly string[] s_Warnings =
        {
            "Rygning giver grønt ansigt. Publikum elsker det. Din mor knap så meget.",
            "Rygning kan få tænderne til at falde ud midt i en saltomortale.",
            "Rygning giver en hæs stemme. Perfekt til at råbe \"Mine damer og herrer!\"",
            "Rygning giver rystende hænder. Hold dig fra knivkasteren.",
            "Rygning giver en rød, hævet næse. Klovnen bliver sur over, at du stjæler hans look.",
            "Rygning giver hostesky. Lægen siger, den snart får sit eget nummer i showet.",
            "Rygning kan gøre dig meget tyk. Kanonkuglen er stadig ledig.",
            "Rygning kan få øjnene til at bløde. Det tæller desværre ikke som et trick.",
            "Rygning får dig til at svede og tabe håret. Parykken hænger i omklædningen.",
            "Rygning giver et skævt ansigt. Til gengæld ser du altid lidt skeptisk ud.",
            "Rygning kan give dårlig mave. Hold dig tæt på et toilet. Meget tæt.",
        };

        public static int TipCount => s_Tips.Length;

        public static int WarningCount => s_Warnings.Length;

        public static string Tip(int index) => s_Tips[Wrap(index, s_Tips.Length)];

        public static string Warning(int index) => s_Warnings[Wrap(index, s_Warnings.Length)];

        /// <summary>
        /// The card shown in slot <paramref name="slot"/> of a loading screen that started at <paramref name="seed"/>:
        /// even slots are tips, odd slots are warnings, and each list walks on from the seed so a long load never
        /// repeats a line before the list runs out.
        /// </summary>
        public static string Card(int seed, int slot, out bool isWarning)
        {
            isWarning = Wrap(slot, 2) == 1;
            var step = slot / 2;
            return isWarning ? Warning(seed + step) : Tip(seed + step);
        }

        static int Wrap(int value, int length)
        {
            var result = value % length;
            return result < 0 ? result + length : result;
        }
    }
}
