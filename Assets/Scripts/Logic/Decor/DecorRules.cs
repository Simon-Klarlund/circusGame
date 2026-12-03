using System;
using System.Collections.Generic;

namespace CircusGame.Decor
{
    /// <summary>Where a piece may stand (#502). The same check runs on the host and in the local ghost's red/green.</summary>
    public static class DecorRules
    {
        /// <summary>Puts a free position on the build grid.</summary>
        public static float Snap(float metres) => (float)(Math.Round(metres / DecorTuning.GridMetres) * DecorTuning.GridMetres);

        public static byte WrapYaw(int step) => (byte)(((step % DecorTuning.YawSteps) + DecorTuning.YawSteps) % DecorTuning.YawSteps);

        /// <summary>
        /// Says whether a piece of <paramref name="kind"/> may stand at (x, z) turned <paramref name="yawStep"/>: inside the lot, off every
        /// zone (the gate may straddle path zones) and clear of every other piece. <paramref name="ignoreId"/> is the piece being moved.
        /// Cost, money and the limits on count are the ledger's.
        /// </summary>
        public static DecorResult CheckSpot(DecorKind kind, float x, float z, byte yawStep, IReadOnlyList<DecorPiece> pieces, int ignoreId,
            IReadOnlyList<DecorZone> zones)
        {
            var definition = DecorCatalog.Get(kind);
            if (definition == null)
            {
                return DecorResult.UnknownPiece;
            }

            if (float.IsNaN(x) || float.IsNaN(z) || yawStep >= DecorTuning.YawSteps)
            {
                return DecorResult.NotAvailable;
            }

            var footprint = new DecorFootprint(x, z, definition.HalfWidth, definition.HalfDepth, yawStep * (360f / DecorTuning.YawSteps));
            if (!footprint.InsideSquare(DecorTuning.LotHalf))
            {
                return DecorResult.OutsideLot;
            }

            foreach (var zone in zones)
            {
                if (definition.SpansPaths && zone.IsPath)
                {
                    continue;
                }

                if (zone.Hits(footprint))
                {
                    return DecorResult.InTheWay;
                }
            }

            foreach (var other in pieces)
            {
                if (other.Id != ignoreId && footprint.Overlaps(other.Footprint, 0.1f))
                {
                    return DecorResult.TouchesAnother;
                }
            }

            return DecorResult.Ok;
        }
    }
}
