namespace CircusGame.Pickpocket
{
    /// <summary>The English lines of the pickpocketing, shown in the placeholder HUD.</summary>
    public static class PickpocketTexts
    {
        public const string Prompt = "Hold E: Pickpocket";

        public const string NotNow = "You can only pickpocket by day, and not while performing or sitting in jail or the truck.";

        public const string NoticedSelf = "Thief! The crowd is yelling and the police bear is on the way!";

        public const string DailyCap = "You've tried enough for today. The crowd is gripping its wallets tight.";

        public const string AlreadyRobbed = "That pocket is already empty.";

        public const string Shout = "THIEF! Stop that thief!";

        public static string Stolen(int loot) => $"You lifted a wallet! +{loot} lei (dirty money).";

        public static string NoticedOther(string name) => $"{name} was seen with a hand in a pocket! The police bear has been called.";
    }
}
