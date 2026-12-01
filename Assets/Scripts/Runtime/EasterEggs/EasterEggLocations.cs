using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Where the three easter-egg houses stand: inside the yard fence (±30 m), out along the west and east edges, clear
    /// of the tent, the truck, the back room and the drop-off points. <see cref="DoorOf"/> is the spot a player knocks at.
    /// </summary>
    public static class EasterEggLocations
    {
        /// <summary>Uglehuset, west edge, door facing east.</summary>
        public static readonly Vector3 NightHouse = new Vector3(-24f, 0f, 18f);

        /// <summary>Knirkehuset, east edge, door facing west.</summary>
        public static readonly Vector3 PlateHouse = new Vector3(24f, 0f, 20f);

        /// <summary>The hidden floor plate, round the side of Knirkehuset.</summary>
        public static readonly Vector3 PlateSpot = new Vector3(24f, 0f, 15.5f);

        /// <summary>Spåkonens hus, west edge, door facing east.</summary>
        public static readonly Vector3 TellerHouse = new Vector3(-24f, 0f, -12f);

        /// <summary>The knock spot of a house: just outside its door.</summary>
        public static Vector3 DoorOf(EasterEggHouse house)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return NightHouse + new Vector3(3.5f, 0f, 0f);
                case EasterEggHouse.HiddenPlate:
                    return PlateHouse + new Vector3(-3.5f, 0f, 0f);
                default:
                    return TellerHouse + new Vector3(3.5f, 0f, 0f);
            }
        }

        /// <summary>Distance on the ground plane, ignoring height.</summary>
        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The house whose door is within <paramref name="radius"/> of a position, if any.</summary>
        public static bool TryFindHouse(Vector3 position, float radius, out EasterEggHouse house)
        {
            foreach (EasterEggHouse candidate in System.Enum.GetValues(typeof(EasterEggHouse)))
            {
                if (FlatDistance(position, DoorOf(candidate)) <= radius)
                {
                    house = candidate;
                    return true;
                }
            }

            house = default;
            return false;
        }
    }
}
