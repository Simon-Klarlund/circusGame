using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Axis-aligned box in half grid units (0.125 m), so parts with an odd width centred on a grid point still
    /// have whole-number edges. Touching faces don't count as overlapping.
    /// </summary>
    public readonly struct GridBox
    {
        /// <summary>Metres per half unit.</summary>
        public const float MetersPerHalfUnit = StageGrid.MetersPerUnit * 0.5f;

        public readonly Vector3Int Min;
        public readonly Vector3Int Max;

        public GridBox(Vector3Int min, Vector3Int max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>The box of a part whose bottom centre is at <paramref name="cell"/> (units).</summary>
        public static GridBox ForPart(Vector3Int cell, Vector3Int sizeUnits, int rotation)
        {
            var footprint = StageGrid.RotatedFootprint(sizeUnits.x, sizeUnits.z, rotation);
            return new GridBox(
                new Vector3Int(2 * cell.x - footprint.x, 2 * cell.y, 2 * cell.z - footprint.y),
                new Vector3Int(2 * cell.x + footprint.x, 2 * (cell.y + sizeUnits.y), 2 * cell.z + footprint.y));
        }

        public bool Overlaps(GridBox other) => OverlapsXZ(other) && Min.y < other.Max.y && other.Min.y < Max.y;

        public bool OverlapsXZ(GridBox other) =>
            Min.x < other.Max.x && other.Min.x < Max.x && Min.z < other.Max.z && other.Min.z < Max.z;

        public float TopMeters => Max.y * MetersPerHalfUnit;

        public Vector2 CenterXZMeters => new Vector2(Min.x + Max.x, Min.z + Max.z) * (0.5f * MetersPerHalfUnit);

        public Vector2 SizeXZMeters => new Vector2(Max.x - Min.x, Max.z - Min.z) * MetersPerHalfUnit;

        /// <summary>True when the point (metres) is inside the footprint, grown by <paramref name="margin"/> metres.</summary>
        public bool ContainsXZ(Vector3 meters, float margin)
        {
            var x = meters.x / MetersPerHalfUnit;
            var z = meters.z / MetersPerHalfUnit;
            var m = margin / MetersPerHalfUnit;
            return x >= Min.x - m && x <= Max.x + m && z >= Min.z - m && z <= Max.z + m;
        }
    }
}
