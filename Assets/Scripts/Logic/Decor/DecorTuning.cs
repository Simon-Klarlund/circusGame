namespace CircusGame.Decor
{
    /// <summary>Every number for building and decorating the lot (#502).</summary>
    public static class DecorTuning
    {
        /// <summary>Clean lei for one unit of wood, fabric and paint.</summary>
        public const int WoodPriceLei = 6;

        public const int FabricPriceLei = 5;

        public const int PaintPriceLei = 4;

        /// <summary>Units of one material the shop sells in one go.</summary>
        public const int BundleUnits = 5;

        /// <summary>Share of a piece's materials given back when it is taken down.</summary>
        public const double RefundShare = 0.5;

        /// <summary>Most pieces standing at once (keeps the state message small).</summary>
        public const int MaxPieces = 60;

        /// <summary>Most of one material the crew can hold.</summary>
        public const int MaxStock = 99;

        /// <summary>A piece's centre lies on a grid of this many metres.</summary>
        public const float GridMetres = 0.5f;

        /// <summary>Rotation steps in a full turn (15 degrees each).</summary>
        public const int YawSteps = 24;

        /// <summary>Half the lot's side: pieces stay inside the square of the fence line, less a small margin.</summary>
        public const float LotHalf = 29f;

        /// <summary>How far from the builder a piece can be placed, moved or taken down (host check).</summary>
        public const float BuildReach = 24f;

        /// <summary>How far in front of the builder the ghost may go (local aim limit).</summary>
        public const float AimReach = 14f;

        /// <summary>Each further piece of the same kind is worth this share of the one before.</summary>
        public const double DiminishingShare = 0.75;

        /// <summary>The decor score never goes above this.</summary>
        public const double MaxScore = 60.0;

        /// <summary>Extra share of seats filled at every show with a full decor score (posters give 0.05 each, a radio spot 0.35).</summary>
        public const double MaxFillBonus = 0.20;

        /// <summary>Extra start hype at a full decor score.</summary>
        public const float MaxStartHype = 6f;
    }
}
