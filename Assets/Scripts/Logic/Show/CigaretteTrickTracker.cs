using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// One performer's smoke rings, judged for the cigarette tricks (#43, CT-1 to CT-6). Remembers the last ring (for
    /// the double ring) and when Stefan last hopped for this performer. The server keeps one per performer. Boredom on
    /// repeats comes for free: the tricks are scored through <see cref="HypeModel.ApplyTrick"/> like any other.
    /// </summary>
    public sealed class CigaretteTrickTracker
    {
        SmokeRingShot m_Previous;
        bool m_HasPrevious;
        double m_LastStefanHop = double.NegativeInfinity;

        public void Reset()
        {
            m_HasPrevious = false;
            m_LastStefanHop = double.NegativeInfinity;
        }

        /// <summary>
        /// Judges a new ring and adds the tricks it earned to <paramref name="results"/>. The plain ring is scored
        /// elsewhere; these are bonuses on top.
        /// </summary>
        /// <param name="stageHoops">Rings built on the stage, as hoops.</param>
        /// <param name="stefanStanding">True when Stefan is on the floor and can hop.</param>
        public void Evaluate(in SmokeRingShot shot, IReadOnlyList<SmokeHoop> stageHoops, bool stefanStanding, float stefanX,
            float stefanY, float stefanZ, List<TrickType> results)
        {
            if (stageHoops != null)
            {
                for (var i = 0; i < stageHoops.Count; i++)
                {
                    if (CigaretteTrickRules.PassesThrough(shot, stageHoops[i], 0.3f, CigaretteTrickTuning.StageRingMaxDistance))
                    {
                        results.Add(TrickType.RingThroughRing);
                        break;
                    }
                }
            }

            if (m_HasPrevious)
            {
                var age = (float)(shot.Time - m_Previous.Time);
                var previousHoop = SmokeRingFlight.HoopAt(m_Previous, age);
                if (age <= CigaretteTrickTuning.DoubleRingWindowSeconds && previousHoop.HasValue &&
                    CigaretteTrickRules.PassesThrough(shot, previousHoop.Value, 0.3f, 12f))
                {
                    results.Add(TrickType.DoubleRing);
                }
            }

            if (shot.FeetY >= CigaretteTrickTuning.TopRingMinFeetY)
            {
                results.Add(TrickType.SmokeFromTop);
            }

            if (stefanStanding && shot.Time - m_LastStefanHop >= CigaretteTrickTuning.StefanHopCooldownSeconds &&
                CigaretteTrickRules.PassesThrough(shot, CigaretteTrickRules.StefanHoop(shot, stefanX, stefanY, stefanZ),
                    CigaretteTrickTuning.StefanHopMinDistance, CigaretteTrickTuning.StefanHopMaxDistance))
            {
                m_LastStefanHop = shot.Time;
                results.Add(TrickType.StefanHop);
            }

            m_Previous = shot;
            m_HasPrevious = true;
        }
    }
}
