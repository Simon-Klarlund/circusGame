using CircusGame.Night;

namespace CircusGame.Show
{
    // The freakshow artists on the crew (#67, FA-4, FA-5), on the server. The rules are in FreakshowActs (Logic); this
    // part of the director only snapshots who is hired when a show starts, gives the opening hype with one announcer line
    // and a couple of crowd reactions, and boosts the tricks of the hired artists' favourite families.
    public sealed partial class ShowDirector
    {
        /// <summary>Who was on the crew when the show started, or null on a client or with no back room.</summary>
        CrewRoster m_ArtistRoster;

        int m_ShowsWithArtists;

        /// <summary>Server, at the start of a show: the hired freakshow artists warm the crowd up.</summary>
        void BeginFreakshowArtists()
        {
            var factory = TalentFactory();
            if (factory == null)
            {
                m_ArtistRoster = null;
                return;
            }

            // A snapshot, so hiring someone mid-show changes nothing until the next one.
            m_ArtistRoster ??= new CrewRoster();
            m_ArtistRoster.Load(factory.Roster.Mask);

            var opening = FreakshowActs.Opening(m_ArtistRoster, m_ShowsWithArtists);
            if (opening.IsEmpty)
            {
                return;
            }

            m_ShowsWithArtists++;
            m_Model.ApplyBonus(opening.Hype);
            AnnounceRpc(opening.Line);
            foreach (var reaction in opening.Reactions)
            {
                ReactionRpc(reaction);
            }
        }

        /// <summary>The hired artists' multiplier for a trick (FA-4); 1 when nobody's favourite family matches.</summary>
        float ArtistFamilyFactor(TrickType trick) =>
            m_ArtistRoster != null ? FreakshowActs.FamilyFactor(m_ArtistRoster, trick) : 1f;
    }
}
