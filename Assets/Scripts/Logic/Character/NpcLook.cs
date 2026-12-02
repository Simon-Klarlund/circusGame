namespace CircusGame.Character
{
    /// <summary>
    /// A fixed look for a non-player person (crew, customers, audience): plain engine-free data that the runtime turns into a
    /// <c>CharacterAppearance</c> for the character rig. Sliders run from 0 to 1 with 0.5 as the default; <see cref="Weight"/>
    /// picks the <see cref="BodyBuild"/> (see <see cref="BodyBuilds.Pick"/>), so 1.0 is Heavy.
    /// </summary>
    public struct NpcLook
    {
        public float Weight;
        public float HeadWidth;
        public float NoseSize;
        public float EyeSize;
        public float BrowAngle;

        /// <summary>Overall figure scale: 1 is a normal adult, below 1 is short (the dwarf).</summary>
        public float Height;

        public int Skin;
        public HairStyle Hair;
        public int HairColor;
        public FacialHair Beard;
        public AppearanceExtras Extras;

        /// <summary>Shirt colour as 0xRRGGBB.</summary>
        public uint ShirtRgb;

        public BodyBuild Build => BodyBuilds.Pick(Weight);

        public static NpcLook Default => new NpcLook
        {
            Weight = 0.5f,
            HeadWidth = 0.5f,
            NoseSize = 0.5f,
            EyeSize = 0.5f,
            BrowAngle = 0.5f,
            Height = 1f,
            Skin = 1,
            Hair = HairStyle.Short,
            HairColor = 1,
            Beard = FacialHair.None,
            Extras = AppearanceExtras.None,
            ShirtRgb = 0x808080,
        };
    }
}
