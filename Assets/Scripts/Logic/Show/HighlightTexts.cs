namespace CircusGame.Show
{
    /// <summary>The English captions of the highlight reel (#21, RP-5, CH-1).</summary>
    public static class HighlightTexts
    {
        public const string Title = "Highlights";
        public const string Controls = "Enter: next clip · P: skip the replay";
        public const string NobodyName = "the crew";

        public static string TrickName(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.LadderPlaced: return "Ladder up";
                case TrickType.HoldSteady: return "Steady ladder";
                case TrickType.GrabBeard: return "Beard grab";
                case TrickType.Pose: return "Pose on top";
                case TrickType.JumpFromLadder: return "Jump from the ladder";
                case TrickType.Flip: return "Flip";
                case TrickType.Landing: return "Clean landing";
                case TrickType.SmokeRing: return "Smoke ring";
                case TrickType.Bow: return "Bow";
                case TrickType.TrampolineBounce: return "Trampoline bounce";
                case TrickType.RingDive: return "Dive through the ring";
                case TrickType.SwingLeap: return "Leap from the swing";
                case TrickType.RopeClimb: return "Rope climb";
                case TrickType.RingThroughRing: return "Ring through the ring";
                case TrickType.DoubleRing: return "Double smoke ring";
                case TrickType.SmokeFromTop: return "Smoke from the top";
                case TrickType.StefanHop: return "Stefan hops through the ring";
                case TrickType.SmokeDive: return "Smoke ring dive";
                case TrickType.Cannonball: return "The Cannonball";
                case TrickType.SwingThroughRing: return "The Swing Flight";
                case TrickType.ClimbAndDive: return "The High Dive";
                case TrickType.BounceStreak: return "Trampoline streak";
                default: return "Trick";
            }
        }

        /// <summary>A whole clause about the fail, with the performer's name in it. Null or empty name: nobody in particular.</summary>
        public static string FailLine(FailType fail, string name)
        {
            var hasName = !string.IsNullOrEmpty(name);
            var who = hasName ? name : "Someone";
            switch (fail)
            {
                case FailType.LadderFell: return hasName ? $"{name} fell off the ladder" : "The ladder fell over";
                case FailType.FellDown: return $"{who} fell flat";
                case FailType.LandedBadly: return $"{who} landed on their head";
                case FailType.Coughed: return $"{who} coughed in the middle of a smoke ring";
                case FailType.MissedBeard: return $"{who} missed the beard";
                case FailType.BowedWrong: return $"{who} bowed bum-first to the audience";
                case FailType.HitByProp: return $"{who} got hit by a judge";
                case FailType.LadderNotPlaced: return "The ladder never went up";
                case FailType.StageCollapsed: return hasName ? $"The stage collapsed under {name}" : "The stage collapsed";
                default: return $"{who} messed up";
            }
        }

        /// <summary>The caption under a clip, like "Best stunt: Flip by Player 2" or "Fail: The ladder fell over".</summary>
        public static string Caption(HighlightClip clip, string actorName)
        {
            var name = string.IsNullOrEmpty(actorName) ? NobodyName : actorName;
            switch (clip.Tag)
            {
                case ClipTag.BestStunt: return $"Best stunt: {TrickName(clip.Trick)} by {name}";
                case ClipTag.Stunt: return $"{TrickName(clip.Trick)} by {name}";
                case ClipTag.BestFail: return $"Fail of the night: {FailLine(clip.Fail, actorName)}";
                case ClipTag.Fail: return $"Fail: {FailLine(clip.Fail, actorName)}";
                case ClipTag.SoClose:
                    return $"So close! {FailLine(clip.Fail, actorName)} right after: {TrickName(clip.Trick)}";
                default: return string.Empty;
            }
        }

        /// <summary>The small counter above the caption, like "Clip 2 of 5".</summary>
        public static string Counter(int index, int count) => $"Clip {index + 1} of {count}";
    }
}
