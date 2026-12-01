namespace CircusGame.EasterEggs
{
    /// <summary>The short English lines of the easter-egg houses.</summary>
    public static class EasterEggLines
    {
        public static string Name(EasterEggHouse house)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return "The Owl House";
                case EasterEggHouse.HiddenPlate:
                    return "The Creaky House";
                default:
                    return "The Fortune Teller's House";
            }
        }

        /// <summary>What the player is told when the knock has this result.</summary>
        public static string For(EasterEggHouse house, EasterEggResult result)
        {
            switch (result)
            {
                case EasterEggResult.Granted:
                    return GrantedLine(house);
                case EasterEggResult.AlreadyClaimed:
                    return house == EasterEggHouse.FortuneTeller
                        ? "Fortune teller: \"I've already seen your future. It was boring. Now go.\""
                        : "Only an old, empty crate is left. You've already been here.";
                case EasterEggResult.DoorLockedByDay:
                    return "The door is locked. The sign says: \"Open for owls. Come back in the dark.\"";
                case EasterEggResult.HatchShut:
                    return "The hatch is pushed shut. Something under the floor should be able to open it.";
                case EasterEggResult.NoPack:
                    return "Fortune teller: \"I only read the future in a pack of cigarettes. Hold one in your hand.\"";
                default:
                    return "The fortune teller sniffs the pack. \"You only smoke this out of politeness. Bring me a top quality one.\"";
            }
        }

        /// <summary>The line when the hatch clicks open for everybody.</summary>
        public const string HatchOpened = "Click! Somewhere behind the Creaky House, a hatch opens.";

        /// <summary>The prompt shown near a house's door.</summary>
        public static string Prompt(EasterEggHouse house)
        {
            return house == EasterEggHouse.FortuneTeller ? "E: show the fortune teller a pack" : "E: knock";
        }

        static string GrantedLine(EasterEggHouse house)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return "The door slides open. An owl looks at you, nods and hands you something without a word.";
                case EasterEggHouse.HiddenPlate:
                    return "You crawl through the hatch. Down in the dark lies a dusty crate, and it's for you.";
                default:
                    return "The fortune teller takes the pack: \"I see... a gift. Yes, this one is for you. I'll keep the pack.\"";
            }
        }
    }
}
