using CircusGame.DayNight;
using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Shows the puzzle state on the grey-box houses of every machine: the night door's leaf disappears and a lit opening
    /// shows at night, and the hatch lid is gone once the hidden plate has been pressed. It only reads state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EasterEggView : MonoBehaviour
    {
        GameObject m_DoorLeaf;
        GameObject m_DoorOpening;
        GameObject m_HatchLid;
        GameObject m_HatchHole;

        /// <summary>Finds the named parts built by <see cref="EasterEggLevel"/>.</summary>
        public void Initialize(GameObject level)
        {
            m_DoorLeaf = Find(level, EasterEggLevel.DoorLeaf);
            m_DoorOpening = Find(level, EasterEggLevel.DoorOpening);
            m_HatchLid = Find(level, EasterEggLevel.HatchLid);
            m_HatchHole = Find(level, EasterEggLevel.HatchHole);
        }

        static GameObject Find(GameObject level, string partName)
        {
            // Parts start inactive in some cases, so search the whole tree including inactive children.
            foreach (var child in level.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == partName)
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var night = cycle != null && cycle.IsRunning && cycle.State.IsNight;
            Set(m_DoorLeaf, !night);
            Set(m_DoorOpening, night);

            var network = EasterEggNetwork.Current;
            var open = network != null && network.HatchOpen;
            Set(m_HatchLid, !open);
            Set(m_HatchHole, open);
        }

        static void Set(GameObject part, bool active)
        {
            if (part != null && part.activeSelf != active)
            {
                part.SetActive(active);
            }
        }
    }
}
