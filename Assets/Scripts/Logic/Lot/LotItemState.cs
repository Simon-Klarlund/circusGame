namespace CircusGame.Lot
{
    /// <summary>Where a <see cref="LotItem"/> is: still on the truck bed, in someone's arms, or unpacked in its place.</summary>
    public enum LotItemState : byte
    {
        OnTruck = 0,
        Carried = 1,
        Placed = 2,
    }
}
