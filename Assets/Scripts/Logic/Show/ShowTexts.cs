namespace CircusGame.Show
{
    /// <summary>English player-facing names for tricks, fails and phases.</summary>
    public static class ShowTexts
    {
        /// <summary>
        /// English one-liner for the result board on where the hype came from and went, rounded to whole points,
        /// for example "start 30 · tricks +22 · fails -15 (4) · boredom -31 · other -6".
        /// </summary>
        public static string HypeBreakdown(float start, float tricks, float fails, int failCount, float idle, float other,
            float cigaretteTricks = 0f)
        {
            // Cigarette tricks are part of "tricks"; they get their own note so the board shows the bonus (#43).
            var smoke = Round(cigaretteTricks) != 0 ? $" (smoke tricks {Signed(cigaretteTricks)})" : string.Empty;
            return $"start {Round(start)} · tricks {Signed(tricks)}{smoke} · fails {Signed(fails)} ({failCount}) · " +
                   $"boredom {Signed(idle)} · other {Signed(other)}";
        }

        static int Round(float value) => (int)System.Math.Round(value, System.MidpointRounding.AwayFromZero);

        static string Signed(float value)
        {
            var rounded = Round(value);
            return rounded > 0 ? $"+{rounded}" : rounded.ToString();
        }

        public static string Trick(TrickType trick)
        {
            switch (trick)
            {
                case TrickType.LadderPlaced: return "Ladder set up";
                case TrickType.HoldSteady: return "Held the ladder";
                case TrickType.GrabBeard: return "Grabbed the beard";
                case TrickType.Pose: return "Pose on top";
                case TrickType.JumpFromLadder: return "Jump from the ladder";
                case TrickType.Flip: return "Flip";
                case TrickType.Landing: return "Landed on their feet";
                case TrickType.SmokeRing: return "Smoke ring";
                case TrickType.Bow: return "Bow";
                case TrickType.TrampolineBounce: return "Trampoline bounce";
                case TrickType.RingDive: return "Dive through the ring";
                case TrickType.SwingLeap: return "Leap from the swing";
                case TrickType.RopeClimb: return "Climbed all the way up";
                case TrickType.RingThroughRing: return "Ring through the ring";
                case TrickType.DoubleRing: return "Double ring";
                case TrickType.SmokeFromTop: return "Smoke from the top";
                case TrickType.StefanHop: return "Stefan hops through the smoke ring";
                case TrickType.SmokeDive: return "Jumped through the smoke ring";
                case TrickType.Cannonball: return "The Cannonball";
                case TrickType.SwingThroughRing: return "The Swing Escape";
                case TrickType.ClimbAndDive: return "The High Dive";
                case TrickType.BounceStreak: return "The Trampoline Streak";
                default: return trick.ToString();
            }
        }

        public static string Fail(FailType fail)
        {
            switch (fail)
            {
                case FailType.LadderFell: return "The ladder fell over";
                case FailType.FellDown: return "Fell down";
                case FailType.LandedBadly: return "Landed on their head";
                case FailType.Coughed: return "Coughed mid smoke ring";
                case FailType.MissedBeard: return "Missed the beard";
                case FailType.BowedWrong: return "Bowed with their butt to the crowd";
                case FailType.HitByProp: return "Hit by a judge";
                case FailType.LadderNotPlaced: return "The ladder never went up";
                case FailType.StageCollapsed: return "The stage collapsed under a performer";
                default: return fail.ToString();
            }
        }

        public static string FailVerb(FailType fail)
        {
            switch (fail)
            {
                case FailType.FellDown: return "fell down!";
                case FailType.LandedBadly: return "landed on their head!";
                case FailType.Coughed: return "coughed mid smoke ring!";
                case FailType.MissedBeard: return "missed the beard!";
                case FailType.BowedWrong: return "bowed with their butt to the crowd!";
                case FailType.StageCollapsed: return "was standing on the stage when it collapsed!";
                default: return Fail(fail).ToLowerInvariant() + "!";
            }
        }

        public static string Phase(ShowPhase phase)
        {
            switch (phase)
            {
                case ShowPhase.Lobby: return "Tent";
                case ShowPhase.PrepRoom: return "Prep room";
                case ShowPhase.Entre: return "Entrance";
                case ShowPhase.Act: return "The act";
                case ShowPhase.Finale: return "Finale";
                case ShowPhase.Results: return "Results";
                default: return phase.ToString();
            }
        }

        public static string Role(PerformerRole role)
        {
            switch (role)
            {
                case PerformerRole.Performer: return "Performer";
                case PerformerRole.Judge: return "Judge";
                default: return "Spectator";
            }
        }
    }
}
