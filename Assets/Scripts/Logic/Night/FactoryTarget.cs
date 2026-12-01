namespace CircusGame.Night
{
    /// <summary>
    /// Something in the back room a player can use with the interact key. Clients send this to the server, which
    /// decides what happens. Stored as a byte on the network; add new stations at the end.
    /// </summary>
    public enum FactoryTarget : byte
    {
        None = 0,

        /// <summary>Shelf with the bundles of dried tobacco.</summary>
        TobaccoShelf = 1,

        /// <summary>Table where anything can be put down and picked up again.</summary>
        Workbench = 2,

        /// <summary>Not a station: drop what you carry, from anywhere (G). Dried tobacco goes back on the shelf.</summary>
        Hands = 3,

        /// <summary>The bowl on the blending table: tobacco goes in, blend comes out (#31).</summary>
        BlendBowl = 4,

        /// <summary>Jars of additive on the blending table. Each use adds one scoop to the bowl.</summary>
        CherryJar = 5,
        ChiliJar = 6,
        WizardDustJar = 7,

        /// <summary>The rolling table: put a blend on it, then roll cigarettes from it (#30).</summary>
        RollingTable = 8,

        /// <summary>Collects cigarettes of one blend into packs of 10 (#30).</summary>
        PackHolder = 9,

        /// <summary>Drop-off points with a customer each, where packs are sold for dirty money (#32, #49).</summary>
        DropOffBaker = 10,
        DropOffChurch = 11,
        DropOffDocks = 12,

        /// <summary>Crew members: E calls them to follow you, then E on a station puts them to work (#33).</summary>
        CrewStefan = 13,
        CrewMouse = 14,
        CrewBlindMan = 15,
        CrewSnakeMan = 16,

        /// <summary>Free tray of tobacco seeds (#37, choice GD-2: there is no supplier crate yet).</summary>
        SeedTray = 17,

        /// <summary>The four plant boxes (#37): plant a seed, water it once, harvest when it is grown.</summary>
        PlantBox1 = 18,
        PlantBox2 = 19,
        PlantBox3 = 20,
        PlantBox4 = 21,

        /// <summary>The drying rack with six hooks (#37).</summary>
        DryingRack = 22,

        /// <summary>The rolling machine next to the rolling table (#38). Only there once bought.</summary>
        RollingMachine = 23,

        /// <summary>The secret room's hidden shelf for packs (#38). Only there once bought.</summary>
        SecretRoom = 24,

        /// <summary>The cigar bench (#46): wrap a home-grown dried leaf into a cigar. Only there once bought.</summary>
        CigarBench = 25,

        /// <summary>The later crew artists (#62 to #65, CA-1): talk to them like the demo crew.</summary>
        CrewBear = 26,
        CrewTiger = 27,
        CrewDwarf = 28,
        CrewFatMan = 29,

        /// <summary>The freakshow artists (#67, FA-1), in <see cref="CrewId"/> order from the knife thrower on.</summary>
        CrewKnifeThrower = 30,
        CrewTwoHeadedMan = 31,
        CrewCannonballMan = 32,
        CrewFireEater = 33,
        CrewFakir = 34,
        CrewCigaretteWoman = 35,
        CrewGlassStrongman = 36,
        CrewFortuneTeller = 37,
        CrewHypnotist = 38,
        CrewSmallestHorse = 39,
        CrewTattooedGrandmother = 40,
        CrewMime = 41,
        CrewClown = 42,
    }
}
