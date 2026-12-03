using System;

namespace CircusGame.Decor
{
    /// <summary>An amount of each building material: a piece's price, or the crew's stock (#502).</summary>
    public readonly struct DecorCost : IEquatable<DecorCost>
    {
        public readonly int Wood;
        public readonly int Fabric;
        public readonly int Paint;

        public DecorCost(int wood, int fabric, int paint)
        {
            Wood = wood;
            Fabric = fabric;
            Paint = paint;
        }

        public int Of(DecorMaterial material) => material == DecorMaterial.Wood ? Wood : material == DecorMaterial.Fabric ? Fabric : Paint;

        /// <summary>True when this stock covers <paramref name="cost"/>.</summary>
        public bool Covers(DecorCost cost) => Wood >= cost.Wood && Fabric >= cost.Fabric && Paint >= cost.Paint;

        public DecorCost Plus(DecorCost other) => new DecorCost(Wood + other.Wood, Fabric + other.Fabric, Paint + other.Paint);

        public DecorCost Minus(DecorCost other) => new DecorCost(Wood - other.Wood, Fabric - other.Fabric, Paint - other.Paint);

        /// <summary>The share of this cost given back when a piece is taken down, rounded down per material.</summary>
        public DecorCost Share(double share) =>
            new DecorCost((int)Math.Floor(Wood * share + 1e-9), (int)Math.Floor(Fabric * share + 1e-9), (int)Math.Floor(Paint * share + 1e-9));

        /// <summary>Clean lei this amount of material costs at the shop's unit prices.</summary>
        public long Lei => (long)Wood * DecorTuning.WoodPriceLei + (long)Fabric * DecorTuning.FabricPriceLei + (long)Paint * DecorTuning.PaintPriceLei;

        public bool Equals(DecorCost other) => Wood == other.Wood && Fabric == other.Fabric && Paint == other.Paint;

        public override bool Equals(object obj) => obj is DecorCost other && Equals(other);

        public override int GetHashCode() => (Wood * 397 ^ Fabric) * 397 ^ Paint;
    }
}
