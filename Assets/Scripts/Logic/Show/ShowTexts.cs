namespace CircusGame.Show
{
    /// <summary>Danish player-facing names for tricks, fails and phases.</summary>
    public static class ShowTexts
    {
        /// <summary>
        /// Danish one-liner for the result board on where the hype came from and went, rounded to whole points,
        /// for example "start 30 · tricks +22 · fejl -15 (4) · kedsomhed -31 · andet -6".
        /// </summary>
        public static string HypeBreakdown(float start, float tricks, float fails, int failCount, float idle, float other,
            float cigaretteTricks = 0f)
        {
            // Cigarette tricks are part of "tricks"; they get their own note so the board shows the bonus (#43).
            var smoke = Round(cigaretteTricks) != 0 ? $" (røgtricks {Signed(cigaretteTricks)})" : string.Empty;
            return $"start {Round(start)} · tricks {Signed(tricks)}{smoke} · fejl {Signed(fails)} ({failCount}) · " +
                   $"kedsomhed {Signed(idle)} · andet {Signed(other)}";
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
                case TrickType.LadderPlaced: return "Stigen stillet op";
                case TrickType.HoldSteady: return "Holdt stigen";
                case TrickType.GrabBeard: return "Greb skægget";
                case TrickType.Pose: return "Posering på toppen";
                case TrickType.JumpFromLadder: return "Hop fra stigen";
                case TrickType.Flip: return "Flip";
                case TrickType.Landing: return "Landing på benene";
                case TrickType.SmokeRing: return "Røgring";
                case TrickType.Bow: return "Buk";
                case TrickType.TrampolineBounce: return "Trampolinhop";
                case TrickType.RingDive: return "Hop gennem ringen";
                case TrickType.SwingLeap: return "Spring fra gyngen";
                case TrickType.RopeClimb: return "Klatrede helt op";
                case TrickType.RingThroughRing: return "Ring gennem ringen";
                case TrickType.DoubleRing: return "Dobbeltring";
                case TrickType.SmokeFromTop: return "Røg fra toppen";
                case TrickType.StefanHop: return "Stefan hopper gennem røgringen";
                case TrickType.Cannonball: return "Kanonkuglen";
                case TrickType.SwingThroughRing: return "Gyngeflugten";
                case TrickType.ClimbAndDive: return "Højdespringet";
                case TrickType.BounceStreak: return "Trampolinserien";
                default: return trick.ToString();
            }
        }

        public static string Fail(FailType fail)
        {
            switch (fail)
            {
                case FailType.LadderFell: return "Stigen væltede";
                case FailType.FellDown: return "Faldt ned";
                case FailType.LandedBadly: return "Landede på hovedet";
                case FailType.Coughed: return "Hostede midt i røgringen";
                case FailType.MissedBeard: return "Missede skægget";
                case FailType.BowedWrong: return "Bukkede med numsen mod publikum";
                case FailType.HitByProp: return "Ramt af en dommer";
                case FailType.LadderNotPlaced: return "Stigen kom aldrig op";
                case FailType.StageCollapsed: return "Scenen væltede under en optræder";
                default: return fail.ToString();
            }
        }

        public static string FailVerb(FailType fail)
        {
            switch (fail)
            {
                case FailType.FellDown: return "faldt ned!";
                case FailType.LandedBadly: return "landede på hovedet!";
                case FailType.Coughed: return "hostede midt i røgringen!";
                case FailType.MissedBeard: return "missede skægget!";
                case FailType.BowedWrong: return "bukkede med numsen mod publikum!";
                case FailType.StageCollapsed: return "stod på scenen, da den væltede!";
                default: return Fail(fail).ToLowerInvariant() + "!";
            }
        }

        public static string Phase(ShowPhase phase)
        {
            switch (phase)
            {
                case ShowPhase.Lobby: return "Teltet";
                case ShowPhase.PrepRoom: return "Prep room";
                case ShowPhase.Entre: return "Entré";
                case ShowPhase.Act: return "Nummeret";
                case ShowPhase.Finale: return "Finale";
                case ShowPhase.Results: return "Resultat";
                default: return phase.ToString();
            }
        }

        public static string Role(PerformerRole role)
        {
            switch (role)
            {
                case PerformerRole.Performer: return "Optræder";
                case PerformerRole.Judge: return "Dommer";
                default: return "Tilskuer";
            }
        }
    }
}
