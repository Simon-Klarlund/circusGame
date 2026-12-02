using System.Collections.Generic;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Fun on the drive (AR-4, AR-4c): anyone seated in the truck can drink a beer, which leaves them an empty can to
    /// throw, and smoke a cigarette. Both are only for fun and use up nothing. The host owns one copy and checks every
    /// request with it; times are in seconds on the host's clock.
    /// </summary>
    public sealed class TruckRideRules
    {
        /// <summary>Seconds a beer takes before the next one.</summary>
        public const double BeerSeconds = 3.0;

        /// <summary>Seconds a cigarette takes before the next one.</summary>
        public const double SmokeSeconds = 8.0;

        /// <summary>Fastest a thrown can may fly, in metres per second (the truck's speed included).</summary>
        public const float MaxThrowSpeed = 40f;

        /// <summary>How far from the thrower's seat a can may start, in metres.</summary>
        public const float MaxThrowReach = 3f;

        /// <summary>Half width, half height and half length of the box a thrown can must be inside to hit a traffic car, in metres.</summary>
        public static readonly float[] CarHalfExtents = { 1.1f, 1.1f, 2.4f };

        /// <summary>
        /// True when a can at this point, given in the car's own space (x sideways, y up from the road, z along the car),
        /// hits the car. A car hit is only for fun: it costs nothing and gives no hype or police (AR-4d).
        /// </summary>
        public static bool HitsCar(float x, float y, float z) =>
            System.Math.Abs(x) <= CarHalfExtents[0] && y >= 0f && y <= 2f * CarHalfExtents[1] && System.Math.Abs(z) <= CarHalfExtents[2];

        readonly Dictionary<ulong, Rider> m_Riders = new Dictionary<ulong, Rider>();

        struct Rider
        {
            public bool HasCan;
            public double NextBeer;
            public double NextSmoke;
        }

        public bool HasCan(ulong clientId) => m_Riders.TryGetValue(clientId, out var rider) && rider.HasCan;

        /// <summary>Drinks a beer: only with empty hands and once the last beer is done. Leaves an empty can.</summary>
        public bool TryDrink(ulong clientId, double now)
        {
            m_Riders.TryGetValue(clientId, out var rider);
            if (rider.HasCan || now < rider.NextBeer)
            {
                return false;
            }

            rider.HasCan = true;
            rider.NextBeer = now + BeerSeconds;
            m_Riders[clientId] = rider;
            return true;
        }

        /// <summary>Throws the empty can, if there is one.</summary>
        public bool TryThrow(ulong clientId)
        {
            if (!m_Riders.TryGetValue(clientId, out var rider) || !rider.HasCan)
            {
                return false;
            }

            rider.HasCan = false;
            m_Riders[clientId] = rider;
            return true;
        }

        public bool TrySmoke(ulong clientId, double now)
        {
            m_Riders.TryGetValue(clientId, out var rider);
            if (now < rider.NextSmoke)
            {
                return false;
            }

            rider.NextSmoke = now + SmokeSeconds;
            m_Riders[clientId] = rider;
            return true;
        }

        /// <summary>A player who leaves the truck or the game drops their can.</summary>
        public void Forget(ulong clientId) => m_Riders.Remove(clientId);

        public void Reset() => m_Riders.Clear();
    }
}
