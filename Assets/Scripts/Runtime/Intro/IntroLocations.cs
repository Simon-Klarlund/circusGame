using CircusGame.Night;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Intro
{
    /// <summary>Maps the intro's named places to positions in the grey-box level, and how close counts as "there".</summary>
    public static class IntroLocations
    {
        /// <summary>
        /// Stefan's temporary intro position, a few metres from the truck at <c>GreyboxLevel.TruckPosition</c> so that
        /// E to talk to her doesn't clash with E (hold) to drive the truck (decision IN-2).
        /// </summary>
        public static readonly Vector3 StefanByTruck = new Vector3(-8.5f, 0f, -1.5f);

        /// <summary>Where Stefan waits during the back room tour: the middle of the room.</summary>
        public static readonly Vector3 StefanInBackRoom = BackRoomLevel.Center;

        public static Vector3 PositionOf(IntroLocation location)
        {
            switch (location)
            {
                case IntroLocation.StefanTruck: return StefanByTruck;
                case IntroLocation.TentPrepRoom: return ShowArena.PrepDoorOutside;
                case IntroLocation.BackRoom: return StefanInBackRoom;
                case IntroLocation.TobaccoShelf: return new Vector3(-6.4f, 0f, 28.6f);
                case IntroLocation.BlendingTable: return new Vector3(-4.5f, 0f, 20.9f);
                case IntroLocation.RollingTable: return new Vector3(1f, 0f, 20.9f);
                case IntroLocation.PackHolder: return new Vector3(3.1f, 0f, 20.9f);
                default: return Vector3.zero;
            }
        }

        /// <summary>How many metres from <see cref="PositionOf"/> a player must be to have "reached" the place.</summary>
        public static float RadiusOf(IntroLocation location)
        {
            switch (location)
            {
                case IntroLocation.StefanTruck: return IntroTuning.NoticeStefanRadius;
                case IntroLocation.TentPrepRoom: return IntroTuning.TentRadius;
                case IntroLocation.BackRoom: return IntroTuning.BackRoomRadius;
                default: return IntroTuning.StationRadius;
            }
        }

        /// <summary>Distance on the ground plane, so jumping or a tall player doesn't matter.</summary>
        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
