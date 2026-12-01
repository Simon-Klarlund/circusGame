using CircusGame.Show;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// Where things happen while the lot is set up (CH-6): the middle of the truck bed (it moves with the truck), the
    /// tent spot (the ring's centre, a fixed spot until the bigger suburb lot brings free placement, CH-12) and the
    /// prep room. The host checks requests against these; the local interactor uses them for prompts.
    /// </summary>
    public static class LotSpots
    {
        /// <summary>The middle of the truck bed in the truck's own space.</summary>
        public static readonly Vector3 TruckBedLocal = new Vector3(0f, 1f, -1.5f);

        public static Vector3 TentSpot => ShowArena.RingCenter;

        /// <summary>The truck bed's middle in world space, or false when there is no truck.</summary>
        public static bool TryGetTruckBed(out Vector3 position)
        {
            var truck = TruckController.Current;
            if (truck == null)
            {
                position = default;
                return false;
            }

            position = truck.transform.TransformPoint(TruckBedLocal);
            return true;
        }

        public static bool IsNearTruckBed(Vector3 position, LotSetupTuning tuning)
        {
            return TryGetTruckBed(out var bed) && FlatDistance(position, bed) <= tuning.TruckBedReach;
        }

        public static bool IsNearTentSpot(Vector3 position, LotSetupTuning tuning)
        {
            return FlatDistance(position, TentSpot) <= tuning.TentSpotRadius;
        }

        public static bool IsInPrepRoom(Vector3 position) => ShowArena.IsInPrepRoom(position);

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
