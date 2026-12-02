using CircusGame.Night;

namespace CircusGame.Character
{
    /// <summary>
    /// The fixed look of every human crew member (#443): the same person in the show, at the bunks and at their post. The bear, the
    /// tiger and the smallest horse are animals and keep their own primitive bodies (<see cref="IsHuman"/>). Palette indices are those of
    /// <c>CharacterPalette</c> (skin 0-6, hair 0-8) and <see cref="AppearanceExtras"/> (colours: red, blue, black, gold, green, purple, white, brown).
    /// </summary>
    public static class CrewLooks
    {
        /// <summary>False for the animals, which have no human rig.</summary>
        public static bool IsHuman(CrewId id) => id != CrewId.Bear && id != CrewId.Tiger && id != CrewId.SmallestHorse;

        /// <summary>The look of <paramref name="id"/>. Animals get the default look, which nothing draws.</summary>
        public static NpcLook For(CrewId id)
        {
            var none = AppearanceExtras.None;
            switch (id)
            {
                case CrewId.Stefan: // the bearded lady keeps her beard and a hair bun
                    return Make(0.55f, 1, HairStyle.TopKnot, 1, FacialHair.Beard, 0x8C3340, none.WithAccessory(Accessory.GoldEarring), brow: 0.3f);
                case CrewId.Mouse:
                    return Make(0.15f, 5, HairStyle.Short, 4, FacialHair.None, 0x948C80, none.WithHat(Hat.FlatCap).WithHatColor(7), height: 0.9f, brow: 0.25f);
                case CrewId.BlindMan:
                    return Make(0.4f, 2, HairStyle.Short, 5, FacialHair.Moustache, 0x4D618C, none.WithHat(Hat.Bowler).WithHatColor(2).WithAccessory(Accessory.RoundGlasses));
                case CrewId.SnakeMan:
                    return Make(0.1f, 6, HairStyle.Bald, 0, FacialHair.None, 0x4D8052, none.WithHat(Hat.Fez).WithHatColor(0), brow: 0.8f);
                case CrewId.Dwarf: // short through the figure scale, white beard
                    return Make(0.7f, 3, HairStyle.Short, 5, FacialHair.Beard, 0x735A8C, none.WithHat(Hat.Fez).WithHatColor(0), height: 0.62f, brow: 0.35f);
                case CrewId.FatMan:
                    return Make(1f, 1, HairStyle.Bald, 3, FacialHair.Moustache, 0xD9A68C, none, brow: 0.65f, nose: 0.6f);
                case CrewId.KnifeThrower:
                    return Make(0.55f, 3, HairStyle.Short, 0, FacialHair.Moustache, 0x592E26, none.WithAccessory(Accessory.EyePatch), brow: 0.7f);
                case CrewId.TwoHeadedMan: // the second head is a prop in CrewView
                    return Make(0.5f, 2, HairStyle.Short, 1, FacialHair.None, 0xA68C40, none.WithHat(Hat.FlatCap).WithHatColor(7), brow: 0.4f);
                case CrewId.CannonballMan: // helmet and goggles are props
                    return Make(0.6f, 0, HairStyle.Bald, 3, FacialHair.Moustache, 0x404D73, none, brow: 0.8f);
                case CrewId.FireEater:
                    return Make(0.5f, 5, HairStyle.Short, 2, FacialHair.None, 0xBF471A, none.WithAccessory(Accessory.Scarf), brow: 0.3f);
                case CrewId.Fakir: // the turban is a prop
                    return Make(0.2f, 4, HairStyle.Bald, 0, FacialHair.Moustache, 0xD9D1B8, none, brow: 0.5f);
                case CrewId.CigaretteWoman:
                    return Make(0.4f, 1, HairStyle.Long, 0, FacialHair.None, 0x732666, none.WithCostume(Costume.SequinVest).WithCostumeColor(5).WithAccessory(Accessory.GoldEarring), brow: 0.6f);
                case CrewId.GlassStrongman:
                    return Make(0.9f, 2, HairStyle.Bald, 0, FacialHair.Handlebar, 0xB33333, none.WithCostume(Costume.StrongmanSuit).WithCostumeColor(0), brow: 0.35f);
                case CrewId.FortuneTeller: // the gold headscarf is a prop
                    return Make(0.45f, 6, HairStyle.Long, 0, FacialHair.None, 0x403380, none.WithAccessory(Accessory.GoldEarring), brow: 0.6f);
                case CrewId.Hypnotist:
                    return Make(0.3f, 0, HairStyle.Slicked, 0, FacialHair.Handlebar,
                        0x1F1F24, none.WithCostume(Costume.RingmasterCoat).WithCostumeColor(2).WithHat(Hat.TopHat).WithHatColor(2), brow: 0.9f);
                case CrewId.TattooedGrandmother:
                    return Make(0.5f, 1, HairStyle.Curly, 4, FacialHair.None, 0x8C99BF, none.WithAccessory(Accessory.RoundGlasses), height: 0.92f, brow: 0.45f);
                case CrewId.Mime:
                    return Make(0.3f, 0, HairStyle.Bald, 0, FacialHair.None, 0x1A1A1A,
                        none.WithPaint(FacePaint.ClownWhite).WithPaintColor(0).WithCostume(Costume.StrongmanSuit).WithCostumeColor(2).WithHat(Hat.FlatCap).WithHatColor(2), brow: 0.25f);
                case CrewId.Clown:
                    return Make(0.5f, 0, HairStyle.Curly, 6, FacialHair.None, 0xF2C733,
                        none.WithPaint(FacePaint.ClownWhite).WithPaintColor(0).WithCostume(Costume.ClownSuit).WithCostumeColor(3).WithHat(Hat.ClownCone).WithHatColor(0).WithAccessory(Accessory.BowTie),
                        brow: 0.2f, nose: 0.9f);
                default:
                    return NpcLook.Default;
            }
        }

        static NpcLook Make(float weight, int skin, HairStyle hair, int hairColor, FacialHair beard, uint shirt, AppearanceExtras extras,
            float height = 1f, float brow = 0.5f, float nose = 0.5f)
        {
            var look = NpcLook.Default;
            look.Weight = weight;
            look.Skin = skin;
            look.Hair = hair;
            look.HairColor = hairColor;
            look.Beard = beard;
            look.ShirtRgb = shirt;
            look.Extras = extras;
            look.Height = height;
            look.BrowAngle = brow;
            look.NoseSize = nose;
            return look;
        }
    }
}
