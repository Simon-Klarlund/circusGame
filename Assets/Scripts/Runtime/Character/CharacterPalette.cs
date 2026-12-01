using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Grey-box colours for skin and hair. Placeholders inside the warm, dusty palette of AD1 until the art pass.
    /// </summary>
    public static class CharacterPalette
    {
        public const int SkinToneCount = 5;
        public const int HairColorCount = 5;

        static readonly Color[] k_SkinTones =
        {
            new Color(0.98f, 0.85f, 0.72f),
            new Color(0.91f, 0.73f, 0.56f),
            new Color(0.78f, 0.57f, 0.40f),
            new Color(0.55f, 0.38f, 0.26f),
            new Color(0.36f, 0.24f, 0.17f),
        };

        static readonly Color[] k_HairColors =
        {
            new Color(0.10f, 0.09f, 0.08f), // black
            new Color(0.36f, 0.22f, 0.12f), // brown
            new Color(0.75f, 0.36f, 0.14f), // ginger
            new Color(0.89f, 0.76f, 0.45f), // blond
            new Color(0.70f, 0.70f, 0.68f), // grey
        };

        // Order matches AppearanceExtras.ColorNames: red, blue, black, gold, green, purple.
        static readonly Color[] k_AccentColors =
        {
            new Color(0.82f, 0.16f, 0.14f),
            new Color(0.18f, 0.35f, 0.75f),
            new Color(0.08f, 0.07f, 0.08f),
            new Color(0.90f, 0.72f, 0.20f),
            new Color(0.20f, 0.55f, 0.28f),
            new Color(0.50f, 0.22f, 0.62f),
        };

        /// <summary>White greasepaint and white costume stripes.</summary>
        public static readonly Color PaintWhite = new Color(0.96f, 0.95f, 0.92f);

        /// <summary>Gold buttons and sequins on costumes.</summary>
        public static readonly Color CostumeGold = new Color(0.92f, 0.76f, 0.26f);

        /// <summary>Danish names for the wardrobe.</summary>
        public static readonly string[] SkinToneNames = { "Lys", "Lys-mellem", "Mellem", "Mørk-mellem", "Mørk" };
        public static readonly string[] HairColorNames = { "Sort", "Brun", "Rød", "Blond", "Grå" };
        public static readonly string[] HairStyleNames = { "Skaldet", "Kort", "Hanekam", "Langt" };
        public static readonly string[] FacialHairNames = { "Intet", "Overskæg", "Fuldskæg" };

        /// <summary>The green a very sick smoker turns (AD3 "grøn i hovedet").</summary>
        public static readonly Color SickGreen = new Color(0.52f, 0.74f, 0.30f);

        /// <summary>The red of a swollen smoker's nose (AD3).</summary>
        public static readonly Color NoseRed = new Color(0.86f, 0.18f, 0.16f);

        public static Color SkinTone(int index) => k_SkinTones[Mathf.Clamp(index, 0, SkinToneCount - 1)];

        /// <summary>Face paint and costume colour for an <see cref="AppearanceExtras"/> colour index.</summary>
        public static Color Accent(int index) => k_AccentColors[Mathf.Clamp(index, 0, AppearanceExtras.ColorCount - 1)];

        public static Color HairColor(int index) => k_HairColors[Mathf.Clamp(index, 0, HairColorCount - 1)];
    }
}
