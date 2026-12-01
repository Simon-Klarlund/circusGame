using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// One placed part. <see cref="Cell"/> is the bottom centre in grid units. This is the whole networked state
    /// of a part; every machine builds the same geometry from it.
    /// </summary>
    public readonly struct StagePart
    {
        /// <summary>Server-assigned id, starting at 1. 0 means "not placed yet".</summary>
        public readonly int Id;
        public readonly StagePartKind Kind;
        public readonly Vector3Int Cell;
        /// <summary>Yaw in 15 degree steps (0-23).</summary>
        public readonly byte Rotation;
        /// <summary>Length multiplier along the part's stretch axis (1 = base size).</summary>
        public readonly byte Length;
        /// <summary>Index into <see cref="StagePalette.Colors"/>.</summary>
        public readonly byte Color;

        public StagePart(int id, StagePartKind kind, Vector3Int cell, int rotation, int length, int color)
        {
            Id = id;
            Kind = kind;
            Cell = cell;
            Rotation = (byte)StageGrid.NormalizeRotation(rotation);
            Length = (byte)Mathf.Clamp(length, 0, 255);
            Color = (byte)Mathf.Clamp(color, 0, 255);
        }

        public StagePart WithId(int id) => new StagePart(id, Kind, Cell, Rotation, Length, Color);

        public StagePartDefinition Definition => StagePartCatalog.Get(Kind);

        public Vector3Int SizeUnits => Definition.SizeFor(Length);

        public float YawDegrees => Rotation * StageGrid.DegreesPerStep;

        public GridBox Box => GridBox.ForPart(Cell, SizeUnits, Rotation);

        /// <summary>Bottom centre in stage metres (relative to <see cref="StageGrid.Origin"/>).</summary>
        public Vector3 BottomCenterMeters => StageGrid.ToMeters(Cell);

        /// <summary>Bottom centre in the world.</summary>
        public Vector3 BottomCenterWorld => StageGrid.ToWorld(Cell);

        /// <summary>The part's yaw as a rotation.</summary>
        public Quaternion WorldRotation => Quaternion.Euler(0f, YawDegrees, 0f);
    }
}
