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
        public Color Nose { get; private set; }
        public Color HairColor { get; private set; }
        public HairStyle Hair { get; private set; }
        public FacialHair Beard { get; private set; }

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
            look.Skin = Color.Lerp(skin, CharacterPalette.SickGreen, sickness.Get(SicknessEffect.GreenFace) * 0.8f);
            look.Nose = Color.Lerp(look.Skin, CharacterPalette.NoseRed, redNose);
            look.HairColor = CharacterPalette.HairColor(appearance.GetChoice(AppearanceChoice.HairColor));
            look.Hair = appearance.Hair;
            look.Beard = appearance.Beard;

            look.FaceTilt = sickness.Get(SicknessEffect.CrookedFace) * 15f;
            look.HandShake = sickness.Get(SicknessEffect.ShakyHands) * 0.03f;
            look.SweatDrops = Mathf.CeilToInt(sickness.Get(SicknessEffect.Sweat) * 4f);
            look.BleedLength = sickness.Get(SicknessEffect.BleedingEyes) * 0.1f;
            look.ToothGap = sickness.GetLevel(SicknessEffect.LostTooth) > 0;
            look.CoughsPerMinute = sickness.Get(SicknessEffect.CoughCloud) * 12f;
            look.SplatsPerMinute = sickness.Get(SicknessEffect.Diarrhea) * 20f;
            look.Hoarseness = sickness.Get(SicknessEffect.HoarseVoice);
            return look;
        }
    }
}
