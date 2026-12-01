namespace CircusGame.Pickpocket
{
    /// <summary>The Danish lines of the pickpocketing, shown in the placeholder HUD.</summary>
    public static class PickpocketTexts
    {
        public const string Prompt = "Hold E: Lommetyveri";

        public const string NotNow = "Lommetyveri kan kun lade sig gøre om dagen, og ikke mens du optræder eller sidder i fængsel eller lastbilen.";

        public const string NoticedSelf = "Tyveri! Publikum råber, og politibjørnen er på vej!";

        public const string DailyCap = "Du har prøvet nok for i dag. Publikum holder godt fast i tegnebøgerne.";

        public const string AlreadyRobbed = "Den lomme er allerede tom.";

        public const string Shout = "TYV! Hold den tyv!";

        public static string Stolen(int loot) => $"Du tog en tegnebog! +{loot} lei (sorte penge).";

        public static string NoticedOther(string name) => $"{name} blev set med hånden i en lomme! Politibjørnen er tilkaldt.";
    }
}
