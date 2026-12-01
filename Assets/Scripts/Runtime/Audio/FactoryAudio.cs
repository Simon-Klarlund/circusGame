using CircusGame.Night;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The night factory's sounds, without touching the night code. Every machine has the factory's state (the host's
    /// real one, or the mirror a client gets after each change), so this compares the state before and after each change
    /// and plays 3D sounds at the stations: spoon in the bowl, paper rustle when something is rolled, a snap when a pack
    /// fills up or is taken, and a thud when something lands on the workbench.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FactoryAudio : MonoBehaviour
    {
        BackRoomNetwork m_Network;
        BackRoomFactory m_Factory;
        bool m_Seeded;
        int m_Workbench;
        int m_Scoops;
        bool m_BowlHasTobacco;
        int m_Rolled;
        bool m_RollingHasBlend;
        bool m_PackFull;
        int m_CigarTurns;

        void OnDestroy()
        {
            Unbind();
        }

        void Update()
        {
            // The back room network is added at startup, but its state only appears once a session is running.
            var network = BackRoomNetwork.Current;
            if (network != m_Network)
            {
                Unbind();
                m_Network = network;
                if (m_Network != null)
                {
                    m_Network.FactoryChanged += OnFactoryChanged;
                }
            }
        }

        void Unbind()
        {
            if (m_Network != null)
            {
                m_Network.FactoryChanged -= OnFactoryChanged;
                m_Network = null;
            }
        }

        void OnFactoryChanged()
        {
            var factory = m_Network != null ? m_Network.Factory : null;
            if (factory == null)
            {
                m_Factory = null;
                m_Seeded = false;
                return;
            }

            var workbench = factory.Workbench.Count;
            var scoops = factory.Bowl.Scoops;
            var bowlHasTobacco = factory.Bowl.HasTobacco;
            var rolled = factory.CigarettesRolled;
            var rollingHasBlend = !factory.RollingBlend.IsEmpty;
            var packFull = factory.PackHolder.IsFull;
            var cigarTurns = factory.Cigars.Turns;

            // A new session or the first state to arrive is a starting point, not something that just happened.
            if (m_Seeded && factory == m_Factory)
            {
                if (workbench > m_Workbench)
                {
                    PlayAt(FactoryTarget.Workbench, FactorySounds.WorkbenchThud);
                }

                if (scoops > m_Scoops || (bowlHasTobacco && !m_BowlHasTobacco))
                {
                    PlayAt(FactoryTarget.BlendBowl, FactorySounds.BowlStir);
                }

                if (rolled > m_Rolled || (rollingHasBlend && !m_RollingHasBlend))
                {
                    PlayAt(FactoryTarget.RollingTable, FactorySounds.PaperRustle);
                }

                if (packFull != m_PackFull)
                {
                    PlayAt(FactoryTarget.PackHolder, FactorySounds.PackSnap);
                }

                // Each wrap turn at the cigar bench (#46) rustles like rolling paper.
                if (cigarTurns > m_CigarTurns)
                {
                    PlayAt(FactoryTarget.CigarBench, FactorySounds.PaperRustle);
                }
            }

            m_Factory = factory;
            m_Seeded = true;
            m_Workbench = workbench;
            m_Scoops = scoops;
            m_BowlHasTobacco = bowlHasTobacco;
            m_Rolled = rolled;
            m_RollingHasBlend = rollingHasBlend;
            m_PackFull = packFull;
            m_CigarTurns = cigarTurns;
        }

        static void PlayAt(FactoryTarget target, AudioClip clip)
        {
            if (FactoryTargetMarker.TryGet(target, out var marker))
            {
                SpatialSound.PlayAt(clip, marker.transform.position, AudioTuning.FactoryVolume, AudioTuning.FactoryMinDistance,
                    AudioTuning.FactoryMaxDistance, Random.Range(0.95f, 1.05f));
            }
        }
    }
}
