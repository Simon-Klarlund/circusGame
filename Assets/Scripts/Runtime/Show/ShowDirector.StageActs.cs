using System.Collections.Generic;
using CircusGame.Stage;

namespace CircusGame.Show
{
    // The stage act, stage combos and the bigger audience reactions (SB-11 to SB-14), on the server. The rules are in
    // StageComboTracker and CrowdCues (engine-free); this part of the director feeds them and sends the results. It
    // lives in its own file so ShowDirector.cs only has one-line hooks.
    public sealed partial class ShowDirector
    {
        readonly Dictionary<ulong, StageComboTracker> m_ComboTrackers = new Dictionary<ulong, StageComboTracker>();
        readonly List<TrickType> m_ComboResults = new List<TrickType>();
        float m_CueHype;
        bool m_WaveDone;

        void ResetStageActs()
        {
            m_ComboTrackers.Clear();
            m_WaveDone = false;
            m_CueHype = m_Model != null ? m_Model.Hype : 0f;
        }

        /// <summary>True when the stage in the ring has a part that gives a trick, so the act gets a stage act (SB-11).</summary>
        static bool RingHasTrickParts()
        {
            var stage = StageBuildNetwork.Current;
            if (stage == null)
            {
                return false;
            }

            foreach (var part in stage.Layout.Parts)
            {
                if (StageTricks.TrickFor(part.Kind).HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Server: feeds a paid trick to the performer's combo tracker and pays the combos it completes.</summary>
        void ApplyStageCombos(ShowParticipant sender, TrickType trick)
        {
            if (!m_ComboTrackers.TryGetValue(sender.OwnerClientId, out var tracker))
            {
                tracker = new StageComboTracker();
                m_ComboTrackers[sender.OwnerClientId] = tracker;
            }

            m_ComboResults.Clear();
            tracker.Record(trick, Now, m_ComboResults);

            if (trick == TrickType.TrampolineBounce && CrowdCues.Chants(tracker.BounceStreak))
            {
                ReactionRpc(CrowdReaction.Chant);
                if (tracker.BounceStreak > StageComboTuning.ChantFromBounce)
                {
                    AnnounceRpc($"The crowd counts: {CrowdCues.ChantLine(tracker.BounceStreak)}");
                }
            }

            foreach (var combo in m_ComboResults)
            {
                ApplyTrick(combo, TimingFor(combo), actor: sender);
                AnnounceRpc($"{sender.DisplayName}: {ShowTexts.Trick(combo).ToLowerInvariant()}!");
                if (CrowdCues.Whistles(combo))
                {
                    ReactionRpc(CrowdReaction.Whistle);
                }
            }

            if (m_ComboResults.Count > 0)
            {
                ReactionRpc(CrowdReaction.Cheer);
            }
        }

        /// <summary>Server, every frame: the wave the first time a show reaches the ovation band.</summary>
        void UpdateCrowdCues()
        {
            if (m_Model == null)
            {
                return;
            }

            var hype = m_Model.Hype;
            var live = m_Phase.Value == ShowPhase.Act || m_Phase.Value == ShowPhase.Finale;
            if (live && CrowdCues.ShouldWave(m_CueHype, hype, m_WaveDone))
            {
                m_WaveDone = true;
                ReactionRpc(CrowdReaction.Wave);
                AnnounceRpc("The crowd does the wave!");
            }

            m_CueHype = hype;
        }

        /// <summary>Server: a great show ends with stamping and calls for an encore.</summary>
        void CallForEncore(bool success, int stars)
        {
            if (CrowdCues.ShouldEncore(success, stars))
            {
                ReactionRpc(CrowdReaction.Encore);
                AnnounceRpc("The crowd stomps and shouts: Encore! Encore!");
            }
        }
    }
}
