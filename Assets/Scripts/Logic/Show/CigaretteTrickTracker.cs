using System;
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
        bool m_Dived;

        public void Reset()
        {
            m_HasPrevious = false;
            m_Dived = false;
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
            m_Dived = false;
        }

        /// <summary>
        /// True once per ring when the performer's body (feet at <paramref name="feetY"/>, off the floor) passes through
        /// their own last smoke ring while it still flies (PT-10, the smoke dive). The server calls it every tick for
        /// performers who are not standing on the ladder.
        /// </summary>
        public bool TryDive(double now, float x, float feetY, float z)
        {
            if (!m_HasPrevious || m_Dived || feetY < CigaretteTrickTuning.DiveMinFeetY)
            {
                return false;
            }

            var age = (float)(now - m_Previous.Time);
            var ring = SmokeRingFlight.HoopAt(m_Previous, age);
            if (age < CigaretteTrickTuning.DiveMinRingAge || !ring.HasValue)
            {
                return false;
            }

            var hoop = ring.Value;
            // The body is a vertical segment; take its point nearest the ring's centre.
            var y = Math.Max(feetY, Math.Min(feetY + CigaretteTrickTuning.BodyHeight, hoop.CenterY));
            var dx = x - hoop.CenterX;
            var dy = y - hoop.CenterY;
            var dz = z - hoop.CenterZ;
            var plane = dx * hoop.NormalX + dy * hoop.NormalY + dz * hoop.NormalZ;
            var reach = hoop.Radius + CigaretteTrickTuning.DiveMargin;
            if (Math.Abs(plane) > CigaretteTrickTuning.DivePlaneDistance || dx * dx + dy * dy + dz * dz - plane * plane > reach * reach)
            {
                return false;
            }

            m_Dived = true;
            return true;
        }
    }
}
