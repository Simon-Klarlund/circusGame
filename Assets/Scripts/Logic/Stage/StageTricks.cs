using System.Collections.Generic;
using CircusGame.Show;

namespace CircusGame.Stage
{
    /// <summary>
    /// Which built stage parts give which show tricks (docs/stage-builder.md, SB-7). Platforms, poles, crates and
    /// stairs give no trick of their own: they give height, and a jump from 2.4 m or more already counts as
    /// <see cref="TrickType.JumpFromLadder"/> ("jump from the height").
    /// </summary>
    public static class StageTricks
    {
        /// <summary>The trick a part gives, or null when it is only something to stand on.</summary>
        public static TrickType? TrickFor(StagePartKind kind)
        {
            switch (kind)
            {
                case StagePartKind.Trampoline: return TrickType.TrampolineBounce;
                case StagePartKind.Ring: return TrickType.RingDive;
                case StagePartKind.Swing: return TrickType.SwingLeap;
                case StagePartKind.Rope: return TrickType.RopeClimb;
                case StagePartKind.Ladder: return TrickType.RopeClimb;
                default: return null;
            }
        }

        /// <summary>True for tricks that need a built part. The server checks the part is really there.</summary>
        public static bool IsStageTrick(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.TrampolineBounce:
                case TrickType.RingDive:
                case TrickType.SwingLeap:
                case TrickType.RopeClimb:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True when any of <paramref name="kinds"/> gives a trick, which adds the stage act to the show (SB-11).</summary>
        public static bool HasTrickPart(IEnumerable<StagePartKind> kinds)
        {
            if (kinds == null)
            {
                return false;
            }

            foreach (var kind in kinds)
            {
                if (TrickFor(kind).HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when <paramref name="kind"/> can give <paramref name="trick"/>.</summary>
        public static bool Gives(StagePartKind kind, TrickType trick) => TrickFor(kind) == trick;
    }
}
