using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>Keeps the art truck's paint material on the colour the grey-box truck would wear (level paint or a bought paint job, #79).</summary>
    sealed class TruckPaintSync : MonoBehaviour
    {
        TruckController m_Truck;
        Material m_Paint;
        Color m_Applied;
        bool m_HasApplied;

        public void Initialize(TruckController truck, Material paint)
        {
            m_Truck = truck;
            m_Paint = paint;
        }

        void Update()
        {
            if (m_Truck == null || m_Paint == null)
            {
                return;
            }

            var colour = m_Truck.PaintColor;
            if (m_HasApplied && colour == m_Applied)
            {
                return;
            }

            m_HasApplied = true;
            m_Applied = colour;
            GeneratedMeshes.SetColor(m_Paint, colour);
        }

        void OnDestroy()
        {
            if (m_Paint != null)
            {
                Destroy(m_Paint);
            }
        }
    }
}
