namespace CircusGame.Show
{
    /// <summary>How a clip of the highlight reel is captioned (#21, RP-5). Only append new values.</summary>
    public enum ClipTag : byte
    {
        Stunt,
        Fail,
        BestStunt,
        BestFail,

        /// <summary>A stunt and a fail by the same performer in one clip: "so close".</summary>
        SoClose,
    }
}
