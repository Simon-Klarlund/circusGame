namespace CircusGame.Night
{
    /// <summary>The kinds of goods that move around the night factory. Stored as a byte on the network.</summary>
    public enum NightItemKind : byte
    {
        None = 0,
        DriedTobacco = 1,
        Blend = 2,
        RollingPaper = 3,
        Cigarette = 4,
        Pack = 5,

        /// <summary>A tobacco seed from the seed tray, planted in a plant box (#37).</summary>
        Seed = 6,

        /// <summary>Harvested green leaves; <see cref="NightItem.Count"/> is the bundles. Hung on the drying rack (#37).</summary>
        FreshLeaves = 7,
    }
}
