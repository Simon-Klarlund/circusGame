using System;

namespace CircusGame.World
{
    /// <summary>Turns ground positions (x and z in metres) into spots on the phone map, north up. Plain maths so it can be tested.</summary>
    public sealed class MapProjector
    {
        readonly float m_MinX;
        readonly float m_MinZ;
        readonly float m_Width;
        readonly float m_Depth;

        public MapProjector(float minX, float maxX, float minZ, float maxZ)
        {
            if (maxX <= minX || maxZ <= minZ)
            {
                throw new ArgumentException("Kortet skal have en størrelse.");
            }

            m_MinX = minX;
            m_MinZ = minZ;
            m_Width = maxX - minX;
            m_Depth = maxZ - minZ;
        }

        /// <summary>The projector for Braila's yard.</summary>
        public static MapProjector Braila() => new MapProjector(MapTuning.MinX, MapTuning.MaxX, MapTuning.MinZ, MapTuning.MaxZ);

        /// <summary>Where the position lands on the map. Positions outside the map are pinned to its edge.</summary>
        public MapPoint Project(float x, float z) => new MapPoint(Clamp01((x - m_MinX) / m_Width), Clamp01(1f - (z - m_MinZ) / m_Depth));

        /// <summary>A length in metres as a share of the map's width.</summary>
        public float ScaleX(float metres) => metres / m_Width;

        /// <summary>A length in metres as a share of the map's height.</summary>
        public float ScaleY(float metres) => metres / m_Depth;

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
