using CircusGame.Lot;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using CircusGame.Travel;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// Decides which HUD pieces fit the moment (UI-13, Peter's playtest: the role panel, the wage panel and the show keys
    /// showed during the drive into Braila). Every HUD asks here instead of working it out itself: during a road trip
    /// or while seated in the truck only the drive's own HUD shows, the show's role panel and keys only near the ring
    /// or during a show, the wage panel only by the back room. Reads local state only.
    /// </summary>
    public static class HudContext
    {
        const float k_RingReach = 14f;
        const float k_BackRoomReach = 9f;
        const float k_CaravanReach = 8f;

        /// <summary>A road trip or the arrival cutscene is running, or the lobby (see-through backdrop) covers the game.</summary>
        public static bool Cinematic
        {
            get
            {
                if (UiMenus.LobbyOpen)
                {
                    return true;
                }

                var trip = RoadTripNetwork.Current;
                return trip != null && trip.Trip != null && trip.Trip.IsRunning;
            }
        }

        /// <summary>The local player sits in the truck.</summary>
        public static bool Seated => FirstPersonPlayer.Local != null && FirstPersonPlayer.Local.IsSeated;

        /// <summary>Driving or watching a cutscene: keep the screen for the road.</summary>
        public static bool Busy => Cinematic || Seated;

        /// <summary>The crew is still unpacking the lot, so there is no show to pick roles for yet.</summary>
        public static bool SettingUpLot
        {
            get
            {
                var lot = LotSetupNetwork.Current;
                return lot != null && lot.Setup != null && lot.Setup.IsActive;
            }
        }

        /// <summary>A show is running (prep room to results).</summary>
        public static bool ShowRunning => ShowDirector.Instance != null && ShowDirector.Instance.InShow;

        /// <summary>The local player is around the ring, the signs or the prep room.</summary>
        public static bool NearRing =>
            IsNear(ShowArena.RingCenter, k_RingReach) || IsNear(ShowArena.PrepRoomCenter, ShowArena.PrepRoomSize.x);

        /// <summary>The local player is in or right by the back room.</summary>
        public static bool NearBackRoom =>
            IsNear(BackRoomLevel.Center, k_BackRoomReach) || IsNear(CircusGame.Lot.CaravanView.ParkedSpot, k_CaravanReach);

        /// <summary>The show's role panel and keys belong on screen: during a show, or on foot by the ring once the tent is up.</summary>
        public static bool ShowsShowHud => ShowRunning || (!Busy && !SettingUpLot && !IsNight && NearRing);

        /// <summary>It is night, so the factory's HUD applies and the pre-show panel and keys do not (#380).</summary>
        public static bool IsNight
        {
            get
            {
                var cycle = CircusGame.DayNight.DayNightCycle.Current;
                return cycle != null && cycle.IsRunning && cycle.State.IsNight;
            }
        }

        static bool IsNear(Vector3 point, float reach)
        {
            var local = FirstPersonPlayer.Local;
            if (local == null)
            {
                return false;
            }

            var offset = local.transform.position - point;
            offset.y = 0f;
            return offset.sqrMagnitude <= reach * reach;
        }
    }
}
