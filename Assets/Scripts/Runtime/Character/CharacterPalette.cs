using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Grey-box colours for skin and hair. Placeholders inside the warm, dusty palette of AD1 until the art pass.
    /// </summary>
    public static class CharacterPalette
    {
        public const int SkinToneCount = 7;
        public const int HairColorCount = 9;
        public const int HairStyleCount = 8;
        public const int FacialHairCount = 6;

        static readonly Color[] k_SkinTones =
        {
            new Color(0.98f, 0.85f, 0.72f),
            new Color(0.91f, 0.73f, 0.56f),
            new Color(0.78f, 0.57f, 0.40f),
            new Color(0.55f, 0.38f, 0.26f),
            new Color(0.36f, 0.24f, 0.17f),
            // Added after the first five so saved looks keep their tone (CU-1).
            new Color(0.99f, 0.80f, 0.74f), // rosy pale
            new Color(0.84f, 0.66f, 0.42f), // olive
        };

        static readonly Color[] k_HairColors =
        {
            new Color(0.10f, 0.09f, 0.08f), // black
            new Color(0.36f, 0.22f, 0.12f), // brown
            new Color(0.75f, 0.36f, 0.14f), // ginger
            new Color(0.89f, 0.76f, 0.45f), // blond
            new Color(0.70f, 0.70f, 0.68f), // grey
            // Added later (CU-1): white for old crew, and three dyed circus colours.
            new Color(0.95f, 0.94f, 0.90f), // white
            new Color(0.93f, 0.45f, 0.62f), // pink
            new Color(0.22f, 0.45f, 0.80f), // blue
            new Color(0.38f, 0.66f, 0.30f), // green
        };

        // Order matches AppearanceExtras.ColorNames: red, blue, black, gold, green, purple, white, brown.
        static readonly Color[] k_AccentColors =
        {
            new Color(0.82f, 0.16f, 0.14f),
            new Color(0.18f, 0.35f, 0.75f),
            new Color(0.08f, 0.07f, 0.08f),
            new Color(0.90f, 0.72f, 0.20f),
            new Color(0.20f, 0.55f, 0.28f),
            new Color(0.50f, 0.22f, 0.62f),
            new Color(0.94f, 0.92f, 0.86f),
            new Color(0.40f, 0.25f, 0.14f),
        };

        /// <summary>White greasepaint and white costume stripes.</summary>
        public static readonly Color PaintWhite = new Color(0.96f, 0.95f, 0.92f);

        /// <summary>Gold buttons and sequins on costumes.</summary>
        public static readonly Color CostumeGold = new Color(0.92f, 0.76f, 0.26f);

        /// <summary>Danish names for the wardrobe.</summary>
        public static readonly string[] SkinToneNames = { "Light", "Light-medium", "Medium", "Dark-medium", "Dark", "Rosy", "Olive" };
        public static readonly string[] HairColorNames = { "Black", "Brown", "Red", "Blond", "Grey", "White", "Pink", "Blue", "Green" };
        public static readonly string[] HairStyleNames = { "Bald", "Short", "Mohawk", "Long", "Curly", "Top knot", "Slicked back", "Ponytail" };
        public static readonly string[] FacialHairNames = { "None", "Moustache", "Full beard", "Circus moustache", "Goatee", "Sideburns" };

        /// <summary>The green a very sick smoker turns (AD3 "grøn i hovedet").</summary>
        public static readonly Color SickGreen = new Color(0.52f, 0.74f, 0.30f);

        /// <summary>The yellow-brown that a heavy smoker's hands turn (GF-1..).</summary>
        public static readonly Color NicotineStain = new Color(0.66f, 0.46f, 0.12f);

        /// <summary>The red of a swollen smoker's nose (AD3).</summary>
        public static readonly Color NoseRed = new Color(0.86f, 0.18f, 0.16f);

        static readonly Color[] k_IrisColors =
        {
            new Color(0.30f, 0.18f, 0.08f), // brown
            new Color(0.25f, 0.45f, 0.70f), // blue
            new Color(0.30f, 0.55f, 0.30f), // green
            new Color(0.50f, 0.38f, 0.15f), // hazel
            new Color(0.50f, 0.55f, 0.58f), // grey
            new Color(0.18f, 0.11f, 0.07f), // dark brown
        };

        /// <summary>Iris colour for a look, picked from its skin and hair choices so friends differ without a new wardrobe option.</summary>
        public static Color Iris(int skinTone, int hairColor) => k_IrisColors[(skinTone * 3 + hairColor) % k_IrisColors.Length];

        public static Color SkinTone(int index) => k_SkinTones[Mathf.Clamp(index, 0, SkinToneCount - 1)];

        /// <summary>Face paint and costume colour for an <see cref="AppearanceExtras"/> colour index.</summary>
        public static Color Accent(int index) => k_AccentColors[Mathf.Clamp(index, 0, AppearanceExtras.ColorCount - 1)];

        public static Color HairColor(int index) => k_HairColors[Mathf.Clamp(index, 0, HairColorCount - 1)];
    }
}
