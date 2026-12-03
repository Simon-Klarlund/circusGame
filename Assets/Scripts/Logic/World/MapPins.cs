using System.Collections.Generic;

namespace CircusGame.World
{
    /// <summary>The player's own pins on the map (like GTA's): click bare ground to drop one, click it again to take it away. Local only.</summary>
    public sealed class MapPins
    {
        public const int Max = 10;

        readonly List<float> m_X = new List<float>();
        readonly List<float> m_Z = new List<float>();

        public int Count => m_X.Count;

        public float X(int i) => m_X[i];

        public float Z(int i) => m_Z[i];

        /// <summary>Removes the pin within <paramref name="radius"/> metres of (x, z), or else adds one there. False when nothing changed (the list is full).</summary>
        public bool Toggle(float x, float z, float radius)
        {
            for (var i = 0; i < m_X.Count; i++)
            {
                var dx = m_X[i] - x;
                var dz = m_Z[i] - z;
                if (dx * dx + dz * dz <= radius * radius)
                {
                    m_X.RemoveAt(i);
                    m_Z.RemoveAt(i);
                    return true;
                }
            }

            if (m_X.Count >= Max)
            {
                return false;
            }

            m_X.Add(x);
            m_Z.Add(z);
            return true;
        }

        public void Clear()
        {
            m_X.Clear();
            m_Z.Clear();
        }
    }
}
