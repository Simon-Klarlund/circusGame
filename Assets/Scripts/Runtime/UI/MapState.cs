using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>The player's local map state, shared by the phone's map page and the full-screen map: the waypoint and the pins.</summary>
    public static class MapState
    {
        public static readonly MapNavigation Nav = new MapNavigation();
        public static readonly MapPins Pins = new MapPins();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Nav.Clear();
            Pins.Clear();
        }
    }
}
