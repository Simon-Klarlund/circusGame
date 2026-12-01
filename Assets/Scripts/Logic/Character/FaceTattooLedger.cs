using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// The host's record of which face tattoo each player may wear (#55, FG-5). Looks are sent by their owner, so without
    /// this a player could put any tattoo on. A player may wear the tattoo they joined with (it is saved on their machine
    /// from an earlier jail stay), the one the jail's tattoo artist gave them in this session, or none. Anything else is
    /// shown as no tattoo. Taking a tattoo off is always allowed and does not forget the allowed one, so a look that was
    /// sent before the owner heard about a new tattoo can't lock them out of it. Plain C#, dotnet-tested.
    /// </summary>
    public sealed class FaceTattooLedger
    {
        readonly Dictionary<ulong, FaceTattoo> m_Allowed = new Dictionary<ulong, FaceTattoo>();

        /// <summary>
        /// Checks the tattoo in a look the player sent and returns the tattoo to show. The first look a player sends in a
        /// session sets the tattoo they arrived with.
        /// </summary>
        public FaceTattoo Accept(ulong clientId, FaceTattoo submitted)
        {
            if (!Enum.IsDefined(typeof(FaceTattoo), submitted))
            {
                submitted = FaceTattoo.None;
            }

            if (!m_Allowed.TryGetValue(clientId, out var allowed))
            {
                m_Allowed[clientId] = submitted;
                return submitted;
            }

            return submitted == FaceTattoo.None || submitted == allowed ? submitted : FaceTattoo.None;
        }

        /// <summary>The host gave the player a tattoo; from now on that is the one they may wear.</summary>
        public void Grant(ulong clientId, FaceTattoo tattoo) => m_Allowed[clientId] = tattoo;

        /// <summary>The tattoo the player may wear right now, or none when they haven't sent a look yet.</summary>
        public FaceTattoo AllowedFor(ulong clientId) => m_Allowed.TryGetValue(clientId, out var allowed) ? allowed : FaceTattoo.None;

        /// <summary>Forgets a player who left, so a recycled client id starts fresh.</summary>
        public void Forget(ulong clientId) => m_Allowed.Remove(clientId);

        public void Clear() => m_Allowed.Clear();
    }
}
