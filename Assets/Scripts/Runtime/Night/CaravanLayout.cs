using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// The caravan interior (LOT-7, #501): until the crew buys the big top's back room, the factory works inside the parked
    /// caravan (<see cref="CircusGame.Lot.CaravanView"/>). This component moves the blending and rolling stations into it at the
    /// engine-free <see cref="CaravanInterior"/> slots (and back to the big room when the big top room is bought), and tells
    /// <see cref="CrewView"/> where the crew stands. While the caravan is hitched to the truck the stations are hidden and
    /// non-solid. Every machine decides from the synced expansions and lot state, so nothing is sent. The server reads station
    /// positions from the same markers, so reach checks follow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanLayout : MonoBehaviour
    {
        readonly Dictionary<FactoryTarget, StationPose> m_Big = new Dictionary<FactoryTarget, StationPose>();
        Transform m_BlendingTable;
        StationPose m_BlendingTableBig;
        bool? m_Applied;
        bool? m_Present;

        /// <summary>True while the crew still works in the caravan (the big top room is not bought). Read by <see cref="CrewView"/>.</summary>
        public static bool InCaravan { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            InCaravan = false;
        }

        static Vector3 ToWorld(float x, float y, float z)
        {
            CaravanInterior.ToWorld(CaravanInterior.ParkedX, CaravanInterior.ParkedZ, CaravanInterior.ParkedYaw, x, z, out var wx, out var wz);
            return new Vector3(wx, y, wz);
        }

        static StationPose PoseOf(CaravanSlot slot)
        {
            CaravanInterior.WorldSize(CaravanInterior.ParkedYaw, slot.SizeX, slot.SizeZ, out var sx, out var sz);
            return new StationPose(ToWorld(slot.X, CaravanInterior.FloorY + slot.Y, slot.Z), new Vector3(sx, slot.SizeY, sz));
        }

        /// <summary>Where a crew member stands at a post in the current stage, and which way they face.</summary>
        public static Vector3 CrewSpot(FactoryTarget post, Vector3 bigSpot, float bigYaw, out float yaw)
        {
            if (InCaravan)
            {
                CaravanInterior.CrewSpot(post, out var x, out var z, out var localYaw);
                yaw = Mathf.Repeat(CaravanInterior.ParkedYaw + localYaw, 360f);
                return ToWorld(x, CaravanInterior.FloorY, z);
            }

            yaw = bigYaw;
            return bigSpot;
        }

        /// <summary>Where idle crew wait: in the big room's bunks, or beside the caravan.</summary>
        public static Vector3 BunkSpot(int slot, float halfHeight, Vector3 bigSpot)
        {
            if (!InCaravan)
            {
                return bigSpot;
            }

            CaravanInterior.BunkSpot(slot, out var x, out var z);
            return ToWorld(x, halfHeight, z);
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
            var present = !caravan || CircusGame.Lot.CaravanView.IsParked;
            if (m_Applied == caravan && m_Present == present)
            {
                return;
            }

            if (!Capture())
            {
                return;
            }

            foreach (var slot in CaravanInterior.Slots)
            {
                if (FactoryTargetMarker.TryGet(slot.Target, out var marker))
                {
                    Apply(marker.transform, caravan ? PoseOf(slot) : m_Big[slot.Target]);
                    Show(marker.gameObject, present);
                }
            }

            if (m_BlendingTable != null)
            {
                Apply(m_BlendingTable, caravan ? PoseOf(CaravanInterior.BlendingTable) : m_BlendingTableBig);
                Show(m_BlendingTable.gameObject, present);
            }

            m_Applied = caravan;
            m_Present = present;
        }

        // Hitched, the stations would float at the empty parking spot: hide them and make them non-solid (triggers keep the reach bounds).
        static void Show(GameObject station, bool visible)
        {
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = visible;
            }

            foreach (var c in station.GetComponents<Collider>())
            {
                c.isTrigger = !visible;
            }
        }

        /// <summary>Remembers where the stations stand in the big room the first time they are all there.</summary>
        bool Capture()
        {
            if (m_Big.Count == CaravanInterior.Slots.Count)
            {
                return true;
            }

            foreach (var slot in CaravanInterior.Slots)
            {
                if (!FactoryTargetMarker.TryGet(slot.Target, out _))
                {
                    return false;
                }
            }

            foreach (var slot in CaravanInterior.Slots)
            {
                FactoryTargetMarker.TryGet(slot.Target, out var marker);
                m_Big[slot.Target] = new StationPose(marker.transform.localPosition, marker.transform.localScale);
            }

            FactoryTargetMarker.TryGet(FactoryTarget.BlendBowl, out var bowl);
            var root = bowl.transform.parent;
            m_BlendingTable = root != null ? root.Find("Blending table") : null;
            if (m_BlendingTable != null)
            {
                m_BlendingTableBig = new StationPose(m_BlendingTable.localPosition, m_BlendingTable.localScale);
            }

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
