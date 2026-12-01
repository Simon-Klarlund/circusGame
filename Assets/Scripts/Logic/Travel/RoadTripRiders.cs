using System.Collections.Generic;

namespace CircusGame.Travel
{
    /// <summary>
    /// Keeps track of who stands outside the truck during the trip (VJ-3). Someone who gets out is given
    /// <see cref="RoadTripTuning.PullBackGraceSeconds"/>, then <see cref="Report"/> says "put them back" once per
    /// absence. The server puts them back on the truck (the driver's seat if it is free, otherwise the bed).
    /// </summary>
    public sealed class RoadTripRiders
    {
        readonly Dictionary<ulong, float> m_OutsideSeconds = new Dictionary<ulong, float>();

        /// <summary>
        /// Reports one client for this frame. Returns true when the client has been outside the truck longer than the
        /// grace time and must be put back; the clock then starts over.
        /// </summary>
        public bool Report(ulong clientId, bool seated, float deltaSeconds)
        {
            if (seated)
            {
                m_OutsideSeconds.Remove(clientId);
                return false;
            }

            m_OutsideSeconds.TryGetValue(clientId, out var seconds);
            seconds += deltaSeconds;
            if (seconds >= RoadTripTuning.PullBackGraceSeconds)
            {
                m_OutsideSeconds[clientId] = 0f;
                return true;
            }

            m_OutsideSeconds[clientId] = seconds;
            return false;
        }

        /// <summary>Forgets everyone (a new trip, or the session ended).</summary>
        public void Clear() => m_OutsideSeconds.Clear();
    }
}
