using System.Collections.Generic;
using CircusGame.Night;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// The caravan interior (LOT-7, LOT-7b): until the crew buys the big top's back room, the factory works in a narrow,
    /// cramped slice of the grey-box room, the east strip behind a wall at x = 2.5 with the door on its east side. This
    /// component moves the blending and rolling stations into that slice (and back when the big top room is bought),
    /// shows the wall, and tells <see cref="CrewView"/> where the crew stands. Every machine decides from the synced
    /// expansions, so nothing is sent. The server reads station positions from the same markers, so reach checks follow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanLayout : MonoBehaviour
    {
        /// <summary>X of the wall that cuts the caravan off from the rest of the room.</summary>
        public const float WallX = 2.5f;

        static readonly Dictionary<FactoryTarget, StationPose> s_Caravan = new Dictionary<FactoryTarget, StationPose>
        {
            { FactoryTarget.TobaccoShelf, new StationPose(new Vector3(3.3f, 0.75f, 27.3f), new Vector3(1f, 1.5f, 2.4f)) },
            { FactoryTarget.Workbench, new StationPose(new Vector3(5.9f, 0.45f, 28.7f), new Vector3(3.6f, 0.9f, 1.4f)) },
            { FactoryTarget.BlendBowl, new StationPose(new Vector3(3.3f, 1.0f, 23.4f), new Vector3(0.6f, 0.2f, 0.6f)) },
            { FactoryTarget.CherryJar, new StationPose(new Vector3(3.4f, 1.07f, 22.2f), new Vector3(0.3f, 0.35f, 0.3f)) },
            { FactoryTarget.ChiliJar, new StationPose(new Vector3(3.4f, 1.07f, 24.2f), new Vector3(0.3f, 0.35f, 0.3f)) },
            { FactoryTarget.WizardDustJar, new StationPose(new Vector3(3.4f, 1.07f, 24.7f), new Vector3(0.3f, 0.35f, 0.3f)) },
            { FactoryTarget.RollingTable, new StationPose(new Vector3(5.0f, 0.45f, 20.9f), new Vector3(2.4f, 0.9f, 1.2f)) },
            { FactoryTarget.PackHolder, new StationPose(new Vector3(7.0f, 0.55f, 20.9f), new Vector3(0.8f, 1.1f, 0.8f)) },
        };

        static readonly StationPose s_BlendingTableCaravan = new StationPose(new Vector3(3.3f, 0.45f, 23.4f), new Vector3(1.2f, 0.9f, 3.2f));

        readonly Dictionary<FactoryTarget, StationPose> m_Big = new Dictionary<FactoryTarget, StationPose>();
        Transform m_BlendingTable;
        StationPose m_BlendingTableBig;
        GameObject m_Wall;
        bool? m_Applied;

        /// <summary>True while the crew still works in the caravan (the big top room is not bought). Read by <see cref="CrewView"/>.</summary>
        public static bool InCaravan { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            InCaravan = false;
        }

        /// <summary>Where a crew member stands at a post in the current stage, and which way they face.</summary>
        public static Vector3 CrewSpot(FactoryTarget post, Vector3 bigSpot, float bigYaw, out float yaw)
        {
            if (InCaravan)
            {
                if (post == FactoryTarget.BlendBowl)
                {
                    yaw = 270f;
                    return new Vector3(4.6f, 0f, 23.4f);
                }

                yaw = 180f;
                return new Vector3(5.0f, 0f, 22.3f);
            }

            yaw = bigYaw;
            return bigSpot;
        }

        /// <summary>Where idle crew wait: in the big room's bunks, or outside the caravan's door.</summary>
        public static Vector3 BunkSpot(int slot, float halfHeight, Vector3 bigSpot)
        {
            if (!InCaravan)
            {
                return bigSpot;
            }

            var row = slot / 4;
            var column = slot % 4;
            return new Vector3(10.2f + row * 1.3f, halfHeight, 21.5f + column * 1.5f);
        }

        void LateUpdate()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null)
            {
                return;
            }

            var caravan = !factory.Expansions.Has(Expansion.BigTopRoom);
            InCaravan = caravan;
            if (m_Applied == caravan)
            {
                return;
            }

            if (!Capture())
            {
                return;
            }

            foreach (var pair in s_Caravan)
            {
                if (FactoryTargetMarker.TryGet(pair.Key, out var marker))
                {
                    Apply(marker.transform, caravan ? pair.Value : m_Big[pair.Key]);
                }
            }

            if (m_BlendingTable != null)
            {
                Apply(m_BlendingTable, caravan ? s_BlendingTableCaravan : m_BlendingTableBig);
            }

            if (m_Wall != null)
            {
                m_Wall.SetActive(caravan);
            }

            m_Applied = caravan;
        }

        /// <summary>Remembers where the stations stand in the big room the first time they are all there.</summary>
        bool Capture()
        {
            if (m_Big.Count == s_Caravan.Count)
            {
                return true;
            }

            foreach (var target in s_Caravan.Keys)
            {
                if (!FactoryTargetMarker.TryGet(target, out _))
                {
                    return false;
                }
            }

            foreach (var target in s_Caravan.Keys)
            {
                FactoryTargetMarker.TryGet(target, out var marker);
                m_Big[target] = new StationPose(marker.transform.localPosition, marker.transform.localScale);
            }

            FactoryTargetMarker.TryGet(FactoryTarget.BlendBowl, out var bowl);
            var root = bowl.transform.parent;
            m_BlendingTable = root != null ? root.Find("Blending table") : null;
            if (m_BlendingTable != null)
            {
                m_BlendingTableBig = new StationPose(m_BlendingTable.localPosition, m_BlendingTable.localScale);
            }

            var wall = root != null ? root.Find("Caravan wall") : null;
            m_Wall = wall != null ? wall.gameObject : null;
            return true;
        }

        static void Apply(Transform target, StationPose pose)
        {
            target.localPosition = pose.Position;
            target.localScale = pose.Scale;
        }

        readonly struct StationPose
        {
            public StationPose(Vector3 position, Vector3 scale)
            {
                Position = position;
                Scale = scale;
            }

            public Vector3 Position { get; }

            public Vector3 Scale { get; }
        }
    }
}
