namespace CircusGame.Character
{
    /// <summary>
    /// The grey-box face tattoos the jail's tattoo artist can give (#55, FG-4). Always drawn in dark ink, so there is no
    /// colour. New designs always go at the end, because the value is saved and sent as a byte.
    /// </summary>
    public enum FaceTattoo
    {
        None = 0,
        Teardrop = 1,
        ThreeDots = 2,
        CheekStar = 3,
        Anchor = 4,
        Lightning = 5,
    }
}
