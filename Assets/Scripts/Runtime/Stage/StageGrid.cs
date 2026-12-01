using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Grid maths for the stage builder. Positions are stored as whole grid units of 0.25 m, so every machine
    /// agrees exactly on where a part is and which parts touch. Coarser grids (0.5 m, 1 m) only change snapping.
    /// </summary>
    public static class StageGrid
    {
        public const int UnitsPerMeter = 4;
        public const float MetersPerUnit = 1f / UnitsPerMeter;

        /// <summary>Rotation is stored in 15 degree steps (0-23).</summary>
        public const int RotationSteps = 24;
        public const float DegreesPerStep = 360f / RotationSteps;

        /// <summary>The grid sizes the player can cycle through, in units: 1 m, 0.5 m and 0.25 m.</summary>
        public static readonly int[] GridSteps = { 4, 2, 1 };

        /// <summary>Snaps a coordinate in metres to the nearest multiple of <paramref name="stepUnits"/>.</summary>
        public static int SnapUnits(float meters, int stepUnits)
        {
            var step = Mathf.Max(1, stepUnits);
            return Mathf.RoundToInt(meters * UnitsPerMeter / step) * step;
        }

        /// <summary>Snaps a bottom-centre point: X and Z to the grid step, Y always to whole units and never below the floor.</summary>
        public static Vector3Int SnapBottom(Vector3 meters, int stepUnits)
        {
            return new Vector3Int(
                SnapUnits(meters.x, stepUnits),
                Mathf.Max(0, Mathf.RoundToInt(meters.y * UnitsPerMeter)),
                SnapUnits(meters.z, stepUnits));
        }

        public static Vector3 ToMeters(Vector3Int units) => new Vector3(units.x, units.y, units.z) * MetersPerUnit;

        /// <summary>
        /// World position of the stage's floor centre (grid cell 0, 0, 0). Zero in the stage builder test scene; the
        /// show ring moves it to the ring (SB-10). The stage is never rotated, only moved.
        /// </summary>
        public static Vector3 Origin { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Origin = Vector3.zero;

        /// <summary>World position of a point given in grid units.</summary>
        public static Vector3 ToWorld(Vector3Int units) => Origin + ToMeters(units);

        /// <summary>A world position in stage metres (relative to <see cref="Origin"/>).</summary>
        public static Vector3 ToLocal(Vector3 world) => world - Origin;

        /// <summary>A stage-metre position back in the world.</summary>
        public static Vector3 ToWorld(Vector3 stageMeters) => Origin + stageMeters;

        public static int NormalizeRotation(int steps) => ((steps % RotationSteps) + RotationSteps) % RotationSteps;

        /// <summary>
        /// Width (X) and depth (Z) in units of a footprint after rotating it. Quarter turns are exact; other angles
        /// use the rounded-up bounding box, so the overlap test is a little strict for diagonal parts.
        /// </summary>
        public static Vector2Int RotatedFootprint(int sizeX, int sizeZ, int rotation)
        {
            var r = NormalizeRotation(rotation);
            if (r % 6 == 0)
            {
                return (r / 6) % 2 == 0 ? new Vector2Int(sizeX, sizeZ) : new Vector2Int(sizeZ, sizeX);
            }

            var radians = r * DegreesPerStep * Mathf.Deg2Rad;
            var c = Mathf.Abs(Mathf.Cos(radians));
            var s = Mathf.Abs(Mathf.Sin(radians));
            return new Vector2Int(
                Mathf.CeilToInt(c * sizeX + s * sizeZ - 0.001f),
                Mathf.CeilToInt(s * sizeX + c * sizeZ - 0.001f));
        }
    }
}
