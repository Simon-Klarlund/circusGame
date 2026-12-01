using System.Collections.Generic;
using CircusGame.Police;

namespace CircusGame.World
{
    /// <summary>What the phone map may show (#85, TM-2).</summary>
    public static class MapVisibility
    {
        /// <summary>
        /// True when the police bear is within <paramref name="range"/> metres of any player, so somebody could see it.
        /// The bear is never shown from afar, or the map would be a police radar.
        /// </summary>
        public static bool BearVisible(PlanePoint bear, IReadOnlyList<PlanePoint> players, float range)
        {
            if (players == null)
            {
                return false;
            }

            for (var i = 0; i < players.Count; i++)
            {
                if (players[i].DistanceTo(bear) <= range)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
