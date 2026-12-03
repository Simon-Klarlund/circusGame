namespace CircusGame.Decor
{
    /// <summary>The answer to a build request (#502).</summary>
    public enum DecorResult : byte
    {
        Ok = 0,
        NotAvailable = 1,
        UnknownPiece = 2,
        OutsideLot = 3,
        InTheWay = 4,
        TouchesAnother = 5,
        TooMany = 6,
        TooManyOfKind = 7,
        NeedMaterials = 8,
        NotEnoughMoney = 9,
        StockFull = 10,
        TooFar = 11,
    }
}
