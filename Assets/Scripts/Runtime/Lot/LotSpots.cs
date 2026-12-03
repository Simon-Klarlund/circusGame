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
            if (!TryGetTruckBed(out var bed))
            {
                return false;
            }

            // Wherever the truck offers "hop on the bed", the crates on it are in reach too, or that prompt wins (#367).
            var local = TruckController.Current.transform.InverseTransformPoint(position);
            return FlatDistance(position, bed) <= tuning.TruckBedReach
                || (TruckLayout.IsInEnterRange(local) && !TruckLayout.PrefersDriver(local));
        }

        public static bool IsNearTentSpot(Vector3 position, LotSetupTuning tuning)
        {
            return FlatDistance(position, TentSpot) <= tuning.TentSpotRadius;
        }

        /// <summary>Where corner <paramref name="corner"/>'s peg goes (#451): the corners of a square round the tent spot, inside the pole ring.</summary>
        public static Vector3 PegCorner(int corner, LotSetupTuning tuning)
        {
            LotSetup.CornerSigns(corner, out var x, out var z);
            return TentSpot + new Vector3(x * tuning.PegCornerOffset, 0f, z * tuning.PegCornerOffset);
        }

        /// <summary>The nearest corner without a driven peg within reach of <paramref name="position"/>, or -1 (#451). Host and local prompt use the same rule.</summary>
        public static int NearestOpenPeg(Vector3 position, LotSetup setup)
        {
            var best = -1;
            var bestDistance = setup.Tuning.PegReach;
            for (var i = 0; i < LotSetup.PegCorners; i++)
            {
                var distance = FlatDistance(position, PegCorner(i, setup.Tuning));
                if (!setup.PegDriven(i) && distance <= bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public static bool IsInPrepRoom(Vector3 position) => ShowArena.IsInPrepRoom(position);

        /// <summary>Inside the big top, where the ring and benches go (LOT-6).</summary>
        public static bool IsInBigTop(Vector3 position, LotSetupTuning tuning) => FlatDistance(position, TentSpot) <= tuning.BigTopReach;

        /// <summary>
        /// The poster spots around town (LOT-8): two boards in the front yard, three out in town (east gate, kiosk corner, market square; #408), each clear of the other E spots.
        /// Index order is the <see cref="TownPosters"/> bit order, so new spots only go at the end.
        /// </summary>
        public static readonly Vector3[] PosterSpots =
        {
            new Vector3(36f, 0f, 20f), // outside the east gate
            new Vector3(50f, 0f, 38f), // kiosk corner of Lane B
            new Vector3(-27.5f, 0f, -16f), // west of the arrival lane (#494)
            new Vector3(12f, 0f, -22f),
            new Vector3(84f, 0f, 98f), // market square
        };

        /// <summary>A board within this many metres of a street centre line faces that street (see <c>BrailaTownLayout.TryFaceNearestStreet</c>).</summary>
        public const float PosterStreetReach = 15f;

        public static bool IsNearPosterSpot(Vector3 position, int spot, LotSetupTuning tuning) =>
            spot >= 0 && spot < PosterSpots.Length && FlatDistance(position, PosterSpots[spot]) <= tuning.PosterReach;

        /// <summary>True when a player standing at <paramref name="position"/> is at <paramref name="place"/>.</summary>
        public static bool IsAt(LotPlace place, Vector3 position, LotSetupTuning tuning)
        {
            switch (place)
            {
                case LotPlace.TruckBed: return IsNearTruckBed(position, tuning);
                case LotPlace.TentSpot: return IsNearTentSpot(position, tuning);
                case LotPlace.PrepRoom: return IsInPrepRoom(position);
                case LotPlace.BigTop: return IsInBigTop(position, tuning);
                case LotPlace.Entrance: return FlatDistance(position, ShowArena.TicketBoothSpot) <= tuning.BoothReach;
                default: return false;
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
