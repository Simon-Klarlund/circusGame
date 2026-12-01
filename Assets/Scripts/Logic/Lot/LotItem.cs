namespace CircusGame.Lot
{
    /// <summary>
    /// What lies packed on the truck bed when the crew reaches the empty lot (CH-6): the tent and the three pieces of
    /// prep room gear. New values go at the end; the state message sends them by index.
    /// </summary>
    public enum LotItem : byte
    {
        Tent = 0,
        Ladders = 1,
        PackTable = 2,
        Mirror = 3,
    }
}
