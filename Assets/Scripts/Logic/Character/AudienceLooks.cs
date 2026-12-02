using System;

namespace CircusGame.Character
{
    /// <summary>
    /// Picks the look of each audience seat (#443) from a seed, so every machine sees the same crowd and a seat never changes.
    /// Hair is limited to the styles the cheap crowd figure draws (bald, short, long, slicked, mohawk).
    /// </summary>
    public static class AudienceLooks
    {
        public const int SkinToneCount = 7;
        public const int NaturalHairColors = 6;

        // Faded poster colours for coats and dresses (GFX-17): brick, mustard, teal, olive, navy, cream, plum, charcoal.
        static readonly uint[] k_Shirts = { 0x9E4233, 0xC79942, 0x3D6B70, 0x616B42, 0x384569, 0xB3A385, 0x734D6B, 0x5C5450 };

        static readonly uint[] k_HatColors = { 0x1F1A17, 0x52381F, 0x6B2321, 0x4D5733, 0x2B3859, 0x9E8C6B };

        static readonly BodyBuild[] k_Builds =
        {
            BodyBuild.Lanky, BodyBuild.Lanky, BodyBuild.Average, BodyBuild.Average, BodyBuild.Average, BodyBuild.Average,
            BodyBuild.Broad, BodyBuild.Broad, BodyBuild.Heavy, BodyBuild.Heavy,
        };

        static readonly HairStyle[] k_Hair =
        {
            HairStyle.Bald, HairStyle.Short, HairStyle.Short, HairStyle.Short, HairStyle.Short, HairStyle.Long, HairStyle.Long,
            HairStyle.Slicked, HairStyle.Slicked, HairStyle.Mohawk,
        };

        public static int ShirtCount => k_Shirts.Length;

        /// <summary>The look of seat <paramref name="seat"/>; the same seed and seat always give the same look.</summary>
        public static AudienceLook For(int seed, int seat)
        {
            var random = new Random(unchecked(seed * 1000003 + seat * 7919 + 17));
            var look = new AudienceLook
            {
                Build = k_Builds[random.Next(k_Builds.Length)],
                Height = 0.92f + (float)random.NextDouble() * 0.12f,
                Width = 0.92f + (float)random.NextDouble() * 0.16f,
                HeadWidth = 0.9f + (float)random.NextDouble() * 0.2f,
                Skin = random.Next(SkinToneCount),
                Hair = k_Hair[random.Next(k_Hair.Length)],
                HairColor = random.Next(NaturalHairColors),
                ShirtRgb = k_Shirts[random.Next(k_Shirts.Length)],
            };

            // Long hair stays clean-shaven; a mohawk goes bare-headed.
            var beard = random.NextDouble();
            look.Beard = look.Hair == HairStyle.Long ? FacialHair.None : beard < 0.7 ? FacialHair.None : beard < 0.9 ? FacialHair.Moustache : FacialHair.Beard;
            var hat = random.NextDouble();
            look.Hat = look.Hair == HairStyle.Mohawk || hat >= 0.35 ? Hat.None : hat < 0.17 ? Hat.FlatCap : Hat.Bowler;
            look.HatRgb = k_HatColors[random.Next(k_HatColors.Length)];
            return look;
        }
    }
}
