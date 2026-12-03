namespace CircusGame.Decor
{
    /// <summary>One piece standing on the lot (#502): where it is, in metres on the ground, and which way it faces in 15 degree steps.</summary>
    public readonly struct DecorPiece
    {
        public readonly int Id;
        public readonly DecorKind Kind;
        public readonly float X;
        public readonly float Z;
        public readonly byte YawStep;

        public DecorPiece(int id, DecorKind kind, float x, float z, byte yawStep)
        {
            Id = id;
            Kind = kind;
            X = x;
            Z = z;
            YawStep = yawStep;
        }

        /// <summary>Degrees about Y; the piece's front looks along (sin yaw, cos yaw), like a Unity transform.</summary>
        public float YawDegrees => YawStep * (360f / DecorTuning.YawSteps);

        public DecorPiece At(float x, float z, byte yawStep) => new DecorPiece(Id, Kind, x, z, yawStep);

        /// <summary>The ground footprint of this piece.</summary>
        public DecorFootprint Footprint
        {
            get
            {
                var definition = DecorCatalog.Get(Kind);
                return new DecorFootprint(X, Z, definition != null ? definition.HalfWidth : 0.5f, definition != null ? definition.HalfDepth : 0.5f, YawDegrees);
            }
        }
    }
}
