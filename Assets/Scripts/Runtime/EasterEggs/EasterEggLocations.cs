using UnityEngine;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// Where the three easter-egg houses stand in town (docs/braila-town.md, #408): the owl house on Lane A, the
    /// creaky house in the south-east lane and the fortune teller in the lane west of the market. <see cref="DoorOf"/> is the spot a player knocks at.
    /// </summary>
    public static class EasterEggLocations
    {
        /// <summary>Uglehuset, edge of Lane A, door facing east.</summary>
        public static readonly Vector3 NightHouse = new Vector3(-16f, 0f, 56f);

        /// <summary>Knirkehuset, south-east lane, door facing west.</summary>
        public static readonly Vector3 PlateHouse = new Vector3(72f, 0f, -12f);

        /// <summary>The hidden floor plate, round the side of Knirkehuset.</summary>
        public static readonly Vector3 PlateSpot = new Vector3(72f, 0f, -16.5f);

        /// <summary>Spåkonens hus, lane west of the market, door facing east.</summary>
        public static readonly Vector3 TellerHouse = new Vector3(58f, 0f, 88f);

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
