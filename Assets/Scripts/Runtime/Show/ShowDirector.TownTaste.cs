using CircusGame.Coupling;
using CircusGame.World;

namespace CircusGame.Show
{
    /// <summary>
    /// Town tastes and bored audiences (#105, TA-1 to TA-5) on the server: every trick's hype is multiplied by what the
    /// current town thinks of it (<see cref="AudienceMemory.Multiplier"/>), the show is remembered in that town, and the
    /// result board gets the town's note. The town's taste is announced when the show starts, and the first time in a show the audience has seen a trick before, it says so.
    /// </summary>
    public sealed partial class ShowDirector
    {
        readonly AudienceMemory m_Audience = new AudienceMemory();
        bool m_BoredCalledOut;

        /// <summary>Server: what the town audiences remember of the crew's shows this session.</summary>
        internal AudienceMemory Audience => m_Audience;

        static string CurrentTownId()
        {
            var run = RunDirector.Current;
            var town = run != null && run.State != null ? run.State.Towns.CurrentTownId : null;
            return string.IsNullOrEmpty(town) ? TourRoute.BrailaId : town;
        }

        void BeginTownAudience()
        {
            var town = CurrentTownId();
            m_Audience.BeginShow(town);
            m_BoredCalledOut = false;

            // Tell the crew what this town likes before the act starts (TA-1).
            var taste = TownTaste.For(town);
            if (!string.IsNullOrEmpty(taste.Line))
            {
                AnnounceRpc(taste.Line);
            }
        }

        /// <summary>The town's multiplier for a trick, and the trick noted as shown. Called once per applied trick.</summary>
        float TownTasteFactor(TrickType trick)
        {
            if (!m_Audience.InShow)
            {
                return 1f;
            }

            var factor = m_Audience.Multiplier(trick);
            if (!m_BoredCalledOut && m_Audience.BoredMultiplier(m_Audience.ShowTown, trick) < m_Audience.Tuning.BoredNoteBelow &&
                !m_Audience.CurrentShow.ContainsKey(trick))
            {
                m_BoredCalledOut = true;
                AnnounceRpc(AudienceTexts.BoredCallout(trick));
            }

            m_Audience.Record(trick);
            return factor;
        }

        /// <summary>Ends the town's memory of this show and returns the note for the result board.</summary>
        string EndTownAudience() => m_Audience.EndShow();
    }
}
