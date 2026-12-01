using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// One performer's stage tricks, chained into combos (SB-12, SB-13). The server keeps one per performer and feeds
    /// it every trick it has already checked and paid. Tricks in between (a flip in the air) don't break a combo; only
    /// time does. Each starter trick is used up by the combo it starts, so one bounce can't pay two cannonballs.
    /// </summary>
    public sealed class StageComboTracker
    {
        double m_LastBounceAt = double.NegativeInfinity;
        double m_LastSwingAt = double.NegativeInfinity;
        double m_LastClimbAt = double.NegativeInfinity;
        double m_StreakBounceAt = double.NegativeInfinity;

        /// <summary>Trampoline bounces in a row so far (0 when the streak broke).</summary>
        public int BounceStreak { get; private set; }

        public void Reset()
        {
            m_LastBounceAt = double.NegativeInfinity;
            m_LastSwingAt = double.NegativeInfinity;
            m_LastClimbAt = double.NegativeInfinity;
            m_StreakBounceAt = double.NegativeInfinity;
            BounceStreak = 0;
        }

        /// <summary>
        /// Records a paid trick at <paramref name="time"/> (seconds) and adds the combos it completes to
        /// <paramref name="combos"/>.
        /// </summary>
        public void Record(TrickType trick, double time, List<TrickType> combos)
        {
            if (time - m_StreakBounceAt > StageComboTuning.BounceGapSeconds)
            {
                BounceStreak = 0;
            }

            switch (trick)
            {
                case TrickType.TrampolineBounce:
                    BounceStreak++;
                    m_StreakBounceAt = time;
                    m_LastBounceAt = time;
                    if (BounceStreak == StageComboTuning.BounceStreakLength)
                    {
                        combos.Add(TrickType.BounceStreak);
                    }

                    break;
                case TrickType.SwingLeap:
                    m_LastSwingAt = time;
                    break;
                case TrickType.RopeClimb:
                    m_LastClimbAt = time;
                    break;
                case TrickType.RingDive:
                    // The most recent starter wins when both a swing and a bounce are in the window.
                    var swing = time - m_LastSwingAt <= StageComboTuning.SwingThroughRingWindowSeconds;
                    var bounce = time - m_LastBounceAt <= StageComboTuning.CannonballWindowSeconds;
                    if (swing && (!bounce || m_LastSwingAt >= m_LastBounceAt))
                    {
                        combos.Add(TrickType.SwingThroughRing);
                        m_LastSwingAt = double.NegativeInfinity;
                    }
                    else if (bounce)
                    {
                        combos.Add(TrickType.Cannonball);
                        m_LastBounceAt = double.NegativeInfinity;
                    }

                    break;
                case TrickType.JumpFromLadder:
                    if (time - m_LastClimbAt <= StageComboTuning.ClimbAndDiveWindowSeconds)
                    {
                        combos.Add(TrickType.ClimbAndDive);
                        m_LastClimbAt = double.NegativeInfinity;
                    }

                    break;
            }
        }
    }
}
