namespace CircusGame.Onboarding
{
    /// <summary>
    /// The English text of every onboarding hint (OB-3). The hints explain why and what next; the existing prompts
    /// (back room HUD, rolling panel, show prompts) already say which key does what at the station, so the hints
    /// don't repeat them. Edit freely.
    /// </summary>
    public static class HintCatalog
    {
        public const string Footer = "F1: got it · F2: turn off all tips";

        public static HintText Get(HintId id)
        {
            switch (id)
            {
                case HintId.Phone:
                    return new HintText("The phone",
                        "Press Tab for the phone. It has the shop (clean money), the map and the debt to the tobacco baron. Everything you buy is shared by the whole team.");
                case HintId.ShowSignUp:
                    return new HintText("Today's show",
                        "Go to the signs in the tent and become a performer (max 2) or a judge. The host starts the show. There's only one show a day, and it locks in the last 3 minutes of the day.");
                case HintId.PrepRoom:
                    return new HintText("The prep room",
                        "Grab the ladder and your tools before time runs out. Packs from the night sit on the show shelf, and if you smoke up here, the effect lasts the whole act.");
                case HintId.Performer:
                    return new HintText("You're performing",
                        "Follow Stefan's cards. She holds the ladder: climb up, then pose, flip, blow smoke rings and jump through them. The happier the crowd, the more fame.");
                case HintId.Judge:
                    return new HintText("You're a judge",
                        "Give points with scroll and show the card with left click. Clap (C), boo (B), drink (hold R) and throw with right click. The crowd gives a grade too.");
                case HintId.ShowResults:
                    return new HintText("After the show",
                        "The show earns fame and clean ticket money. The host can launder the night's dirty money at the day board (L), but only up to the day's cap.");
                case HintId.NightFactory:
                    return new HintText("The night",
                        "The caravan is now a factory: tobacco from the shelf, blend in the bowl, roll at the rolling table, pack 10 matching ones in the pack holder, and sell. The night earns dirty money.");
                case HintId.Blending:
                    return new HintText("Blends",
                        "The jars give the blend flavor and effect: cherry is safe, chili and wizard dust are wilder. Good tobacco and good rolling fetch a higher price.");
                case HintId.Rolling:
                    return new HintText("Rolling",
                        "A calm pace and the right amount of tobacco give top quality. Too fast tears the paper, too much tobacco spills out. Esc gives up without wasting anything.");
                case HintId.Selling:
                    return new HintText("Sell the pack",
                        "Sell packs at drop-off points around town (the bakery, the church, the bridge), or put them in the truck's hidden crate (E at the tailgate). Each customer only wants so many per night.");
                case HintId.Crew:
                    return new HintText("The crew",
                        "Say \"Come along\" at the bunks, and put the crew at a station so they work on their own. They get tired, so send them back to bed. Hire new crew on the phone.");
                case HintId.PoliceBear:
                    return new HintText("The police bear",
                        "The bear patrols at night. If you get caught, you sit in the cell until noon and miss the day's show. Keep your distance.");
                case HintId.Sleep:
                    return new HintText("Bedtime",
                        "Press Z to sleep when you're done. The night ends early when everyone is asleep.");
                case HintId.Wages:
                    return new HintText("Payday",
                        "In the morning the crew wants wages in packs. The host pays with J. Unpaid crew go on strike.");
                case HintId.BaronDebt:
                    return new HintText("The tobacco baron",
                        "The debt is paid in instalments on the phone (Tab, Debt and departure). To leave Braila the truck must reach level 2, the crew level 3, and the first instalment must be paid.");
                default:
                    return null;
            }
        }
    }
}
