using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Where things are on the grey-box truck, in the truck's local space (+Z forward, origin on the ground under the
    /// middle of the chassis). <see cref="TruckBody"/> builds the mesh from these numbers and the server checks
    /// enter requests against them, so both agree.
    /// </summary>
    public static class TruckLayout
    {
        /// <summary>Two in the cab (driver and passenger) and two on the bed, so a full 4-player crew fits (CH-3).</summary>
        public const int SeatCount = 4;

        /// <summary>Seats in the cab, the driver's included: seat 0 drives, seat 1 rides beside them.</summary>
        public const int CabSeats = 2;

        /// <summary>How far outside the truck's box a player can stand and still get in (m).</summary>
        public const float EnterRange = 2f;

        /// <summary>Distance between the front and rear axle (m); matches the wheels in <see cref="TruckBody"/>.</summary>
        public const float Wheelbase = 5.4f;

        /// <summary>Centre of the box used for collision sweeps. Its bottom sits 0.5 m up, so kerbs don't stop it.</summary>
        public static readonly Vector3 BodyCenter = new Vector3(0f, 1.5f, 0f);

        public static readonly Vector3 BodyHalfExtents = new Vector3(1.25f, 1f, 4.25f);

        /// <summary>Players standing in front of this Z line (beside the cab) want to drive.</summary>
        public const float CabStartZ = 1.8f;

        static readonly Vector3[] k_SeatPositions =
        {
            new Vector3(-0.5f, 0.45f, 2.9f), // driver, left-hand drive; low enough that the eyes are well under the roof
            new Vector3(0.5f, 0.45f, 2.9f),  // cab passenger
            new Vector3(-0.6f, 0.9f, 0.4f), // bed, front left
            new Vector3(0.6f, 0.9f, -1.6f), // bed, back right
        };

        static readonly Vector3 k_LeftOfCab = new Vector3(-2.3f, 0f, 2.9f);
        static readonly Vector3 k_RightOfCab = new Vector3(2.3f, 0f, 2.9f);
        static readonly Vector3 k_InFront = new Vector3(0f, 0f, 6f);
        static readonly Vector3 k_LeftOfBed = new Vector3(-2.3f, 0f, -1f);
        static readonly Vector3 k_RightOfBed = new Vector3(2.3f, 0f, -1f);
        static readonly Vector3 k_Behind = new Vector3(0f, 0f, -5.8f);

        /// <summary>Where a seated player's feet go.</summary>
        public static Vector3 SeatPosition(int seat) => k_SeatPositions[seat];

        /// <summary>
        /// Places to put a player who leaves <paramref name="seat"/>, best first. The caller picks the first one that
        /// isn't blocked: the driver climbs out on their own side, bed riders jump off their side or the back.
        /// </summary>
        public static Vector3[] ExitPositions(int seat)
        {
            if (seat == TruckSeats.DriverSeat)
            {
                return new[] { k_LeftOfCab, k_RightOfCab, k_InFront, k_Behind };
            }

            if (seat < CabSeats)
            {
                return new[] { k_RightOfCab, k_LeftOfCab, k_InFront, k_Behind };
            }

            return SeatPosition(seat).x > 0f
                ? new[] { k_RightOfBed, k_LeftOfBed, k_Behind, k_InFront }
                : new[] { k_LeftOfBed, k_RightOfBed, k_Behind, k_InFront };
        }

        /// <summary>True if a player at <paramref name="localPosition"/> (truck space) is close enough to get in.</summary>
        public static bool IsInEnterRange(Vector3 localPosition)
        {
            var offset = localPosition - BodyCenter;
            return Mathf.Abs(offset.x) <= BodyHalfExtents.x + EnterRange
                && Mathf.Abs(offset.z) <= BodyHalfExtents.z + EnterRange
                && localPosition.y >= -1f
                && localPosition.y <= BodyCenter.y + BodyHalfExtents.y + EnterRange;
        }

        /// <summary>Walking up to the cab means "I want to drive"; anywhere else means "I'm riding on the bed".</summary>
        public static bool PrefersDriver(Vector3 localPosition) => localPosition.z >= CabStartZ;
    }
}
