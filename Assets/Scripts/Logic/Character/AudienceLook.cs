namespace CircusGame.Character
{
    /// <summary>One audience member's look, picked by <see cref="AudienceLooks.For"/>. Only what the simplified crowd figure can draw.</summary>
    public struct AudienceLook
    {
        public BodyBuild Build;

        /// <summary>Figure height and body width multipliers, around 1.</summary>
        public float Height;

        public float Width;
        public float HeadWidth;
        public int Skin;
        public HairStyle Hair;
        public int HairColor;
        public FacialHair Beard;

        /// <summary>None, FlatCap or Bowler.</summary>
        public Hat Hat;

        public uint HatRgb;
        public uint ShirtRgb;
    }
}
