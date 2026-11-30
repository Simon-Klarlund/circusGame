namespace CircusGame.Police
{
    /// <summary>What the bear needs to know about one player to decide whether to chase them. Built by the server every tick.</summary>
    public readonly struct PoliceTarget
    {
        public PoliceTarget(ulong clientId, PlanePoint position, bool carriesIllegalGoods, bool isSeated)
        {
            ClientId = clientId;
            Position = position;
            CarriesIllegalGoods = carriesIllegalGoods;
            IsSeated = isSeated;
        }

        public ulong ClientId { get; }

        public PlanePoint Position { get; }

        /// <summary>True when the player holds tobacco, a blend, a cigarette or a pack in their hands.</summary>
        public bool CarriesIllegalGoods { get; }

        /// <summary>True while pinned to a truck seat. The bear can't see into the truck.</summary>
        public bool IsSeated { get; }
    }
}
