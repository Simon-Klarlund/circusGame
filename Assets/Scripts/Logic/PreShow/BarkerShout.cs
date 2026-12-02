using System;

namespace CircusGame.PreShow
{
    /// <summary>How well the barker hit a shout (SH-2b). Judged by the host.</summary>
    public enum ShoutHit : byte
    {
        Miss = 0,
        Ok = 1,
        Perfect = 2,
    }

    /// <summary>
    /// The barker's shout with timing (#264). A marker sweeps across a bar once every <see cref="CycleSeconds"/> on the shared
    /// clock and the target sits in the middle. The client sends the phase it pressed at; the host checks it against its own
    /// clock (like <c>PegHammering</c>) and judges how close it was.
    /// </summary>
    public static class BarkerShout
    {
        /// <summary>Seconds for the marker to sweep the bar once.</summary>
        public const float CycleSeconds = 1.5f;

        /// <summary>Phase (0 to 1) of the target, the middle of the bar.</summary>
        public const float TargetPhase = 0.5f;

        /// <summary>A press this close to the target (seconds, either side) is perfect.</summary>
        public const float PerfectWindowSeconds = 0.12f;

        /// <summary>A press this close to the target (seconds, either side) is ok.</summary>
        public const float OkWindowSeconds = 0.3f;

        /// <summary>A claimed phase may differ from the host's own phase by this many seconds (hold time plus lag), and no more.</summary>
        public const float MaxLagSeconds = 0.6f;

        /// <summary>How many shouts the barker can pick from.</summary>
        public const int ShoutCount = 3;

        /// <summary>Where the marker is at this clock time, 0 to 1.</summary>
        public static float Phase(double seconds)
        {
            var p = (seconds % CycleSeconds) / CycleSeconds;
            return (float)(p < 0 ? p + 1.0 : p);
        }

        /// <summary>Judges a claimed phase (0 to 1) against the host's clock <paramref name="now"/>.</summary>
        public static ShoutHit Judge(float claimedPhase, double now)
        {
            if (DistanceSeconds(claimedPhase, Phase(now)) > MaxLagSeconds)
            {
                return ShoutHit.Miss;
            }

            var off = DistanceSeconds(claimedPhase, TargetPhase);
            return off <= PerfectWindowSeconds ? ShoutHit.Perfect : off <= OkWindowSeconds ? ShoutHit.Ok : ShoutHit.Miss;
        }

        static float DistanceSeconds(float a, float b)
        {
            var d = Math.Abs(a - b);
            return Math.Min(d, 1f - d) * CycleSeconds;
        }
    }
}
