using System.Collections.Generic;

namespace CircusGame.Decor
{
    /// <summary>
    /// The ground decor keeps clear of (#502), in lot metres. Numbers follow the show arena (ring at (0, 12), poles at 14 m), the back
    /// room, the parked caravan (<c>CaravanInterior</c>), the truck's parking field (<c>HireSpots.ParkZone</c>), the ticket booth plaza,
    /// the lane in from the south gate and the lot's east gate. <c>DecorTests</c> ties the ones that exist in Logic to their sources.
    /// </summary>
    public static class DecorZones
    {
        public static readonly IReadOnlyList<DecorZone> Fixed = new[]
        {
            // The tent spot, the ring, the prep room and the benches: everything inside the pole ring plus the canopy's reach.
            DecorZone.Circle("Big top", 0f, 12f, 15.5f),
            DecorZone.Rect("Back room", -8.5f, 19.5f, 8.5f, 30f),
            DecorZone.Rect("Caravan", -18f, 22f, -10.5f, 28f),
            DecorZone.Circle("Truck parking", -21f, 5f, 6.5f),
            DecorZone.Circle("Poster board south", 12f, -22f, 3f),
            DecorZone.Rect("Booth plaza", -8f, -9f, 6f, -1f, true),
            DecorZone.Rect("Lane from the gate", -28f, -30f, -14f, -2f, true),
            DecorZone.Rect("East gate", 24f, 8f, 30f, 20f, true),
        };
    }
}
