using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows the back room expansions the crew has bought (#38, #46): the back room building itself only stands once the big top room is
    /// bought (before that the crew rolls in the caravan); the rolling machine, the secret room's hatch and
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
        GameObject m_RackObject;
        readonly GameObject[] m_Growing = new GameObject[6];
        float m_RackBaseWidth;
        GameObject[] m_Shell;

        // BackRoomLevel's building itself. Until the big top room is bought the crew rolls in the caravan, so the lot has no back room building.
        static readonly string[] k_ShellParts = { "Floor", "Wall South", "Wall West", "Wall East (south)", "Wall East (north)", "Door lintel", "Roof", "Lamp" };

        void LateUpdate()
        {
            // Stations are found while they are still active; once cached they can be switched off and on.
            Cache(ref m_Machine, FactoryTarget.RollingMachine);
            Cache(ref m_Hatch, FactoryTarget.SecretRoom);
            Cache(ref m_CigarBench, FactoryTarget.CigarBench);
            if (m_Rack == null && FactoryTargetMarker.TryGet(FactoryTarget.DryingRack, out var rack))
            {
                m_Rack = rack.transform;
                m_RackObject = rack.gameObject;
                m_RackBaseWidth = m_Rack.localScale.x;
            }

            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            var owned = factory != null ? factory.Expansions : null;

            // In the caravan (LOT-7) there is no growing or drying; those stations come with the big top's back room.
            var bigTop = owned != null && owned.Has(Expansion.BigTopRoom);
            Cache(ref m_Growing[0], FactoryTarget.SeedTray);
            for (var i = 0; i < GrowTuning.PlantBoxCount; i++)
            {
                Cache(ref m_Growing[1 + i], (FactoryTarget)((int)FactoryTarget.PlantBox1 + i));
            }

            foreach (var station in m_Growing)
            {
                SetActive(station, bigTop);
            }

            SetActive(m_RackObject, bigTop);
            if (m_Shell == null)
            {
                var room = GameObject.Find("Back room (night factory)");
                if (room != null)
                {
                    var parts = new System.Collections.Generic.List<GameObject>();
                    foreach (Transform child in room.transform)
                    {
                        if (System.Array.IndexOf(k_ShellParts, child.name) >= 0)
                        {
                            parts.Add(child.gameObject);
                        }
                    }

                    m_Shell = parts.ToArray();
                }
            }

            if (m_Shell != null)
            {
                foreach (var part in m_Shell)
                {
                    SetActive(part, bigTop);
                }
            }

            SetActive(m_Machine, bigTop && owned.Has(Expansion.RollingMachine));
            SetActive(m_Hatch, bigTop && owned.Has(Expansion.SecretRoom));
            SetActive(m_CigarBench, bigTop && owned.Has(Expansion.CigarBench));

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
