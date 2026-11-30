using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>One connected structure on the stage and how stable it is, as worked out by <see cref="StageStability"/>.</summary>
    public sealed class StageStructure
    {
        public readonly List<int> PartIds = new List<int>();

        /// <summary>Lowest part id; stays the same while the structure grows, so it identifies it between updates.</summary>
        public int Key;

        public float HeightMeters;
        public Vector2 BaseCenter;
        public Vector2 BaseSize;
        public Vector2 CenterOfMass;
        public float MassKg;

        /// <summary>How far the centre of mass is from the middle of the base: 0 = centred, 1 = at the edge.</summary>
        public float Lean;

        /// <summary>Which way it leans (and falls), unit vector in XZ.</summary>
        public Vector2 LeanDirection;

        /// <summary>Height divided by the narrowest side of the base.</summary>
        public float Slenderness;

        /// <summary>0 = rock solid, 1 = sways as much as anything can.</summary>
        public float Sway;

        public bool WillTopple;

        /// <summary>Number of players standing on it.</summary>
        public int Riders;
    }
}
