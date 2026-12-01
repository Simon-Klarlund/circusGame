namespace CircusGame.Character
{
    /// <summary>
    /// Ready-made circus looks for the wardrobe's "Ready-made characters" row (CU-4). A starting point the player can then
    /// tweak; picking one replaces the whole look. Built from the same packed data as any other look, so nothing extra
    /// needs to be synced.
    /// </summary>
    public static class CharacterPresets
    {
        public static readonly string[] Names = { "The Director", "The Clown", "The Strongman", "The Magician", "The Acrobat", "The Sailor" };

        public static int Count => Names.Length;

        /// <summary>The preset look at <paramref name="index"/> (clamped).</summary>
        public static CharacterAppearance Get(int index)
        {
            var d = CharacterAppearance.Default;
            var none = AppearanceExtras.None;
            switch (index <= 0 ? 0 : index >= Count ? Count - 1 : index)
            {
                case 0: // Ringmaster: top hat, red coat, handlebar moustache, monocle.
                    return Look(d.With(AppearanceSlider.Weight, 0.65f).With(AppearanceSlider.BrowAngle, 0.7f), (int)HairStyle.Slicked, 0, (int)FacialHair.Handlebar,
                        none.WithCostume(Costume.RingmasterCoat).WithCostumeColor(0).WithHat(Hat.TopHat).WithHatColor(2).WithAccessory(Accessory.Monocle));
                case 1: // Clown: white face, cone hat, polka suit, curly pink hair.
                    return Look(d.With(AppearanceSlider.NoseSize, 0.9f).With(AppearanceSlider.MouthWidth, 1f).With(AppearanceSlider.BrowAngle, 0.2f), (int)HairStyle.Curly, 6, (int)FacialHair.None,
                        none.WithPaint(FacePaint.ClownWhite).WithPaintColor(0).WithCostume(Costume.ClownSuit).WithCostumeColor(1).WithHat(Hat.ClownCone).WithHatColor(3).WithAccessory(Accessory.BowTie));
                case 2: // Strongman: big, bald, full moustache, striped suit.
                    return Look(d.With(AppearanceSlider.Weight, 0.95f).With(AppearanceSlider.HeadWidth, 0.75f).With(AppearanceSlider.BrowAngle, 0.85f), (int)HairStyle.Bald, 0, (int)FacialHair.Handlebar,
                        none.WithCostume(Costume.StrongmanSuit).WithCostumeColor(0));
                case 3: // Magician: cape, fez, goatee, star around the eye.
                    return Look(d.With(AppearanceSlider.Weight, 0.3f).With(AppearanceSlider.BrowAngle, 0.9f).With(AppearanceSlider.EyeSize, 0.35f), (int)HairStyle.Short, 0, (int)FacialHair.Goatee,
                        none.WithPaint(FacePaint.StarAroundEye).WithPaintColor(3).WithCostume(Costume.MagicianCape).WithCostumeColor(5).WithHat(Hat.Fez).WithHatColor(0));
                case 4: // Acrobat: slim, top knot, leotard, harlequin diamonds.
                    return Look(d.With(AppearanceSlider.Weight, 0.1f).With(AppearanceSlider.EyeSize, 0.7f), (int)HairStyle.TopKnot, 2, (int)FacialHair.None,
                        none.WithPaint(FacePaint.Harlequin).WithPaintColor(1).WithCostume(Costume.AcrobatLeotard).WithCostumeColor(4));
                default: // Sailor: beanie, full beard, eye patch, earring.
                    return Look(d.With(AppearanceSlider.Weight, 0.6f).With(AppearanceSlider.NoseSize, 0.75f), (int)HairStyle.Short, 2, (int)FacialHair.Beard,
                        none.WithHat(Hat.Beanie).WithHatColor(1).WithAccessory(Accessory.EyePatch));
            }
        }

        static CharacterAppearance Look(CharacterAppearance face, int hair, int hairColor, int beard, AppearanceExtras extras)
        {
            return face
                .With(AppearanceChoice.HairStyle, hair)
                .With(AppearanceChoice.HairColor, hairColor)
                .With(AppearanceChoice.FacialHair, beard)
                .With(extras);
        }
    }
}
