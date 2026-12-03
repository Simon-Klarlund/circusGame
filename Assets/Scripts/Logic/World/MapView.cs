using System;

namespace CircusGame.World
{
    /// <summary>
    /// The camera of the full-screen and phone map: which ground point is in the middle of the panel and how many pixels
    /// one metre takes. Zoom and pan are clamped so the panel never shows more than the play area. North is up.
    /// </summary>
    public sealed class MapView
    {
        public const float MaxScale = 3f;

        readonly float m_MinX;
        readonly float m_MaxX;
        readonly float m_MinZ;
        readonly float m_MaxZ;

        public MapView(float minX, float maxX, float minZ, float maxZ)
        {
            if (maxX <= minX || maxZ <= minZ)
            {
                throw new ArgumentException("The map must have a size.");
            }

            m_MinX = minX;
            m_MaxX = maxX;
            m_MinZ = minZ;
            m_MaxZ = maxZ;
            ViewWidth = 100f;
            ViewHeight = 100f;
            FitAll();
        }

        public float CenterX { get; private set; }

        public float CenterZ { get; private set; }

        /// <summary>Pixels per metre.</summary>
        public float Scale { get; private set; }

        public float ViewWidth { get; private set; }

        public float ViewHeight { get; private set; }

        /// <summary>The scale at which the whole play area fits in the panel.</summary>
        public float MinScale => Math.Min(ViewWidth / (m_MaxX - m_MinX), ViewHeight / (m_MaxZ - m_MinZ));

        public void Resize(float width, float height)
        {
            if (width <= 0f || height <= 0f)
            {
                return;
            }

            ViewWidth = width;
            ViewHeight = height;
            Clamp();
        }

        public float ToScreenX(float x) => ViewWidth * 0.5f + (x - CenterX) * Scale;

        public float ToScreenY(float z) => ViewHeight * 0.5f - (z - CenterZ) * Scale;

        public float ToWorldX(float px) => CenterX + (px - ViewWidth * 0.5f) / Scale;

        public float ToWorldZ(float py) => CenterZ - (py - ViewHeight * 0.5f) / Scale;

        public bool Contains(float x, float z) => x >= m_MinX && x <= m_MaxX && z >= m_MinZ && z <= m_MaxZ;

        public void FitAll()
        {
            Scale = MinScale;
            CenterX = (m_MinX + m_MaxX) * 0.5f;
            CenterZ = (m_MinZ + m_MaxZ) * 0.5f;
            Clamp();
        }

        /// <summary>Centres on a ground point showing about <paramref name="metresAcross"/> metres over the panel's width.</summary>
        public void CentreOn(float x, float z, float metresAcross)
        {
            Scale = ViewWidth / Math.Max(1f, metresAcross);
            CenterX = x;
            CenterZ = z;
            Clamp();
        }

        /// <summary>Zooms by <paramref name="factor"/> keeping the ground under the pixel (px, py) where it is.</summary>
        public void ZoomAt(float px, float py, float factor)
        {
            var wx = ToWorldX(px);
            var wz = ToWorldZ(py);
            Scale *= factor;
            Clamp();
            CenterX += wx - ToWorldX(px);
            CenterZ += wz - ToWorldZ(py);
            Clamp();
        }

        /// <summary>Drags the map by a pixel movement of the mouse.</summary>
        public void Pan(float dxPixels, float dyPixels)
        {
            CenterX -= dxPixels / Scale;
            CenterZ += dyPixels / Scale;
            Clamp();
        }

        void Clamp()
        {
            Scale = Math.Max(MinScale, Math.Min(MaxScale, Scale));
            CenterX = ClampAxis(CenterX, m_MinX, m_MaxX, ViewWidth * 0.5f / Scale);
            CenterZ = ClampAxis(CenterZ, m_MinZ, m_MaxZ, ViewHeight * 0.5f / Scale);
        }

        static float ClampAxis(float value, float min, float max, float half) =>
            half * 2f >= max - min ? (min + max) * 0.5f : Math.Max(min + half, Math.Min(max - half, value));
    }
}
