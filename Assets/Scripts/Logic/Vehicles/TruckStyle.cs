using System;
using CircusGame.Economy;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// How the truck looks and sounds (#79): the cosmetics the crew has bought in the phone shop. Plain data worked out from
    /// <see cref="CrewItems"/>, which the server already syncs to every machine, so every machine shows the same truck
    /// without any extra message. Cosmetics change nothing about driving, the hidden crate or the police.
    /// </summary>
    public readonly struct TruckStyle : IEquatable<TruckStyle>
    {
        public static readonly TruckStyle Default = default;

        public TruckStyle(TruckPaint paint, bool hasSign, bool hasLights, bool hasCircusHorn)
        {
            Paint = paint;
            HasSign = hasSign;
            HasLights = hasLights;
            HasCircusHorn = hasCircusHorn;
        }

        /// <summary>The paint job; <see cref="TruckPaint.Original"/> leaves the level's own paint.</summary>
        public TruckPaint Paint { get; }

        /// <summary>The hand-painted circus sign on the sides.</summary>
        public bool HasSign { get; }

        /// <summary>String lights on the bed.</summary>
        public bool HasLights { get; }

        /// <summary>The horn (V) sounds like a circus horn.</summary>
        public bool HasCircusHorn { get; }

        /// <summary>
        /// Works the style out from what the crew owns. If the crew bought several paint jobs, the last colour in the shop
        /// list wins (TR-1). Null items give the plain truck.
        /// </summary>
        public static TruckStyle Resolve(CrewItems items)
        {
            if (items == null)
            {
                return Default;
            }

            var paint = TruckPaint.Original;
            if (items.Owns(ShopCatalog.PaintBlueId))
            {
                paint = TruckPaint.Blue;
            }

            if (items.Owns(ShopCatalog.PaintGreenId))
            {
                paint = TruckPaint.Green;
            }

            if (items.Owns(ShopCatalog.PaintYellowId))
            {
                paint = TruckPaint.Yellow;
            }

            return new TruckStyle(paint, items.Owns(ShopCatalog.TruckSignId), items.Owns(ShopCatalog.TruckLightsId),
                items.Owns(ShopCatalog.TruckHornId));
        }

        public bool Equals(TruckStyle other) =>
            Paint == other.Paint && HasSign == other.HasSign && HasLights == other.HasLights && HasCircusHorn == other.HasCircusHorn;

        public override bool Equals(object obj) => obj is TruckStyle other && Equals(other);

        public override int GetHashCode() => ((int)Paint << 3) | (HasSign ? 1 : 0) | (HasLights ? 2 : 0) | (HasCircusHorn ? 4 : 0);

        public static bool operator ==(TruckStyle left, TruckStyle right) => left.Equals(right);

        public static bool operator !=(TruckStyle left, TruckStyle right) => !left.Equals(right);
    }
}
