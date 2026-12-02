namespace CircusGame.PreShow
{
    /// <summary>The four jobs a player can take while the audience gathers before the first show (SH-2). Values are sent over the network.</summary>
    public enum PreShowRole : byte
    {
        None = 0,
        TicketSeller = 1,
        Barker = 2,
        Kiosk = 3,
        Helper = 4,
    }
}
