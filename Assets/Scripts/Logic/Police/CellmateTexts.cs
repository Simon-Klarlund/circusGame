using System;
using CircusGame.Character;

namespace CircusGame.Police
{
    /// <summary>The English lines of the jail's cellmates (#55, CH-1, FG-6).</summary>
    public static class CellmateTexts
    {
        /// <summary>What a cellmate says when a player is thrown in. One is picked at random on the jailed player's machine.</summary>
        public static readonly string[] Greetings =
        {
            "Old Grigore: \"Another circus rat. Sit, sit. The bunk is mine, the floor is yours.\"",
            "Mira: \"Fresh face! Hold still later, I could do something with that cheek.\"",
            "Old Grigore: \"The bear got you too? He has never once let me finish a cigarette.\"",
            "Mira: \"Welcome to the best hotel in town. No windows that open, but the company is excellent.\"",
        };

        public static string Name(Cellmate cellmate) => cellmate == Cellmate.OldTimer ? "Old Grigore" : "Mira the tattoo artist";

        /// <summary>The key hint shown while facing a cellmate.</summary>
        public static string Prompt(Cellmate cellmate) => $"E: talk to {(cellmate == Cellmate.OldTimer ? "Old Grigore" : "Mira")}";

        /// <summary>A greeting for the moment the cell door shuts.</summary>
        public static string Greeting(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            return Greetings[random.Next(Greetings.Length)];
        }

        /// <summary>What the player is told after talking. <paramref name="tattoo"/> only matters for a new tattoo.</summary>
        public static string For(CellmateResult result, FaceTattoo tattoo)
        {
            switch (result)
            {
                case CellmateResult.AbilityGranted:
                    return "Old Grigore leans in: \"Forty years in here teaches you things. Watch closely, I'll only show you once.\"";
                case CellmateResult.AbilityAlreadyGiven:
                    return "Old Grigore: \"One secret per visit. Get yourself locked up again and we'll talk.\"";
                case CellmateResult.TattooGiven:
                    return $"Mira works fast with a sewing needle and cigarette ash. You now have a {FaceTattooTexts.Name(tattoo).ToLowerInvariant()} tattoo on your face.";
                case CellmateResult.TattooAlreadyGiven:
                    return "Mira: \"Let that one heal first, sweetheart. Come back next time they lock you up.\"";
                default:
                    return "Old Grigore stares at the wall. \"Not today. Today I have nothing for you.\"";
            }
        }
    }
}
