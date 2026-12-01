using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows the back room expansions the crew has bought (#38, #46): the rolling machine, the secret room's hatch and
    /// the cigar bench only exist once bought, and the drying rack gets wider with its extra hooks. Purely visual and local; it reads the
    /// synced factory state. Deactivating a station also unregisters its <see cref="FactoryTargetMarker"/>, so nobody
    /// can look at or use a station the crew doesn't have.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExpansionView : MonoBehaviour
    {
        const float k_BiggerRackWidth = 4f;

        GameObject m_Machine;
        GameObject m_Hatch;
        GameObject m_CigarBench;
        Transform m_Rack;
        float m_RackBaseWidth;

        void LateUpdate()
        {
            // Stations are found while they are still active; once cached they can be switched off and on.
            Cache(ref m_Machine, FactoryTarget.RollingMachine);
            Cache(ref m_Hatch, FactoryTarget.SecretRoom);
            Cache(ref m_CigarBench, FactoryTarget.CigarBench);
            if (m_Rack == null && FactoryTargetMarker.TryGet(FactoryTarget.DryingRack, out var rack))
            {
                m_Rack = rack.transform;
                m_RackBaseWidth = m_Rack.localScale.x;
            }

            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            var owned = factory != null ? factory.Expansions : null;

            SetActive(m_Machine, owned != null && owned.Has(Expansion.RollingMachine));
            SetActive(m_Hatch, owned != null && owned.Has(Expansion.SecretRoom));
            SetActive(m_CigarBench, owned != null && owned.Has(Expansion.CigarBench));

            if (m_Rack != null)
            {
                var scale = m_Rack.localScale;
                var width = owned != null && owned.Has(Expansion.BiggerRack) ? k_BiggerRackWidth : m_RackBaseWidth;
                if (!Mathf.Approximately(scale.x, width))
                {
                    m_Rack.localScale = new Vector3(width, scale.y, scale.z);
                }
            }
        }

        static void Cache(ref GameObject slot, FactoryTarget target)
        {
            if (slot == null && FactoryTargetMarker.TryGet(target, out var marker))
            {
                slot = marker.gameObject;
            }
        }

        static void SetActive(GameObject station, bool active)
        {
            if (station != null && station.activeSelf != active)
            {
                station.SetActive(active);
            }
        }
    }
}
