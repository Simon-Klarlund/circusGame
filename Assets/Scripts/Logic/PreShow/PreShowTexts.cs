namespace CircusGame.PreShow
{
    /// <summary>English player text for the time before the show (CH-1, SH-2, SH-4).</summary>
    public static class PreShowTexts
    {
        public static string RoleName(PreShowRole role)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller: return "ticket seller";
                case PreShowRole.Barker: return "barker";
                case PreShowRole.Kiosk: return "kiosk";
                case PreShowRole.Helper: return "Stefan's helper";
                default: return "no job";
            }
        }

        public static string TakePrompt(PreShowRole role) => $"E: Work as {RoleName(role)}";

        public static string TakenPrompt(PreShowRole role) => $"The {RoleName(role)} job is taken";

        public static string LeavePrompt(PreShowRole role) => $"E: Stop working as {RoleName(role)}";

        public static string WorkPrompt(PreShowRole role)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller: return "E: Let the next person in";
                case PreShowRole.Barker: return "E: Shout when the marker hits the target (Left/Right: pick a shout)";
                case PreShowRole.Kiosk: return "E: Sell a snack";
                case PreShowRole.Helper: return "E: Comb and powder the performers";
                default: return null;
            }
        }

        public static string Objective(int inside, int needed) =>
            inside >= needed ? "Start the show at the ring" : $"Take a job and let people in: {inside} of {needed} inside";

        public static string StartLockReason(int inside, int needed) =>
            $"Not enough people yet: {inside} of {needed} inside";

        public const string ThiefInLine = "THIEF in the line! People are leaving!";

        public static string ShoutResult(ShoutHit hit) =>
            hit == ShoutHit.Perfect ? "Perfect shout! The crowd comes running." : hit == ShoutHit.Ok ? "Good shout." : "Missed the beat. Few people turn.";

        public static string Shouts(int index)
        {
            switch (((index % BarkerShout.ShoutCount) + BarkerShout.ShoutCount) % BarkerShout.ShoutCount)
            {
                case 0: return "Come see the BEARDED LADY!";
                case 1: return "Step right up! Tonight only!";
                default: return "Freaks, fire and cigarettes!";
            }
        }
    }
}
