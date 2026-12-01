using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>What one kind of scrap part is: name, size, how it is held up and how heavy it is.</summary>
    public sealed class StagePartDefinition
    {
        public StagePartKind Kind { get; }

        /// <summary>English name shown in the builder.</summary>
        public string Name { get; }

        /// <summary>English one-line hint shown in the builder.</summary>
        public string Hint { get; }

        /// <summary>Size in grid units at length 1.</summary>
        public Vector3Int BaseSize { get; }

        /// <summary>Axis that the length setting stretches (0 = X, 1 = Y, 2 = Z), or -1 for a fixed size.</summary>
        public int StretchAxis { get; }

        public int MaxLength { get; }

        public StageMount Mount { get; }

        /// <summary>True when other parts can stand on top of it or hang under it.</summary>
        public bool CarriesLoad { get; }

        /// <summary>Mass at length 1, used for the centre of mass when deciding what tips over.</summary>
        public float MassKg { get; }

        public StagePartDefinition(StagePartKind kind, string name, string hint, Vector3Int baseSize, int stretchAxis,
            int maxLength, StageMount mount, bool carriesLoad, float massKg)
        {
            Kind = kind;
            Name = name;
            Hint = hint;
            BaseSize = baseSize;
            StretchAxis = stretchAxis;
            MaxLength = Mathf.Max(1, maxLength);
            Mount = mount;
            CarriesLoad = carriesLoad;
            MassKg = massKg;
        }

        public bool CanStretch => StretchAxis >= 0 && MaxLength > 1;

        public bool IsValidLength(int length) => length >= 1 && length <= MaxLength;

        public Vector3Int SizeFor(int length)
        {
            var size = BaseSize;
            if (StretchAxis >= 0)
            {
                size[StretchAxis] *= Mathf.Clamp(length, 1, MaxLength);
            }

            return size;
        }

        public float MassFor(int length) => StretchAxis >= 0 ? MassKg * Mathf.Clamp(length, 1, MaxLength) : MassKg;
    }
}
