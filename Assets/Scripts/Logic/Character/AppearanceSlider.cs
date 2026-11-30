namespace CircusGame.Character
{
    /// <summary>The sliders in the wardrobe (decision Q30: everyone starts the same, simple sliders).</summary>
    public enum AppearanceSlider
    {
        /// <summary>Thin to round body.</summary>
        Weight = 0,
        /// <summary>Narrow to wide head.</summary>
        HeadWidth = 1,
        /// <summary>Small to big nose.</summary>
        NoseSize = 2,
        /// <summary>Small to big eyes.</summary>
        EyeSize = 3,
        /// <summary>Close-set to wide-set eyes.</summary>
        EyeSpacing = 4,
        /// <summary>Sad (inner ends up) to angry (inner ends down) eyebrows.</summary>
        BrowAngle = 5,
        /// <summary>Small to wide mouth.</summary>
        MouthWidth = 6,
        /// <summary>Small to big ears.</summary>
        EarSize = 7,
    }
}
