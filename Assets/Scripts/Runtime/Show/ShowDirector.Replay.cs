using System;
using UnityEngine;

namespace CircusGame.Show
{
    // The show replay and highlight reel (#20, #21, RP-1): the director marks every paid stunt and every fail in the act
    // as a ShowMoment with who did it and where. ShowReplayNetwork collects them on the host and picks the reel. It
    // lives in its own file so ShowDirector.cs only has one-line hooks.
    public sealed partial class ShowDirector
    {
        /// <summary>Server only: raised for every stunt and fail in the act, for the highlight reel.</summary>
        public static event Action<ShowMoment> MomentMarked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetReplayStatics() => MomentMarked = null;

        /// <summary>Server: a stunt paid <paramref name="gain"/> hype. Null actor: nobody in particular (the ladder went up).</summary>
        void MarkStunt(TrickType trick, float gain, ShowParticipant actor)
        {
            if (MomentMarked == null || m_Phase.Value != ShowPhase.Act)
            {
                return;
            }

            var focus = actor != null ? actor.transform.position : m_LadderPosition.Value;
            MomentMarked(ShowMoment.ForStunt(Now, trick, ActorId(actor), gain, focus.x, focus.y, focus.z));
        }

        /// <summary>Server: a fail. Without an actor the replay looks at the ladder, or the ring for a stage collapse.</summary>
        void MarkFail(FailType fail, ShowParticipant actor)
        {
            if (MomentMarked == null || m_Phase.Value != ShowPhase.Act)
            {
                return;
            }

            var focus = actor != null ? actor.transform.position
                : fail == FailType.StageCollapsed ? ShowArena.RingCenter
                : m_LadderPosition.Value;
            MomentMarked(ShowMoment.ForFail(Now, fail, ActorId(actor), focus.x, focus.y, focus.z));
        }

        /// <summary>Server: the performer the falling ladder most likely threw off, if one stood close to it.</summary>
        ShowParticipant LadderFallVictim()
        {
            var nearest = NearestPerformer(m_LadderPosition.Value);
            return nearest != null && LadderGeometry.HorizontalDistance(nearest.transform.position, m_LadderPosition.Value) <= 2.5f
                ? nearest
                : null;
        }

        static ulong ActorId(ShowParticipant actor) => actor != null ? actor.OwnerClientId : ShowMoment.NoActor;
    }
}
