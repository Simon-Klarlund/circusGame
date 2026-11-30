using System.Collections.Generic;

namespace CircusGame.Intro
{
    /// <summary>The intro's Danish text: Stefan's opening talk, the objective lines and the first night's back room tour.</summary>
    public static class IntroDialogue
    {
        public const string Speaker = "Stefan Lazar";

        public static readonly IReadOnlyList<IntroLine> Opening = new[]
        {
            new IntroLine("Nåh, dér kom I da. Jeg er Stefan Lazar. Ja, skægget er ægte. Nej, I må ikke trække i det."),
            new IntroLine("Den rustne bunke dér er min lastbil. Den lugter af gammel røg og våd hund, og den er alt, jeg ejer. Så den hedder 'hjemme'."),
            new IntroLine("Vi skylder en tobaksbaron en bunke penge. Han smilede, da han gav os dem. Det er aldrig et godt tegn. Vi betaler af i hver by, og sidste rate er i Aarhus."),
            new IntroLine("Showet giver ry. Folk klapper, folk fortæller det videre, og ingen stiller dumme spørgsmål."),
            new IntroLine("Natten giver penge. Når teltet er lukket, bliver ringen til cigaretfabrik. Ikke et ord til bjørnen."),
            new IntroLine("Okay, jeg tager med jer. Kom, så viser jeg jer teltet."),
        };

        public static readonly IReadOnlyList<IntroLine> Tour = new[]
        {
            new IntroLine("Velkommen i bagrummet. Her bliver teltet til fabrik, så snart publikum er gået hjem. Følg mig rundt.", IntroLocation.BackRoom),
            new IntroLine("Tobakshylden. Tag en håndfuld og lad være med at spørge, hvor den kommer fra.", IntroLocation.TobaccoShelf),
            new IntroLine("Blandebordet. Tobak i skålen, krydderier fra krukkerne. Kirsebær er sikkert. Troldmandsstøv er en idé.", IntroLocation.BlendingTable),
            new IntroLine("Rullebordet. Rul pænt. Dårlige cigaretter falder fra hinanden, og dem ryger ingen.", IntroLocation.RollingTable),
            new IntroLine("Pakkeholderen. Pak dem, læg dem i lastbilens hemmelige kasse, og sælg dem ved dropsteder i byen. Så kommer pengene ind.", IntroLocation.PackHolder),
            new IntroLine("Det var hele herligheden. Showet tager ry, natten tager penge. Bagefter: i seng, før bjørnen kommer forbi."),
        };

        public const string JoinedText = "Stefan Lazar er med i holdet";

        public const string ObjectiveArrive = "Find Stefans rustne lastbil i udkanten af byen";
        public const string ObjectiveTalk = "Tal med Stefan Lazar (E)";
        public const string ObjectiveGoToTent = "Gå hen til teltet og prep-rummet";
        public const string ObjectiveWaitForNight = "Lav dagens show. Når natten falder på, viser Stefan bagrummet";
        public const string ObjectiveTourWalk = "Følg Stefan rundt i bagrummet";
    }
}
