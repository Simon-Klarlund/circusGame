using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// The final, drawable look of a character: the wardrobe choices (<see cref="CharacterAppearance"/>) with the
    /// sickness effects (<see cref="SicknessState"/>, AD3) layered on top. Plain numbers in metres, degrees and
    /// colours, so <see cref="CharacterRig"/> only has to place primitives and the mapping can be unit tested.
    /// </summary>
    public struct CharacterLook
    {
        /// <summary>Weight the wardrobe slider can reach. Obesity can push past it, up to <see cref="MaxFatness"/>.</summary>
        public const float SliderMaxFatness = 1f;
        public const float MaxFatness = 2f;

        /// <summary>Wardrobe weight plus obesity, 0 (thin) to <see cref="MaxFatness"/> (mega fed).</summary>
        public float Fatness { get; private set; }

        /// <summary>Multiplier on the torso's width and depth.</summary>
        public float BodyWidth { get; private set; }

        /// <summary>Diameter of the belly sphere in metres.</summary>
        public float BellySize { get; private set; }

        public float HeadWidth { get; private set; }
        public float NoseScale { get; private set; }
        public float EyeScale { get; private set; }

        /// <summary>Distance from the middle of the face to each eye, in metres.</summary>
        public float EyeOffset { get; private set; }

        /// <summary>Eyebrow tilt in degrees: negative is sad, positive is angry.</summary>
        public float BrowAngle { get; private set; }

        public float MouthWidth { get; private set; }
        public float EarScale { get; private set; }

        public Color Skin { get; private set; }

        /// <summary>Colour of the irises.</summary>
        public Color Iris { get; private set; }
        public Color Nose { get; private set; }

        /// <summary>0..1, how stained with nicotine the fingers are (GF-1..).</summary>
        public float NicotineStain { get; private set; }

        /// <summary>Colour of the hands: <see cref="Skin"/> moving toward a yellow-brown with the nicotine stain.</summary>
        public Color HandSkin { get; private set; }
        public Color HairColor { get; private set; }
        public HairStyle Hair { get; private set; }
        public FacialHair Beard { get; private set; }

        /// <summary>Face paint design (Q29).</summary>
        public FacePaint Paint { get; private set; }

        /// <summary>Accent colour of the face paint.</summary>
        public Color PaintColor { get; private set; }

        public Costume Costume { get; private set; }

        /// <summary>Main colour of the costume.</summary>
        public Color CostumeColor { get; private set; }

        /// <summary>Hat (CU-2).</summary>
        public Hat Hat { get; private set; }

        public Color HatColor { get; private set; }

        /// <summary>Accessory on the face or at the neck (CU-2).</summary>
        public Accessory Accessory { get; private set; }

        /// <summary>Prison tattoo on the face (#55), always in dark ink.</summary>
        public FaceTattoo Tattoo { get; private set; }

        /// <summary>How far the face is twisted sideways, in degrees (crooked face).</summary>
        public float FaceTilt { get; private set; }

        /// <summary>How far the hands shake, in metres.</summary>
        public float HandShake { get; private set; }

        /// <summary>How many sweat drops run down the face.</summary>
        public int SweatDrops { get; private set; }

        /// <summary>Length of the red streaks under the eyes, in metres. 0 = no bleeding.</summary>
        public float BleedLength { get; private set; }

        public bool ToothGap { get; private set; }

        public float CoughsPerMinute { get; private set; }

        public float SplatsPerMinute { get; private set; }

        /// <summary>0..1, how big each cough's smoke burst is (more and larger puffs).</summary>
        public float CoughStrength { get; private set; }

        /// <summary>0..1, how big each diarrhea cloud is.</summary>
        public float DiarrheaStrength { get; private set; }

        /// <summary>0..1, how fast red drops fall from the eyes.</summary>
        public float BleedStrength { get; private set; }

        /// <summary>0..1, how fast sweat drops fly off the head.</summary>
        public float SweatStrength { get; private set; }

        /// <summary>0..1, how green the face is; strong enough and green stink rises over the head.</summary>
        public float GreenFaceStrength { get; private set; }

        /// <summary>0..1, the worst visible sickness effect, which makes the face look ill (<see cref="ExpressionRules"/>).</summary>
        public float FaceSickness { get; private set; }

        /// <summary>0..1, for a voice or cough sound to read once there is audio.</summary>
        public float Hoarseness { get; private set; }

        public static CharacterLook Resolve(CharacterAppearance appearance, SicknessState sickness)
        {
            var look = new CharacterLook();

            var fatness = appearance.Get(AppearanceSlider.Weight) * SliderMaxFatness
                + sickness.Get(SicknessEffect.Obesity) * (MaxFatness - SliderMaxFatness);
            look.Fatness = Mathf.Clamp(fatness, 0f, MaxFatness);
            var normal = Mathf.Min(look.Fatness, SliderMaxFatness);
            var extra = Mathf.Max(0f, look.Fatness - SliderMaxFatness);
            look.BodyWidth = Mathf.Lerp(0.75f, 1.35f, normal) + extra * 0.7f;
            look.BellySize = Mathf.Lerp(0.25f, 0.62f, normal) + extra * 0.5f;

            look.HeadWidth = Mathf.Lerp(0.8f, 1.25f, appearance.Get(AppearanceSlider.HeadWidth));
            var redNose = sickness.Get(SicknessEffect.RedNose);
            look.NoseScale = Mathf.Lerp(0.6f, 1.8f, appearance.Get(AppearanceSlider.NoseSize)) * (1f + redNose * 0.7f);
            look.EyeScale = Mathf.Lerp(0.7f, 1.4f, appearance.Get(AppearanceSlider.EyeSize));
            look.EyeOffset = Mathf.Lerp(0.035f, 0.065f, appearance.Get(AppearanceSlider.EyeSpacing)) * look.HeadWidth;
            look.BrowAngle = Mathf.Lerp(-20f, 20f, appearance.Get(AppearanceSlider.BrowAngle));
            look.MouthWidth = Mathf.Lerp(0.6f, 1.4f, appearance.Get(AppearanceSlider.MouthWidth));
            look.EarScale = Mathf.Lerp(0.6f, 1.6f, appearance.Get(AppearanceSlider.EarSize));

            var skin = CharacterPalette.SkinTone(appearance.GetChoice(AppearanceChoice.SkinTone));
            look.GreenFaceStrength = sickness.Get(SicknessEffect.GreenFace);
            look.Skin = Color.Lerp(skin, CharacterPalette.SickGreen, look.GreenFaceStrength * 0.8f);
            look.Nose = Color.Lerp(look.Skin, CharacterPalette.NoseRed, redNose);
            look.NicotineStain = sickness.Stain;
            look.HandSkin = Color.Lerp(look.Skin, CharacterPalette.NicotineStain, look.NicotineStain * NicotineStainTuning.MaxTint);
            look.Iris = CharacterPalette.Iris(appearance.GetChoice(AppearanceChoice.SkinTone), appearance.GetChoice(AppearanceChoice.HairColor));
            look.HairColor = CharacterPalette.HairColor(appearance.GetChoice(AppearanceChoice.HairColor));
            look.Hair = appearance.Hair;
            look.Beard = appearance.Beard;

            // Face paint and costume (Q29). A clown nose is painted in the accent colour unless the sick red nose is stronger.
            var extras = appearance.Extras;
            look.Paint = extras.Paint;
            look.PaintColor = CharacterPalette.Accent(extras.PaintColor);
            look.Costume = extras.Costume;
            look.CostumeColor = CharacterPalette.Accent(extras.CostumeColor);
            look.Hat = extras.Hat;
            look.HatColor = CharacterPalette.Accent(extras.HatColor);
            look.Accessory = extras.Accessory;
            look.Tattoo = extras.FaceTattoo;
            if (look.Paint == FacePaint.ClownWhite)
            {
                look.Nose = Color.Lerp(look.PaintColor, CharacterPalette.NoseRed, redNose);
                look.NoseScale *= 1.25f;
            }
            else if (look.Paint == FacePaint.Skull)
            {
                // A skull's nose is a painted hole, so it takes the paint colour and shrinks a little.
                look.Nose = Color.Lerp(look.PaintColor, CharacterPalette.NoseRed, redNose);
                look.NoseScale *= 0.8f;
            }

            look.FaceTilt = sickness.Get(SicknessEffect.CrookedFace) * 15f;
            look.HandShake = sickness.Get(SicknessEffect.ShakyHands) * 0.03f;
            look.SweatStrength = sickness.Get(SicknessEffect.Sweat);
            look.SweatDrops = Mathf.CeilToInt(look.SweatStrength * 4f);
            look.BleedStrength = sickness.Get(SicknessEffect.BleedingEyes);
            look.BleedLength = look.BleedStrength * 0.1f;
            look.ToothGap = sickness.GetLevel(SicknessEffect.LostTooth) > 0;
            look.CoughStrength = sickness.Get(SicknessEffect.CoughCloud);
            look.CoughsPerMinute = look.CoughStrength * 12f;
            look.DiarrheaStrength = sickness.Get(SicknessEffect.Diarrhea);
            look.SplatsPerMinute = look.DiarrheaStrength * 20f;
            look.Hoarseness = sickness.Get(SicknessEffect.HoarseVoice);
            look.FaceSickness = ExpressionRules.SickSeverity(sickness);
            return look;
        }
    }
}
