using CircusGame.Night;

namespace CircusGame.Show
{
    // The crew's hidden talents in the show (#61, Q42, CA-7), on the server. The rules are in CrewTalents (Logic); this part
    // of the director only unlocks the fat man's talent on stage and gives the audience favourite's hype at the start.
    public sealed partial class ShowDirector
    {
        /// <summary>The host's back room factory, which owns the roster and the talents, or null on a client.</summary>
        static BackRoomFactory TalentFactory()
        {
            var network = BackRoomNetwork.Current;
            return network != null && network.IsAuthority ? network.Factory : null;
        }

        /// <summary>Server, at the start of a show: the audience favourite on the crew warms the crowd up.</summary>
        void BeginCrewTalents()
        {
            var factory = TalentFactory();
            var hype = factory != null ? factory.Talents.ShowStartHype(factory.Roster) : 0f;
            if (hype <= 0f)
            {
                return;
            }

            m_Model.ApplyBonus(hype);
            AnnounceRpc($"The Very Fat Man sits by the ring and waves. The crowd cheers for their favourite (+{hype:0} hype).");
        }

        /// <summary>
        /// Server: a cigarette from a pack was smoked on stage. A top-quality one (not a bad batch) unlocks the fat man's
        /// talent if he is on the crew, and he wins the crowd over at once.
        /// </summary>
        void ReportTalentSmoke(StageBlendModifiers blend)
        {
            if (!blend.IsTopQuality || blend.IsBadBatch)
            {
                return;
            }

            var factory = TalentFactory();
            if (factory == null || !factory.ReportTopBlendSmokedOnStage())
            {
                return;
            }

            AnnounceRpc(CrewTalents.UnlockedLine(CrewId.FatMan));
            m_Model.ApplyBonus(factory.Talents.ShowStartHype(factory.Roster));
            ReactionRpc(CrowdReaction.Applause);
        }
    }
}
