using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>Where Stefan walks in from and where she waits to be hired (LOT-1).</summary>
    public static class HireSpots
    {
        /// <summary>The lot's edge she walks in from.</summary>
        public static readonly Vector3 Entrance = new Vector3(-26f, 0f, -22f);


        /// <summary>Where the landlord waits for his rent (LOT-4): by the lot's entrance, clear of Stefan and the truck.</summary>
        public static readonly Vector3 Landlord = Entrance + new Vector3(3.5f, 0f, 2.5f);

        /// <summary>The marked field where the crew parks the truck (AR-7): open ground west of where the drive ends.</summary>
        public static readonly Vector3 ParkZone = new Vector3(-21f, 0f, 5f);

        /// <summary>Beside the parked truck's right side, about 3 m off so E to hire doesn't clash with E (hold) to ride (#493: it used to be 15 m away).</summary>
        public static readonly Vector3 Waiting = ParkZone + new Vector3(4.6f, 0f, -1.6f);

        /// <summary>The field's turn about Y in degrees, the same as the truck's rest rotation.</summary>
        public const float ParkZoneYaw = 20f;

        /// <summary>Far off the lot, where she waits before she turns up (the crew view still needs a spot for her).</summary>
        public static readonly Vector3 Hidden = new Vector3(-60f, -5f, -60f);

        public static Vector3 StefanAt(HirePhase phase, float walkProgress01)
        {
            switch (phase)
            {
                case HirePhase.Pending: return Hidden;
                case HirePhase.Walking: return Vector3.Lerp(Entrance, Waiting, Mathf.SmoothStep(0f, 1f, walkProgress01));
                default: return Waiting;
            }
        }
    }
}
