using CircusGame.Lot;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Connects the stage in the show ring to the show (SB-7 to SB-10). Locally it sends the local performer's
    /// tricks on built parts to the server; on the server it turns a toppled structure with someone on it into a
    /// fail. It also locks building while a show runs and keeps the middle of the ring free for Stefan's ladder.
    /// The scoring itself stays in <see cref="ShowDirector"/>, which checks every reported trick.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StageShowBridge : MonoBehaviour
    {
        /// <summary>Parts may not reach within this many metres of the ladder spot (SB-10).</summary>
        public const float ReservedRadius = 1f;

        StageBuildNetwork m_Network;

        public void Initialize(StageBuildNetwork network)
        {
            m_Network = network;
            m_Network.LockedQuery = IsShowRunning;
            m_Network.ExtraRule = KeepLadderSpotFree;
            m_Network.ServerStructureToppled += OnStructureToppled;
            StagePlayground.LocalTrick += OnLocalTrick;
        }

        void OnDestroy()
        {
            StagePlayground.LocalTrick -= OnLocalTrick;
            if (m_Network != null)
            {
                m_Network.ServerStructureToppled -= OnStructureToppled;
                m_Network.LockedQuery = null;
                m_Network.ExtraRule = null;
            }
        }

        /// <summary>Building waits while the lot is being set up, and while a show runs, from the prep room to the result board (SB-10).</summary>
        static bool IsShowRunning()
        {
            var lot = LotSetupNetwork.Current;
            if (lot != null && lot.Setup.IsActive)
            {
                return true;
            }

            var director = ShowDirector.Instance;
            return director != null && director.InShow;
        }

        static PlacementError KeepLadderSpotFree(StagePart part)
        {
            var spot = StageGrid.ToLocal(ShowArena.LadderSpot);
            return part.Box.ContainsXZ(spot, ReservedRadius) ? PlacementError.Reserved : PlacementError.None;
        }

        static void OnLocalTrick(TrickType trick, int partId)
        {
            var director = ShowDirector.Instance;
            var player = FirstPersonPlayer.Local;
            if (director == null || director.Phase != ShowPhase.Act || player == null)
            {
                return;
            }

            var participant = player.GetComponent<ShowParticipant>();
            if (participant != null && participant.Role == PerformerRole.Performer)
            {
                participant.ReportStageTrick(trick, partId);
            }
        }

        static void OnStructureToppled(StageStructure structure)
        {
            var director = ShowDirector.Instance;
            if (structure.Riders > 0 && director != null)
            {
                director.HandleStageCollapse();
            }
        }
    }
}
