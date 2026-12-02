using CircusGame.Economy;

namespace CircusGame.Manual
{
    /// <summary>
    /// "VIOREL'S RULES FOR NOT LOSING MY MONEY" (LOT-2): the game's rules as a greasy, crumpled booklet in the truck's
    /// glovebox, at most five pages, mostly drawings. English player text (CH-1).
    /// </summary>
    public static class ViorelManual
    {
        public const string Title = "VIOREL'S RULES FOR NOT LOSING MY MONEY";
        public const string ItemName = "Viorel's book";

        public static readonly ManualPage[] Pages =
        {
            new ManualPage("RULE 1: YOU OWE ME", ManualDoodle.Debt, new[]
            {
                $"{BrailaEconomy.TotalDebtLei:N0} lei. Not {BrailaEconomy.TotalDebtLei - 1:N0}.",
                "First payment before you leave Braila.",
                "Pay with CLEAN money. Dirty money makes me sad.",
            }),
            new ManualPage("RULE 2: DAY AND NIGHT", ManualDoodle.DayAndNight, new[]
            {
                "DAY: the circus. People clap, people pay.",
                "NIGHT: the back room. You roll. You pack. Quietly.",
                "Sleep when everybody sleeps. Not before.",
            }),
            new ManualPage("RULE 3: HOW MONEY HAPPENS", ManualDoodle.Money, new[]
            {
                "Shows sell tickets = clean money.",
                "Cigarettes sold in town = dirty money.",
                "The show washes the dirty money. Then it comes to ME.",
            }),
            new ManualPage("RULE 4: HIRE PEOPLE", ManualDoodle.Hiring, new[]
            {
                "More freaks = better show.",
                "More hands = more cigarettes.",
                "They want wages. In cigarettes. Don't ask me why.",
            }),
            new ManualPage("RULE 5: DON'T GET CAUGHT", ManualDoodle.DontGetCaught, new[]
            {
                "The police bear walks at night. Don't carry cigarettes past him.",
                "Jail = no show = no money = Viorel angry.",
                "If you get caught, you don't know me.",
            }),
        };

        public static int PageCount => Pages.Length;

        /// <summary>The page index clamped to the book.</summary>
        public static int Clamp(int page) => page < 0 ? 0 : page >= Pages.Length ? Pages.Length - 1 : page;
    }
}
