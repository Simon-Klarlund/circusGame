using System.Collections.Generic;

namespace CircusGame.Intro
{
    /// <summary>The intro's English text: Stefan's opening talk, the objective lines and the first night's back room tour.</summary>
    public static class IntroDialogue
    {
        public const string Speaker = "Stefan Lazar";

        public static readonly IReadOnlyList<IntroLine> Opening = new[]
        {
            new IntroLine("Well, there you are. I'm Stefan Lazar. Yes, the beard is real. No, you may not pull it."),
            new IntroLine("That rusty heap over there is my truck. It smells of old smoke and wet dog, and it's everything I own. So it's called 'home'."),
            new IntroLine("We owe a tobacco baron a pile of money. He smiled when he handed it over. That's never a good sign. We pay it off in every town, and the last instalment is in Aarhus."),
            new IntroLine("The show earns fame. People clap, people spread the word, and nobody asks stupid questions."),
            new IntroLine("The night earns money. When the tent is closed, the ring turns into a cigarette factory. Not a word to the bear."),
            new IntroLine("Okay, I'm coming with you. Come on, I'll show you the tent."),
        };

        public static readonly IReadOnlyList<IntroLine> Tour = new[]
        {
            new IntroLine("Welcome to the back room. This is where the tent turns into a factory as soon as the crowd goes home. Follow me.", IntroLocation.BackRoom),
            new IntroLine("The tobacco shelf. Grab a handful and don't ask where it comes from.", IntroLocation.TobaccoShelf),
            new IntroLine("The blending table. Tobacco in the bowl, spices from the jars. Cherry is safe. Wizard dust is an idea.", IntroLocation.BlendingTable),
            new IntroLine("The rolling table. Roll neatly. Bad cigarettes fall apart, and nobody smokes those.", IntroLocation.RollingTable),
            new IntroLine("The pack holder. Pack them, put them in the truck's secret crate, and sell them at drop-off points around town. That's how the money comes in.", IntroLocation.PackHolder),
            new IntroLine("That's the whole glorious thing. The show takes fame, the night takes money. Afterwards: bed, before the bear comes by."),
        };

        public const string JoinedText = "Stefan Lazar has joined the team";

        public const string ObjectiveArrive = "Find Stefan's rusty truck on the edge of town";
        public const string ObjectiveTalk = "Talk to Stefan Lazar (E)";
        public const string ObjectiveGoToTent = "Head to the tent and the prep room";
        public const string ObjectiveWaitForNight = "Do today's show. When night falls, Stefan shows you the back room";
        public const string ObjectiveTourWalk = "Follow Stefan around the back room";
    }
}
