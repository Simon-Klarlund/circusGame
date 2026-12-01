namespace CircusGame.EasterEggs
{
    /// <summary>The short Danish lines of the easter-egg houses.</summary>
    public static class EasterEggLines
    {
        public static string Name(EasterEggHouse house)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return "Uglehuset";
                case EasterEggHouse.HiddenPlate:
                    return "Knirkehuset";
                default:
                    return "Spåkonens hus";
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
                        ? "Spåkonen: \"Din fremtid har jeg allerede set. Den var kedelig. Gå nu.\""
                        : "Der er kun en gammel, tom kasse tilbage. Du har allerede været her.";
                case EasterEggResult.DoorLockedByDay:
                    return "Døren er låst. På skiltet står: \"Åbent for ugler. Kom igen i mørke.\"";
                case EasterEggResult.HatchShut:
                    return "Lugen er skubbet i. Noget under gulvet burde kunne åbne den.";
                case EasterEggResult.NoPack:
                    return "Spåkonen: \"Jeg læser kun fremtiden i en pakke cigaretter. Hold en i hånden.\"";
                default:
                    return "Spåkonen snuser til pakken. \"Det her ryger man kun af høflighed. Bring mig en af topkvalitet.\"";
            }
        }

        /// <summary>The line when the hatch clicks open for everybody.</summary>
        public const string HatchOpened = "Klik! Et sted bag Knirkehuset åbner en lem sig.";

        /// <summary>The prompt shown near a house's door.</summary>
        public static string Prompt(EasterEggHouse house)
        {
            return house == EasterEggHouse.FortuneTeller ? "E: vis spåkonen en pakke" : "E: bank på";
        }

        static string GrantedLine(EasterEggHouse house)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return "Døren glider op. En ugle kigger på dig, nikker og rækker dig noget uden et ord.";
                case EasterEggHouse.HiddenPlate:
                    return "Du kravler gennem lugen. Nede i mørket ligger en støvet kasse, og den er til dig.";
                default:
                    return "Spåkonen tager pakken: \"Jeg ser... en gave. Ja, den her er til dig. Pakken beholder jeg.\"";
            }
        }
    }
}
